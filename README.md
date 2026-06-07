# Minecraft Simple Clone

一个基于 Unity 的 Minecraft 风格单人演示项目。当前工程版本为 `Unity 2022.3.62f3c1`。

项目用于学习，适合用来体验体素世界生成、方块交互、简单自定义物理、xLua 方块行为和 URP/PBR 材质流程。

![1780833773057](image/README/1780833773057.png)

![1780846961973](image/README/1780846961973.png)

![1780847012781](image/README/1780847012781.png)

## 功能概览

* 无限世界与随机地形
* 生物群系：热带稀树草原、沙漠、森林、沙滩等
* 洞穴与矿脉：煤、铁、金、钻石、红石等
* 光照、阴影、环境光遮蔽、昼夜更替
* 水和岩浆流动
* TNT 爆炸、沙子/沙砾下落、粘液块弹性碰撞
* 树木、树叶、半砖、透明方块、可旋转方块
* 仿原版 MC 开始界面：模糊全景背景、MINECRAFT 石质标题、脉动黄色 splash、石质按钮（Singleplayer / About）
* 简单 9 格快捷栏：方块图标、中文名称、数量显示、数字键 / 滚轮切换
* 简单掉落物：破坏方块后掉在地上，靠近后按快捷栏容量拾取
* 底部状态 HUD：血量红心与饥饿鸡腿（仿原版界面，固定显示）
* 游戏内暂停菜单：ESC 暂停（灰屏 + 自由鼠标），二次确认后返回开始界面
* URP 渲染管线与 PBR 材质
* 可配置方块、生物群系、物品和资源包

## 如何运行

1. 用 Unity Hub 打开项目根目录。
2. 打开场景 `Assets/Scenes/StartScreen.unity`。
3. 建议使用菜单 `Minecraft-Unity/Assets/Load Mode/From AssetDatabase`。
4. 点击 Unity 顶部 Play 按钮。
5. 在开始界面点击 `Singleplayer` 进入单人世界。

如果只是在编辑器里试玩，不需要构建 AssetBundle。

也可以直接打开 `Assets/Scenes/SinglePlayer.unity` 跳过开始界面。

## 操作说明

### 基础操作

| 操作                                 | 说明                              |
| ------------------------------------ | --------------------------------- |
| `WASD` / 方向键                    | 移动                              |
| 鼠标移动                             | 转动视角                          |
| 双击 `W` / `Up Arrow` 后按住     | 冲刺                              |
| 按住 `Left Alt`                    | 解锁鼠标指针                      |
| `ESC`                              | 暂停 / 继续，暂停时可返回开始界面 |
| 双击 `Space`                       | 切换行走 / 飞行模式               |
| `Enter` / `Return`               | 打开或确认手持方块输入            |
| `1` ~ `9` / 小键盘 `1` ~ `9` | 切换快捷栏槽位                    |
| 鼠标滚轮                             | 切换快捷栏槽位                    |
| 鼠标右键                             | 放置当前手持方块                  |
| 鼠标左键点击                         | 与方块交互                        |
| 鼠标左键长按                         | 破坏方块                          |

### 行走和飞行

| 模式 | 操作                | 说明               |
| ---- | ------------------- | ------------------ |
| 行走 | 点击 `Space`      | 跳跃               |
| 行走 | 按住 `Space`      | 每次落地后继续跳跃 |
| 飞行 | 按住 `Space`      | 上升               |
| 飞行 | 按住 `Left Shift` | 下降               |

第一次试玩建议先双击 `Space` 进入飞行模式，方便观察地形、生物群系和光照。

## 快捷栏和方块输入

当前实现了一个简单 9 格快捷栏。快捷栏会显示方块图标、中文名称缩写和数量；屏幕上的当前手持文本会显示完整中文名称。

初始快捷栏包含：泥土、石头、白桦木板、玻璃、火把。左键长按破坏方块后，方块会先变成掉落物落在地上；玩家靠近掉落物时，如果快捷栏有同名未满栈或空格，就会自动拾取。右键成功放置方块后，会消耗当前槽位数量。

按 `Enter` / `Return` 打开输入框，输入下面的英文内部名，再按 `Enter` / `Return` 确认，可以直接把当前选中槽位替换为对应方块的一整组。这是调试 / 创造模式入口，不是正式生存获取逻辑。

