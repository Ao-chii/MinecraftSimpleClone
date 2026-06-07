/*
 * MinecraftHUD —— 仿 Minecraft 原版底部 HUD（血量红心 + 饥饿鸡腿）。
 *
 * 这是课程作业的自写代码，和原项目代码隔离在 CourseProject 文件夹里。
 *
 * 特点：
 *   - 红心 / 鸡腿的像素图案直接写在代码里，运行时用 Texture2D 生成，
 *     不依赖任何外部贴图素材。
 *   - 用普通 uGUI（UnityEngine.UI），和项目里的物品栏 HUD 保持一致。
 *   - 数值是写死的（全满），不做实际的血量 / 饥饿变化逻辑。
 *   - 位置、数量、大小都暴露在 Inspector 里，方便对齐物品栏。
 *
 * 用法：在 Hierarchy 里选中场景的 Canvas，右键 Create Empty，命名为
 * "Minecraft HUD"，给它 Add Component 添加本脚本，然后运行即可。
 */

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Minecraft.CourseProject
{
    [DisallowMultipleComponent]
    public class MinecraftHUD : MonoBehaviour
    {
        [Header("数量（写死的满值）")]
        [SerializeField] [Range(1, 20)] private int m_HeartCount = 10;   // 10 颗红心 = 20 点血
        [SerializeField] [Range(1, 20)] private int m_HungerCount = 10;  // 10 个鸡腿 = 20 点饱食度

        [Header("布局（参考分辨率 1920x1080）")]
        [SerializeField] private float m_IconSize = 36f;       // 单个图标显示边长（像素）
        [SerializeField] private float m_IconSpacing = 38f;    // 相邻图标的中心间距
        [SerializeField] private float m_BottomOffset = 92f;   // 整排距画面底部的高度
        [SerializeField] private float m_CenterGap = 24f;      // 红心组和鸡腿组之间的中间空隙
        [SerializeField] private bool m_DrawShadow = true;     // 图标背后加深色阴影，亮天空下也看得清

        // 生成出来的图标都挂在这个子物体下，方便整体管理 / 清理。
        private const string ContainerName = "HUD Icons";

        // ----- 像素图案（9x9）。每个字符代表一个像素，见下面的颜色表 -----

        // 红心：O=深色描边，R=红色，H=高光，'.'=透明
        private static readonly string[] HeartPixels =
        {
            ".OO...OO.",
            "OHRO.ORRO",
            "OHRRRRRRO",
            "ORRRRRRRO",
            ".ORRRRRO.",
            "..ORRRO..",
            "...ORO...",
            "....O....",
            ".........",
        };

        // 鸡腿：O=深色描边，M=肉（棕），B=骨头（米白），'.'=透明
        private static readonly string[] HungerPixels =
        {
            "...OOO...",
            "..OMMMO..",
            ".OMMMMMO.",
            ".OMMMMMO.",
            ".OMMMMO..",
            "OBOMMO...",
            "OBBOO....",
            ".OBBO....",
            "..OO.....",
        };

        private static readonly Dictionary<char, Color32> HeartColors = new Dictionary<char, Color32>
        {
            { 'O', new Color32(45, 10, 10, 255) },
            { 'R', new Color32(220, 30, 30, 255) },
            { 'H', new Color32(255, 130, 130, 255) },
        };

        private static readonly Dictionary<char, Color32> HungerColors = new Dictionary<char, Color32>
        {
            { 'O', new Color32(45, 25, 10, 255) },
            { 'M', new Color32(165, 95, 40, 255) },
            { 'B', new Color32(235, 222, 190, 255) },
        };

        private static readonly Color32 ShadowColor = new Color32(0, 0, 0, 110);


        private void Start()
        {
            Rebuild();
        }

        // 右键组件标题栏也能点这个菜单，方便在编辑器里调位置时即时重建。
        [ContextMenu("Rebuild HUD")]
        public void Rebuild()
        {
            Canvas canvas = GetComponentInParent<Canvas>();

            if (canvas == null)
            {
                canvas = FindObjectOfType<Canvas>();
            }

            if (canvas == null)
            {
                Debug.LogError("[MinecraftHUD] 场景里找不到 Canvas，无法创建 HUD。", this);
                return;
            }

            Transform container = PrepareContainer(canvas.transform);

            Sprite heart = BuildSprite(HeartPixels, HeartColors, "HeartSprite");
            Sprite hunger = BuildSprite(HungerPixels, HungerColors, "HungerSprite");

            // 红心组：从中间往左排
            float heartRightEdge = -m_CenterGap * 0.5f;
            for (int i = 0; i < m_HeartCount; i++)
            {
                float x = heartRightEdge - (i + 0.5f) * m_IconSpacing;
                CreateIcon(container, heart, "Heart" + i, x);
            }

            // 鸡腿组：从中间往右排
            float hungerLeftEdge = m_CenterGap * 0.5f;
            for (int i = 0; i < m_HungerCount; i++)
            {
                float x = hungerLeftEdge + (i + 0.5f) * m_IconSpacing;
                CreateIcon(container, hunger, "Hunger" + i, x);
            }
        }

        // 准备装图标的容器：已存在就清空重建，避免重复。
        private Transform PrepareContainer(Transform canvasTransform)
        {
            Transform existing = canvasTransform.Find(ContainerName);

            if (existing != null)
            {
                DestroyContainer(existing.gameObject);
            }

            GameObject go = new GameObject(ContainerName, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(canvasTransform, false);

            // 铺满整个 Canvas，内部用 anchoredPosition 精确摆放图标。
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private void CreateIcon(Transform parent, Sprite sprite, string iconName, float x)
        {
            if (m_DrawShadow)
            {
                // 阴影：同样的图，染黑半透明，向右下偏移 2 像素，先创建所以在底层。
                Image shadow = NewImage(parent, iconName + " Shadow", sprite, x + 2f, m_BottomOffset - 2f);
                shadow.color = ShadowColor;
            }

            NewImage(parent, iconName, sprite, x, m_BottomOffset);
        }

        private Image NewImage(Transform parent, string objName, Sprite sprite, float x, float y)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            // 锚点在画面底部中央，x 为相对中线的偏移，y 为距底部高度。
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(m_IconSize, m_IconSize);
            rt.anchoredPosition = new Vector2(x, y);

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false; // HUD 不挡鼠标点击
            return img;
        }

        // 把 9x9 的字符图案转成一张点过滤（像素风）的 Sprite。
        private static Sprite BuildSprite(string[] rows, Dictionary<char, Color32> palette, string texName)
        {
            int height = rows.Length;
            int width = rows[0].Length;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = texName,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };

            for (int y = 0; y < height; y++)
            {
                string row = rows[y];

                for (int x = 0; x < width; x++)
                {
                    // 图案数组第 0 行是最上面，而纹理坐标 y 从下往上，所以要翻转。
                    Color32 color = palette.TryGetValue(row[x], out Color32 c) ? c : new Color32(0, 0, 0, 0);
                    tex.SetPixel(x, height - 1 - y, color);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        // 编辑器下用 DestroyImmediate，运行时用 Destroy。
        private static void DestroyContainer(GameObject go)
        {
            if (Application.isPlaying)
            {
                Destroy(go);
            }
            else
            {
                DestroyImmediate(go);
            }
        }
    }
}
