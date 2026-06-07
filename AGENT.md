# CLAUDE.md

本文件为 Claude Code (claude.ai/code) 在本仓库中工作时提供指引。

## 项目概述

基于 Unity 的 Minecraft 克隆（仅单人模式）。作者高中毕业后归档，已不再维护——功能列表和图片素材见 [README.md](README.md)。

- **引擎**：Unity（README 写 `2021.3.8f1c1`，但当前 [ProjectSettings/ProjectVersion.txt](ProjectSettings/ProjectVersion.txt) 锁定的是 `2022.3.62f3c1`——README 写完之后项目升级过）。
- **渲染管线**：URP 14.0.12（完整 PBR；支持 NVIDIA 的 Minecraft RTX PBR 材质包）。
- **脚本**：C# (Assembly-CSharp / Assembly-CSharp-Editor)，加上 xLua 用于运行时方块行为。
- **解决方案**：[MinecraftClone-Unity.sln](MinecraftClone-Unity.sln)——`.csproj` 文件由 Unity 生成，不要手动编辑。

**没有 CLI 构建/测试流程**——所有操作都通过 Unity 编辑器完成。测试目录（[Assets/ToaruUnity.UI/Tests/](Assets/ToaruUnity.UI/Tests/)）只是为了内置的 UI 框架。

## 运行与构建

| 操作 | 方法 |
| --- | --- |
| 运行游戏 | 打开 `Assets/Scenes/SinglePlayer.unity`，点击 Play。 |
| 构建 AssetBundle | 菜单：`Minecraft-Unity/Assets/Build AssetBundles`（[Assets/Editor/Assets/AssetBundleBuilder.cs](Assets/Editor/Assets/AssetBundleBuilder.cs)）。输出到自选目录（默认指向 `StreamingAssets`），同时写入 `catalog.json`。 |
| 切换资源加载模式 | 菜单：`Minecraft-Unity/Assets/Load Mode/From AssetDatabase`（开发用，无需构建 bundle）或 `…/From AssetBundle Files`（切换 `LOAD_ASSET_BUNDLE_FROM_FILE` 脚本宏）。 |
| 编辑方块 / 物品 / 生物群系 | 菜单：`Minecraft-Unity/MC Config Editor`（[Assets/Editor/Configurations/MCConfigEditor/MainWindow.cs](Assets/Editor/Configurations/MCConfigEditor/MainWindow.cs)）。首次打开时把保存路径设为 `Assets/Minecraft Default PBR Resources/Tables/Configs`。 |

## 架构

### World 作为中心对象

[Assets/Scripts/World.cs](Assets/Scripts/World.cs) 是抽象的 `MonoBehaviour`，持有整个游戏状态，通过进程级单例 `World.Active` 暴露。SinglePlayer 场景里的具体实现是 [WorldSinglePlayer.cs](Assets/Scripts/WorldSinglePlayer.cs)。`World` 聚合了在 Inspector 中分配的各个 Manager 组件：

- `ChunkManager` —— 用 `LRULinkedMap` 加载/卸载区块（容量由 `MaxChunkCountInMemory` 限制）；通过 `Chunk3x3Accessor` 提供邻居感知的访问。
- `SectionRenderingManager` —— 用 Unity Jobs + Burst 按 16×16×16 的 section 给区块构建 mesh（[Assets/Scripts/Rendering/Jobs/](Assets/Scripts/Rendering/Jobs/)）。
- `EntityManager` —— 玩家与方块实体（含 `LuaBlockEntity` 桥接）。
- `LuaManager` —— xLua 宿主；从组件上配置的 AssetBundle 加载 `.lua`。
- `AudioManager`。

方块/生物群系数据从 JSON 表（`BlockTable`、`BiomeTable`）加载，资源名在 `World` 上引用。世界坐标：`WorldConsts.ChunkWidth = 16`、`WorldConsts.ChunkHeight = 256`。

`IWorldRWAccessor` / `IWorldRAccessor`（[Assets/Scripts/IWorldR*Accessor.cs](Assets/Scripts/)）是读写方块状态的官方接口——走它们，不要直接戳区块。