英文名必须完整一致，包括大小写和下划线。输入列表以外的名称不会写入快捷栏，Console 会给出 warning。

### 推荐试玩

| 输入名称       | 方块     | 特点                     |
| -------------- | -------- | ------------------------ |
| `grass`      | 草方块   | 常见地表                 |
| `dirt`       | 泥土     | 常见填充                 |
| `stone`      | 石头     | 常见地下方块             |
| `sand`       | 沙子     | 会下落                   |
| `gravel`     | 沙砾     | 会下落                   |
| `water`      | 水       | 会流动                   |
| `lava`       | 岩浆     | 会流动、发光，可触发 TNT |
| `tnt`        | TNT      | 点击后延迟爆炸           |
| `slime`      | 粘液块   | 有弹性碰撞               |
| `glowstone`  | 萤石     | 发光                     |
| `torch`      | 火把     | 发光                     |
| `wall_torch` | 墙上火把 | 按朝向放置               |

### 建筑和装饰

| 输入名称              | 方块       |
| --------------------- | ---------- |
| `gold_block`        | 金块       |
| `bedrock`           | 基岩       |
| `concrete_white`    | 白色混凝土 |
| `concrete_gray`     | 灰色混凝土 |
| `quartz_block_half` | 石英半砖   |
| `glass_block`       | 玻璃方块   |
| `planks_birch`      | 桦木木板   |
| `bookshelf`         | 书架       |

### 木材和植物

| 输入名称                | 方块         |
| ----------------------- | ------------ |
| `log_oak`             | 橡木原木     |
| `stripped_spruce_log` | 去皮云杉原木 |
| `leaves_oak`          | 橡树叶       |
| `flower_rose`         | 玫瑰花       |

### 矿石和石材

| 输入名称           | 方块     |
| ------------------ | -------- |
| `coal_ore`       | 煤矿石   |
| `iron_ore`       | 铁矿石   |
| `gold_ore`       | 金矿石   |
| `diamond_ore`    | 钻石矿石 |
| `redstone_ore`   | 红石矿石 |
| `stone_granite`  | 花岗岩   |
| `stone_diorite`  | 闪长岩   |
| `stone_andesite` | 安山岩   |

### 特殊项

| 输入名称              | 说明                   |
| --------------------- | ---------------------- |
| `air`               | 空气，通常不用手持放置 |
| `cactus_DO_NOT_USE` | 配置中保留，不建议使用 |

### 当前限制

* 只有底部 9 格快捷栏，没有完整背包大面板。
* 快捷栏满了，并且没有同名未满栈时，地上的掉落物不会被拾取，会继续留在世界中。
* `Enter` 输入是调试功能，会覆盖当前选中槽位。
* 方块图标来自现有方块贴图；如果某个方块图标生成失败，会回退显示中文缩写。
* UI 显示使用中文名称，内部逻辑仍然使用方块配置里的英文 `InternalName`。

## 界面 HUD（血量 / 饥饿）

屏幕底部快捷栏上方会显示一排红心（血量）和一排鸡腿（饱食度），仿原版界面风格。图标的像素图案由脚本在运行时生成，不依赖外部贴图。目前血量和饱食度为固定显示（全满），不随游戏状态变化。

默认场景未挂载该 HUD，需要手动启用：在 Hierarchy 中选中 `Canvas`，右键 `Create Empty` 并命名为 `Minecraft HUD`，为其添加 `MinecraftHUD` 脚本（`Assets/Scripts/CourseProject/MinecraftHUD.cs`），运行后即在底部显示。

红心和鸡腿的数量、大小、间距、距底部高度等可在该脚本的 Inspector 中调整：

| 参数                       | 说明                                     |
| -------------------------- | ---------------------------------------- |
| Heart Count / Hunger Count | 红心、鸡腿数量（默认各 10）              |
| Icon Size                  | 单个图标大小                             |
| Icon Spacing               | 相邻图标间距                             |
| Bottom Offset              | 整排距屏幕底部的高度，用来对齐快捷栏     |
| Center Gap                 | 红心组与鸡腿组之间的中间空隙             |
| Draw Shadow                | 图标背后的深色阴影，提升亮背景下的可读性 |

