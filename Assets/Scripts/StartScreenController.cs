/*
 * StartScreenController —— 仿原版 Minecraft 标题界面。
 *
 * 这是课程作业的自写代码。视觉素材（石质 logo、模糊全景背景、石质按钮、
 * 像素字体 hellovetica / visitor1）来自参考开源项目 MinecraftClone
 * (github.com/Shedelbower/MinecraftClone)，复制到本项目的 Resources 下，
 * 仅用于课程学习演示。
 *
 * 运行时全程序化搭建 UI：挂在场景的 Start Screen Bootstrap 物体上即可，
 * 不需要在编辑器里手动摆放控件。
 *
 * 布局（画布 800x600）：
 *   - 全屏模糊全景背景 + 半透明压暗层
 *   - 居中石质 MINECRAFT logo
 *   - logo 右上方脉动的黄色 splash（随机文字）
 *   - 竖排两个石质按钮：Singleplayer（进游戏）/ About（致谢面板）
 *   - 左下版本号、右下说明
 */

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Minecraft
{
    [DisallowMultipleComponent]
    public class StartScreenController : MonoBehaviour
    {
        [SerializeField] private string m_TargetSceneName = "SinglePlayer";

        // 点击开始后，先显示加载画面这么久（秒），再切场景。
        private const float LoadingDuration = 0.5f;

        // splash 随机文字池（沿用参考项目的英文梗）。
        private static readonly string[] SplashPool =
        {
            "Hello darkness my old friend...",
            "Hey Vsauce, Michael here",
            "yOu CaN`t MaKe AnOtHeR MiNeCrAfT cLoNe",
            "More blocks than JS frameworks",
            "Now gluten free!",
            "Real programmers code in binary",
            "SyntaxError: unexpected spanish inquisition",
            "That's a lotta damage!",
            "Feel the power of Flex Tape!",
            "Machine learning is just a bunch of IF statements",
            "Well it works on my machine",
            "100% handcrafted blocks!",
        };

        private RectTransform m_BackgroundRect;
        private RectTransform m_SplashRect;
        private Button m_PlayButton;
        private Button m_AboutButton;
        private GameObject m_AboutPanel;
        private GameObject m_LoadingOverlay;

        private bool m_Loading;
        private float m_LoadingTimer;

        private void Awake()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            EnsureCamera();
            EnsureEventSystem();
            BuildUI();
        }

        private void Update()
        {
            UpdateBackground();
            UpdateSplash();
            UpdateLoading();
        }

        // ---------------- UI 搭建 ----------------

        private void BuildUI()
        {
            Canvas canvas = CreateCanvas();
            CreateBackground(canvas.transform);
            CreatePanoramaShade(canvas.transform);
            CreateLogo(canvas.transform);
            CreateSplash(canvas.transform);

            m_PlayButton = CreateButton(canvas.transform, "Play Button", "singleplayer_button", "Singleplayer", new Vector2(0, 0), OnPlayClicked);
            m_AboutButton = CreateButton(canvas.transform, "About Button", "about_button", "About", new Vector2(0, -58), ToggleAbout);

            CreateFooter(canvas.transform);
            CreateAboutPanel(canvas.transform);   // 默认隐藏
            CreateLoadingOverlay(canvas.transform); // 默认隐藏
        }

        private Canvas CreateCanvas()
        {
            GameObject go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(800, 600);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0;

            return canvas;
        }

        // 全屏模糊全景背景。用 RawImage 直接吃 Texture，省去建 Sprite。
        private void CreateBackground(Transform parent)
        {
            GameObject go = new GameObject("Background", typeof(RectTransform), typeof(RawImage));
            m_BackgroundRect = go.GetComponent<RectTransform>();
            m_BackgroundRect.SetParent(parent, false);
            m_BackgroundRect.anchorMin = new Vector2(0.5f, 0.5f);
            m_BackgroundRect.anchorMax = new Vector2(0.5f, 0.5f);
            m_BackgroundRect.pivot = new Vector2(0.5f, 0.5f);
            m_BackgroundRect.anchoredPosition = Vector2.zero;
            // 比画布略大，留出缓慢缩放（呼吸）的余量，避免露边。
            m_BackgroundRect.sizeDelta = new Vector2(1000, 720);

            RawImage image = go.GetComponent<RawImage>();
            Texture2D tex = LoadTex("start_scree_background");
            image.raycastTarget = false;

            if (tex != null)
            {
                image.texture = tex;
            }
            else
            {
                image.color = new Color(0.46f, 0.68f, 0.93f, 1); // 缺图时退回天蓝
            }
        }

        // 半透明压暗层，让前景文字/按钮更清楚。
        private void CreatePanoramaShade(Transform parent)
        {
            GameObject go = new GameObject("Shade", typeof(RectTransform), typeof(Image));
            SetFullScreen(go.transform, parent);

            Image image = go.GetComponent<Image>();
            image.color = new Color(0, 0, 0, 0.28f);
            image.raycastTarget = false;
        }

        private void CreateLogo(Transform parent)
        {
            GameObject go = new GameObject("Logo", typeof(RectTransform), typeof(Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0, 149.1f);
            rect.sizeDelta = new Vector2(600, 150);

            Image image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;

            Sprite logo = MakeSprite(LoadTex("minecraft_logo"));

            if (logo != null)
            {
                image.sprite = logo;
            }
            else
            {
                // 缺图退回纯文字，至少不空。
                image.color = new Color(0, 0, 0, 0);
                CreateText("Logo Fallback", go.transform, "MINECRAFT", 48, TextAnchor.MiddleCenter, Color.white);
            }
        }

        private void CreateSplash(Transform parent)
        {
            GameObject go = CreateText("Splash Text", parent, GetRandomSplash(), 20, TextAnchor.MiddleCenter, new Color(1, 0.95f, 0, 1));
            m_SplashRect = go.GetComponent<RectTransform>();
            m_SplashRect.anchorMin = new Vector2(0.5f, 0.5f);
            m_SplashRect.anchorMax = new Vector2(0.5f, 0.5f);
            m_SplashRect.pivot = new Vector2(0.5f, 0.5f);
            m_SplashRect.anchoredPosition = new Vector2(164.09f, 122.4f);
            m_SplashRect.sizeDelta = new Vector2(400, 50);
            m_SplashRect.localRotation = Quaternion.Euler(0, 0, 13.4f);

            Text splash = go.GetComponent<Text>();
            splash.font = LoadFont("hellovetica");
            splash.fontStyle = FontStyle.Bold;

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.26f, 0.18f, 0, 1);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }

        // 通用按钮：石质底图（文字烤在图里）+ 悬停提亮。缺图时退回纯色 + 叠字。
        private Button CreateButton(Transform parent, string objName, string texName, string fallbackLabel, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = new Vector3(0.7f, 0.7f, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(600, 60);

            Image image = go.GetComponent<Image>();
            Sprite sprite = MakeSprite(LoadTex(texName));

            if (sprite != null)
            {
                image.sprite = sprite;
                image.color = Color.white;
            }
            else
            {
                // 缺图退回灰色块 + 文字标签。
                image.color = new Color(0.45f, 0.45f, 0.45f, 1);
                GameObject label = CreateText("Label", go.transform, fallbackLabel, 26, TextAnchor.MiddleCenter, new Color(0.9f, 0.9f, 0.9f, 1));
                SetFullScreen(label.transform, go.transform);
            }

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            colors.colorMultiplier = 1;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            return button;
        }

        private void CreateFooter(Transform parent)
        {
            Font pixel = LoadFont("visitor1");

            GameObject leftGO = CreateText("Version Text", parent, "MinecraftClone-Unity 2022.3", 16, TextAnchor.LowerLeft, new Color(0.86f, 0.86f, 0.86f, 1));
            leftGO.GetComponent<Text>().font = pixel;
            RectTransform leftRect = leftGO.GetComponent<RectTransform>();
            leftRect.anchorMin = Vector2.zero;
            leftRect.anchorMax = Vector2.zero;
            leftRect.pivot = Vector2.zero;
            leftRect.anchoredPosition = new Vector2(8, 6);
            leftRect.sizeDelta = new Vector2(360, 24);

            GameObject rightGO = CreateText("Notice Text", parent, "Course Demo - Not for distribution", 16, TextAnchor.LowerRight, new Color(0.86f, 0.86f, 0.86f, 1));
            rightGO.GetComponent<Text>().font = pixel;
            RectTransform rightRect = rightGO.GetComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(1, 0);
            rightRect.anchorMax = new Vector2(1, 0);
            rightRect.pivot = new Vector2(1, 0);
            rightRect.anchoredPosition = new Vector2(-8, 6);
            rightRect.sizeDelta = new Vector2(360, 24);
        }

        // About 致谢面板：默认隐藏，点 About 切换，点面板任意处关闭。
        private void CreateAboutPanel(Transform parent)
        {
            GameObject panel = new GameObject("About Panel", typeof(RectTransform), typeof(Image), typeof(Button));
            SetFullScreen(panel.transform, parent);

            Image bg = panel.GetComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.82f);

            // 点背景关闭。
            panel.GetComponent<Button>().onClick.AddListener(() => m_AboutPanel.SetActive(false));

            const string about =
                "MinecraftClone-Unity\n\n" +
                "A course-project demo\n" +
                "Unity-based Minecraft-style sandbox\n\n" +
                "Start screen assets from\n" +
                "Shedelbower/MinecraftClone (open source)\n" +
                "For learning only - do not distribute\n\n" +
                "(click anywhere to return)";

            GameObject text = CreateText("About Text", panel.transform, about, 22, TextAnchor.MiddleCenter, new Color(0.95f, 0.95f, 0.95f, 1));
            text.GetComponent<Text>().raycastTarget = false; // 不挡住背景的关闭点击
            RectTransform textRect = text.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.sizeDelta = new Vector2(700, 400);

            panel.SetActive(false);
            m_AboutPanel = panel;
        }

        // 加载过渡画面：默认隐藏，点开始后显示。
        private void CreateLoadingOverlay(Transform parent)
        {
            GameObject overlay = new GameObject("Loading Overlay", typeof(RectTransform), typeof(Image));
            SetFullScreen(overlay.transform, parent);

            Image image = overlay.GetComponent<Image>();
            Sprite sprite = MakeSprite(LoadTex("background_loading"));

            if (sprite != null)
            {
                // 这张图自带 "Loading world / Building terrain" 文字，不要再叠字，否则重复。
                image.sprite = sprite;
                image.color = Color.white;
            }
            else
            {
                // 只有缺图时才用纯色 + 文字兜底。
                image.color = new Color(0.07f, 0.05f, 0.04f, 1);
                GameObject text = CreateText("Loading Text", overlay.transform, "Loading world", 28, TextAnchor.MiddleCenter, Color.white);
                text.GetComponent<Text>().font = LoadFont("visitor1");
                SetFullScreen(text.transform, overlay.transform);
            }

            overlay.SetActive(false);
            m_LoadingOverlay = overlay;
        }

        // ---------------- 交互 ----------------

        private void OnPlayClicked()
        {
            if (m_Loading)
            {
                return;
            }

            m_Loading = true;
            m_LoadingTimer = 0;

            if (m_PlayButton != null) m_PlayButton.interactable = false;
            if (m_AboutButton != null) m_AboutButton.interactable = false;
            if (m_LoadingOverlay != null) m_LoadingOverlay.SetActive(true);
        }

        private void ToggleAbout()
        {
            if (m_AboutPanel != null)
            {
                m_AboutPanel.SetActive(!m_AboutPanel.activeSelf);
            }
        }

        // ---------------- 每帧更新 ----------------

        private void UpdateBackground()
        {
            if (m_BackgroundRect == null)
            {
                return;
            }

            // 极缓慢呼吸缩放，给静态背景一点生气。
            float scale = 1f + Mathf.Sin(Time.unscaledTime * 0.18f) * 0.025f;
            m_BackgroundRect.localScale = new Vector3(scale, scale, 1);
        }

        private void UpdateSplash()
        {
            if (m_SplashRect == null)
            {
                return;
            }

            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3.1f) * 0.08f;
            m_SplashRect.localScale = new Vector3(pulse, pulse, 1);
        }

        private void UpdateLoading()
        {
            if (!m_Loading)
            {
                return;
            }

            m_LoadingTimer += Time.unscaledDeltaTime;

            if (m_LoadingTimer >= LoadingDuration)
            {
                SceneManager.LoadScene(m_TargetSceneName);
            }
        }

        // ---------------- 资源加载助手 ----------------

        private Texture2D LoadTex(string name)
        {
            Texture2D tex = Resources.Load<Texture2D>("StartScreen/" + name);

            if (tex == null)
            {
                Debug.LogWarning($"[StartScreen] 找不到贴图 Resources/StartScreen/{name}，已退回占位。", this);
            }

            return tex;
        }

        private Sprite MakeSprite(Texture2D tex)
        {
            if (tex == null)
            {
                return null;
            }

            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100);
        }

        private Font LoadFont(string name)
        {
            Font font = Resources.Load<Font>("Fonts/" + name);

            if (font != null)
            {
                return font;
            }

            Debug.LogWarning($"[StartScreen] 找不到字体 Resources/Fonts/{name}，已退回内置字体。", this);
            return GetDefaultFont();
        }

        // ---------------- 通用工具 ----------------

        private GameObject CreateText(string name, Transform parent, string text, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            Text uiText = go.GetComponent<Text>();
            uiText.text = text;
            uiText.font = GetDefaultFont();
            uiText.fontSize = fontSize;
            uiText.alignment = alignment;
            uiText.color = color;
            uiText.horizontalOverflow = HorizontalWrapMode.Overflow;
            uiText.verticalOverflow = VerticalWrapMode.Overflow;
            uiText.raycastTarget = false;

            return go;
        }

        private RectTransform SetFullScreen(Transform transform, Transform parent)
        {
            RectTransform rect = transform.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private Font GetDefaultFont()
        {
            try
            {
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null)
                {
                    return font;
                }
            }
            catch
            {
            }

            return Font.CreateDynamicFontFromOSFont("Arial", 24);
        }

        private string GetRandomSplash()
        {
            return SplashPool[Random.Range(0, SplashPool.Length)];
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        // 纯色相机即可：UI 是 ScreenSpaceOverlay，不依赖相机渲染，相机只承载 AudioListener。
        private Camera EnsureCamera()
        {
            Camera camera = Camera.main;

            if (camera == null)
            {
                GameObject go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                go.tag = "MainCamera";
                camera = go.GetComponent<Camera>();
            }

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.46f, 0.68f, 0.93f, 1);
            camera.orthographic = true;

            return camera;
        }
    }
}