### Asset Manager（双模式）

`Minecraft.Assets.AssetManager`（[Assets/Scripts/Assets/](Assets/Scripts/Assets/)）在两套后端之上提供同一份异步 API：

- `EditorAssetBundle` —— 直接用 `AssetDatabase`。编辑器中默认。
- `RuntimeAssetBundle` —— 真实 `AssetBundle` 文件。由上面 Load Mode 菜单切换的 `LOAD_ASSET_BUNDLE_FROM_FILE` 宏启用。

`AssetPtr` 是基于 GUID 的引用（由 [AssetPtrDrawer.cs](Assets/Editor/Assets/AssetPtrDrawer.cs) 绘制为普通 `Object` 字段的样子），重命名/移动后引用不丢失。新增序列化引用时优先用 `AssetPtr`，不要用裸路径。

### Lua 集成

xLua 在 [Assets/Editor/Lua/XLuaConfig.cs](Assets/Editor/Lua/XLuaConfig.cs) 中配置。[Assets/Scripts/Lua/](Assets/Scripts/Lua/) 下的空标记接口驱动 xLua 代码生成：

- `ILuaCallCSharp` ≡ `[XLua.LuaCallCSharp]`
- `ICSharpCallLua` ≡ `[XLua.CSharpCallLua]`
- `IHotfixable` ≡ `[XLua.Hotfix]`

Lua 入口：`main.lua`（`require` 所有方块行为文件）。清理：`cleanup.lua`。两者都位于 [Assets/Minecraft Default PBR Resources/Lua Scripts/](Assets/Minecraft%20Default%20PBR%20Resources/Lua%20Scripts/)，由 `LuaManager` 上列出的 AssetBundle 按名加载。方块行为（`block.lua`、`blocks/templates/{gravity,fluid}.lua`）在 [README.md](README.md#write-custom-block-behaviours) 有说明——新增方块行为时，Lua 全局变量名必须和 MC Config Editor 中配置的 `InternalName` 一致。

### 自定义物理

[Assets/Scripts/PhysicSystem/](Assets/Scripts/PhysicSystem/) 是手写的 AABB 物理系统（`Physics.cs`、`AABB.cs`、`BlockPhysicsUtility.cs`）。方块/实体交互**不**使用 Unity 自带物理——不要给玩法逻辑加 `Rigidbody`/Collider，要扩展现有系统。

### 世界生成

[Assets/Scripts/ScriptableWorldGeneration/](Assets/Scripts/ScriptableWorldGeneration/) —— `WorldGeneratePipeline` 是由阶段生成器组合而成的 `ScriptableObject`（`TerrainGenerator`、`CaveGenerator`、`MineGenerator`、`PlantGenerator`、`TreeGenerator`，外加 `GenLayers/` 用于生物群系分层）。pipeline 资产及其调参数据在 [Assets/Minecraft Default PBR Resources/WorldGen/](Assets/Minecraft%20Default%20PBR%20Resources/WorldGen/) 下。

### Toaru UI（内嵌包）

[Assets/ToaruUnity.UI/](Assets/ToaruUnity.UI/) 是一个独立的类 UPM 包（`com.toaru.unity.ui`），有自己的 asmdef 和测试。除非明确要改 UI 框架本身，否则当作外部依赖看待。

## 约定

- **命名空间**：运行时代码在 `Minecraft.*` 下，编辑器代码在 `MinecraftEditor.*` 下。新增文件请遵循。
- **插件目录**：`Assets/Plugins/` 存放 xLua 原生二进制（`xlua.bundle`、`x86`、`x86_64`、`Android`、`iOS`、`WSA`、`WebGL`）。不要修改。
- **编辑器专用配置**：`Tables/Configs/` 下任何前缀为 `[editor]` 的 JSON 只被 MC Config Editor 使用——运行时读不带前缀的同名文件。
- **生成/忽略**：`Library/`、`Logs/`、`Temp/`、`obj/`、`build/` 是本地产物（见 [.gitignore](.gitignore)）。
