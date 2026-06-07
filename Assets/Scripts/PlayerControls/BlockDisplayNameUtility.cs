using System.Collections.Generic;

namespace Minecraft.PlayerControls
{
    public static class BlockDisplayNameUtility
    {
        private static readonly Dictionary<string, string> s_DisplayNames = new Dictionary<string, string>
        {
            { "air", "空气" },
            { "dirt", "泥土" },
            { "grass", "草方块" },
            { "gold_block", "金块" },
            { "glowstone", "萤石" },
            { "bedrock", "基岩" },
            { "water", "水" },
            { "sand", "沙子" },
            { "stone", "石头" },
            { "gravel", "砂砾" },
            { "tnt", "TNT" },
            { "lava", "岩浆" },
            { "coal_ore", "煤矿石" },
            { "diamond_ore", "钻石矿石" },
            { "gold_ore", "金矿石" },
            { "iron_ore", "铁矿石" },
            { "leaves_oak", "橡树树叶" },
            { "log_oak", "橡木原木" },
            { "redstone_ore", "红石矿石" },
            { "stone_granite", "花岗岩" },
            { "stone_diorite", "闪长岩" },
            { "stone_andesite", "安山岩" },
            { "cactus_DO_NOT_USE", "仙人掌" },
            { "flower_rose", "玫瑰" },
            { "slime", "黏液块" },
            { "concrete_white", "白色混凝土" },
            { "stripped_spruce_log", "去皮云杉原木" },
            { "quartz_block_half", "石英半砖" },
            { "glass_block", "玻璃" },
            { "concrete_gray", "灰色混凝土" },
            { "planks_birch", "白桦木板" },
            { "bookshelf", "书架" },
            { "torch", "火把" },
            { "wall_torch", "墙上火把" }
        };

        public static string GetDisplayName(string internalName)
        {
            if (string.IsNullOrEmpty(internalName))
            {
                return "空";
            }

            return s_DisplayNames.TryGetValue(internalName, out string displayName) ? displayName : GetFallbackName(internalName);
        }

        private static string GetFallbackName(string internalName)
        {
            return internalName.Replace("_DO_NOT_USE", string.Empty).Replace('_', ' ');
        }
    }
}
