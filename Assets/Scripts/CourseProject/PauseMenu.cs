/*
 * PauseMenu —— 仿 Minecraft 的游戏内暂停菜单。
 *
 * 这是课程作业的自写代码，和原项目代码隔离在 CourseProject 文件夹里。
 *
 * 行为：
 *   - 游戏中按 ESC 弹出暂停菜单：游戏冻结（Time.timeScale = 0）、鼠标放开、灰屏遮罩。
 *   - 暂停时禁用玩家控制（移动 / 视角 / 方块交互 / 物品栏输入），
 *     防止点菜单按钮时误操作世界。
 *   - 菜单按钮：Back to Game（继续）、Quit to Title（返回开始界面，带二次确认）。
 *   - 字体用开始界面同款像素字体 visitor1（Resources/Fonts/visitor1）。
 *
 * 自动挂载：进入非 StartScreen 的场景时自动生成，不需要手动往场景里加物体。
 */

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Minecraft.Entities;
using Minecraft.PlayerControls;

namespace Minecraft.CourseProject
{
    [DisallowMultipleComponent]
    public class PauseMenu : MonoBehaviour
    {
        private const string StartSceneName = "StartScreen";

        private static PauseMenu s_Instance;

        // 进入任意非开始界面的场景时，自动生成一个暂停菜单。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded += (scene, mode) => TrySpawn(scene);
            TrySpawn(SceneManager.GetActiveScene());
        }

        private static void TrySpawn(Scene scene)
        {
            if (scene.name == StartSceneName)
            {
                return;
            }

            if (s_Instance != null || FindObjectOfType<PauseMenu>() != null)
            {
                return;
            }

            new GameObject("Pause Menu", typeof(PauseMenu));
        }

        private bool m_Paused;
        private Font m_Font;

        private GameObject m_PausePanel;
        private GameObject m_ConfirmPanel;

        // 暂停时被禁用、恢复时还原的玩家控制组件。
        private PlayerEntity m_PlayerEntity;
        private BlockInteraction m_BlockInteraction;
        private PlayerInventoryInput m_InventoryInput;