调整位置时，可在组件右上角 `⋮` 菜单选择 `Rebuild HUD` 即时预览。

## 暂停菜单

游戏中按 `ESC` 弹出暂停菜单：游戏冻结、鼠标放开、屏幕变灰。菜单有两个按钮：

* `Back to Game`：继续游戏。
* `Quit to Title`：返回开始界面，点击后会再弹一个确认框（`Yes, quit` / `Cancel`），避免误触。

暂停期间玩家的移动、视角、方块交互和快捷栏输入都会被禁用，点按钮不会误操作世界。该菜单在进入游戏场景时自动生成，无需手动挂载；字体沿用开始界面的像素字体。

> 返回开始界面依赖 `StartScreen` 场景在 `File > Build Settings` 列表中。

## 生物群系

默认世界中可以看到这些主要生物群系：

* 平原
* 森林
* 沙漠
* 热带稀树草原
* 沙滩
* 海洋
* 山地
* 针叶林
* 沼泽
* 河流

## 编辑和配置

### 资源加载

编辑器试玩建议使用：

`Minecraft-Unity/Assets/Load Mode/From AssetDatabase`

如果切到 `From AssetBundle Files`，修改资源后需要重新执行：

`Minecraft-Unity/Assets/Build AssetBundles`

### 方块 / 物品 / 生物群系

打开菜单：

`Minecraft-Unity/MC Config Editor`

首次使用时，把保存路径设为：

`Assets/Minecraft Default PBR Resources/Tables/Configs`

其中带 `[editor]` 前缀的 JSON 只给编辑器使用，运行时读取不带前缀的配置文件。

### 地形生成

地形生成配置在：

`Assets/Minecraft Default PBR Resources/WorldGen`

主要资产：

* `WorldGenPipeline.asset`
* `TerrainGenerator.asset`
* `CaveGenerator.asset`
* `Mines/`
* `Plants/`
* `Trees/`

### Lua 方块行为

Lua 代码在：

`Assets/Minecraft Default PBR Resources/Lua Scripts`

入口文件是 `main.lua`，清理文件是 `cleanup.lua`。新增方块行为时，Lua 全局变量名需要和方块配置里的 `InternalName` 一致。

## 常见问题

* Build Settings 提示 `IL2CPP is not installed`：切到 `Mono`，或在 Unity Hub 给当前 Unity 版本安装 Windows IL2CPP 模块。
* 提示不是 Unity Services 项目成员：本地试玩和普通构建可以继续，不影响游戏运行。
* 运行时报 `AssetManager.Instance` 为空：确认场景里的 `Asset Manager Updater` 对象处于启用状态。
* 改了地形或配置但没变化：确认当前资源加载模式；AssetBundle 模式下需要重新构建 AssetBundle。
* 开始界面点 `Singleplayer` 没反应 / 报场景找不到：把 `StartScreen` 和 `SinglePlayer` 两个场景都加入 `File > Build Settings` 列表（按名加载要求场景在列表里）。

## 素材说明

项目使用的 PBR 材质包来自 NVIDIA Minecraft RTX 相关资源，原始转换包作者为 `u/TheCivilHulk`。可参考：

* [NVIDIA Minecraft RTX Texturing Guide](https://www.nvidia.cn/geforce/guides/minecraft-rtx-texturing-guide/)
* [TheCivilHulk/Minecraft-RTX-Vanilla-Conversion-and-Patches](https://github.com/TheCivilHulk/Minecraft-RTX-Vanilla-Conversion-and-Patches)

开始界面的标题 logo、模糊全景背景、石质按钮和像素字体来自开源项目 [Shedelbower/MinecraftClone](https://github.com/Shedelbower/MinecraftClone)，仅用于课程学习演示。

## References

* [TrueCraft](https://github.com/ddevault/TrueCraft)
* [xLua](https://github.com/Tencent/xLua)
* [MineCase](https://github.com/dotnetGame/MineCase)
* [MinecraftClone](https://github.com/Shedelbower/MinecraftClone)
* [Minecraft Wiki](https://minecraft-zh.gamepedia.com/Minecraft_Wiki)
* [MinecraftClone-Unity](https://github.com/stalomeow/MinecraftClone-Unity)
