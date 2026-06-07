using System.Collections.Generic;
using Minecraft.Configurations;
using UnityEngine;

namespace Minecraft.PlayerControls
{
    public static class BlockIconUtility
    {
        private static readonly Dictionary<string, Sprite> s_IconCache = new Dictionary<string, Sprite>();
        private static readonly int[] s_PreferredFaces =
        {
            (int)BlockFace.PositiveY,
            (int)BlockFace.PositiveZ,
            (int)BlockFace.NegativeZ,
            (int)BlockFace.PositiveX,
            (int)BlockFace.NegativeX,
            (int)BlockFace.NegativeY
        };

        public static Sprite GetIcon(IWorld world, string blockName)
        {
            if (world == null || string.IsNullOrEmpty(blockName))
            {
                return null;
            }

            if (s_IconCache.TryGetValue(blockName, out Sprite cachedIcon))
            {
                return cachedIcon;
            }

            Sprite icon = CreateIcon(world, blockName);
            s_IconCache[blockName] = icon;
            return icon;
        }

        private static Sprite CreateIcon(IWorld world, string blockName)
        {
            if (!TryGetBlock(world, blockName, out BlockData block) || !TryGetTextureIndex(block, out int textureIndex))
            {
                return null;
            }

            Texture2DArray textureArray = world.BlockDataTable.GetTextureArray();

            if (textureArray == null || textureIndex < 0 || textureIndex >= textureArray.depth)
            {
                return null;
            }

            try
            {
                Texture2D texture = new Texture2D(textureArray.width, textureArray.height, textureArray.format, false)
                {
                    name = blockName + "_inventory_icon",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };

                Graphics.CopyTexture(textureArray, textureIndex, 0, texture, 0, 0);
                return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
            }
            catch
            {
                return null;
            }
        }

        private static bool TryGetBlock(IWorld world, string blockName, out BlockData block)
        {
            block = null;

            if (world.BlockDataTable == null)
            {
                return false;
            }

            try
            {
                block = world.BlockDataTable.GetBlock(blockName);
            }
            catch (KeyNotFoundException)
            {
                return false;
            }

            return block != null;
        }

        private static bool TryGetTextureIndex(BlockData block, out int textureIndex)
        {
            textureIndex = -1;

            if (block.Textures == null || block.Textures.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < s_PreferredFaces.Length; i++)
            {
                if (TryGetTextureIndex(block, s_PreferredFaces[i], out textureIndex))
                {
                    return true;
                }
            }

            for (int i = 0; i < block.Textures.Length; i++)
            {
                if (TryGetTextureIndex(block, i, out textureIndex))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryGetTextureIndex(BlockData block, int faceIndex, out int textureIndex)
        {
            textureIndex = -1;

            if (faceIndex < 0 || faceIndex >= block.Textures.Length)
            {
                return false;
            }

            int?[] textureSet = block.Textures[faceIndex];

            if (textureSet == null || textureSet.Length == 0 || !textureSet[0].HasValue)
            {
                return false;
            }

            textureIndex = textureSet[0].Value;
            return true;
        }
    }
}