        private void Awake()
        {
            // 防止重复实例。
            if (s_Instance != null && s_Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            s_Instance = this;

            m_Font = LoadPixelFont();
            EnsureEventSystem();
            BuildUI();
        }

        private void OnDestroy()
        {
            // 万一在暂停状态下场景被卸载，恢复时间流逝，避免新场景也是冻结的。
            if (m_Paused)
            {
                Time.timeScale = 1f;
            }

            if (s_Instance == this)
            {
                s_Instance = null;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (m_ConfirmPanel != null && m_ConfirmPanel.activeSelf)
                {
                    m_ConfirmPanel.SetActive(false); // 确认框打开时，ESC 先退回暂停菜单
                }
                else
                {
                    TogglePause();
                }
            }

            // 暂停期间每帧强制放开鼠标，盖过玩家控制器可能的锁定。
            if (m_Paused)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        // ---------------- 暂停 / 恢复 ----------------

        private void TogglePause()
        {
            if (m_Paused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        private void Pause()
        {
            m_Paused = true;
            Time.timeScale = 0f;

            SetPlayerControlEnabled(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (m_PausePanel != null) m_PausePanel.SetActive(true);
            if (m_ConfirmPanel != null) m_ConfirmPanel.SetActive(false);
        }

        private void Resume()
        {
            m_Paused = false;
            Time.timeScale = 1f;

            SetPlayerControlEnabled(true);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (m_PausePanel != null) m_PausePanel.SetActive(false);
            if (m_ConfirmPanel != null) m_ConfirmPanel.SetActive(false);
        }

        private void QuitToTitle()
        {
            // 切场景前务必还原时间流逝。
            Time.timeScale = 1f;
            m_Paused = false;
            SceneManager.LoadScene(StartSceneName);
        }

        // 找到玩家身上的控制组件并整体启用 / 禁用。
        private void SetPlayerControlEnabled(bool value)
        {
            if (m_PlayerEntity == null)
            {
                m_PlayerEntity = FindObjectOfType<PlayerEntity>();

                if (m_PlayerEntity != null)
                {
                    m_BlockInteraction = m_PlayerEntity.GetComponent<BlockInteraction>();
                    m_InventoryInput = m_PlayerEntity.GetComponent<PlayerInventoryInput>();
                }
            }

            if (m_PlayerEntity != null) m_PlayerEntity.enabled = value;
            if (m_BlockInteraction != null) m_BlockInteraction.enabled = value;
            if (m_InventoryInput != null) m_InventoryInput.enabled = value;
        }

        // ---------------- UI 搭建 ----------------

        private void BuildUI()
        {
            Canvas canvas = CreateCanvas();

            // 暂停主面板：灰屏遮罩 + 标题 + 两个按钮，默认隐藏。
            m_PausePanel = CreateFullScreenPanel(canvas.transform, "Pause Panel", new Color(0.1f, 0.1f, 0.1f, 0.6f));

            CreateLabel(m_PausePanel.transform, "Game Paused", 40, new Vector2(0, 140), 600, FontStyle.Bold);
            CreateButton(m_PausePanel.transform, "Back to Game", new Vector2(0, 30), Resume);
            CreateButton(m_PausePanel.transform, "Quit to Title", new Vector2(0, -34), ShowConfirm);

            m_PausePanel.SetActive(false);

            // 返回确认面板：更深的遮罩 + 提示 + Yes / Cancel，默认隐藏。
            m_ConfirmPanel = CreateFullScreenPanel(canvas.transform, "Confirm Panel", new Color(0, 0, 0, 0.8f));

            CreateLabel(m_ConfirmPanel.transform, "Return to title screen?", 30, new Vector2(0, 70), 700, FontStyle.Bold);
            CreateLabel(m_ConfirmPanel.transform, "Unsaved progress will be lost.", 18, new Vector2(0, 28), 700, FontStyle.Normal);
            CreateButton(m_ConfirmPanel.transform, "Yes, quit", new Vector2(-110, -40), QuitToTitle, 200);
            CreateButton(m_ConfirmPanel.transform, "Cancel", new Vector2(110, -40), HideConfirm, 200);

            m_ConfirmPanel.SetActive(false);
        }

        private void ShowConfirm()
        {
            if (m_ConfirmPanel != null) m_ConfirmPanel.SetActive(true);
        }

        private void HideConfirm()
        {
            if (m_ConfirmPanel != null) m_ConfirmPanel.SetActive(false);
        }

        private Canvas CreateCanvas()
        {
            GameObject go = new GameObject("Pause Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);

            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // 盖在 HUD / 物品栏之上

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(800, 600);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        // 全屏遮罩面板。它的 Image 拦截点击，避免穿透到下层 UI / 世界。
        private GameObject CreateFullScreenPanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;

            return go;
        }

        private Text CreateLabel(Transform parent, string content, int fontSize, Vector2 position, float width, FontStyle style)
        {
            GameObject go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(width, fontSize + 12);

            Text text = go.GetComponent<Text>();
            text.text = content;
            text.font = m_Font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.95f, 0.95f, 0.95f, 1);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.7f);
            shadow.effectDistance = new Vector2(2, -2);

            return text;
        }

        // MC 风格灰色按钮 + 像素字标签 + 悬停提亮。
        private Button CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick, float width = 320)
        {
            GameObject go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(width, 44);

            Image image = go.GetComponent<Image>();
            image.color = new Color(0.42f, 0.42f, 0.42f, 1);

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.42f, 0.42f, 0.42f, 1);
            colors.highlightedColor = new Color(0.55f, 0.62f, 0.55f, 1); // 悬停偏绿，像 MC 选中态
            colors.pressedColor = new Color(0.32f, 0.32f, 0.32f, 1);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.3f, 0.3f, 0.3f, 0.5f);
            colors.colorMultiplier = 1;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            // 深色描边，模拟 MC 按钮的边框。
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, 0.6f);
            outline.effectDistance = new Vector2(2, -2);

            // 按钮文字（子物体）。
            GameObject textGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            RectTransform textRect = textGO.GetComponent<RectTransform>();
            textRect.SetParent(go.transform, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text text = textGO.GetComponent<Text>();
            text.text = label;
            text.font = m_Font;
            text.fontSize = 24;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.95f, 0.95f, 0.95f, 1);
            text.raycastTarget = false; // 让点击落到按钮 Image 上

            return button;
        }

        // ---------------- 工具 ----------------

        private Font LoadPixelFont()
        {
            Font font = Resources.Load<Font>("Fonts/visitor1");

            if (font != null)
            {
                return font;
            }

            Debug.LogWarning("[PauseMenu] 找不到 Resources/Fonts/visitor1，已退回内置字体。", this);

            try
            {
                Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (builtin != null)
                {
                    return builtin;
                }
            }
            catch
            {
            }

            return Font.CreateDynamicFontFromOSFont("Arial", 24);
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }
}
