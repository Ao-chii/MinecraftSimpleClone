using System.Text;
using Minecraft.Lua;
using UnityEngine;
using UnityEngine.UI;

namespace Minecraft.PlayerControls
{
    [DisallowMultipleComponent]
    public class PlayerHotbarView : MonoBehaviour, ILuaCallCSharp
    {
        private const string ItemBarName = "Item Bar";
        private const string SlotIconName = "Inventory Icon";
        private const string SlotTextName = "Inventory Text";

        [SerializeField] private Color m_NormalSlotColor = new Color(1, 1, 1, 0.2f);
        [SerializeField] private Color m_SelectedSlotColor = new Color(1, 0.84f, 0.25f, 0.65f);
        [SerializeField] private Color m_TextColor = new Color(0, 0, 0, 0.95f);
        [SerializeField] [Range(1, 1.25f)] private float m_SelectedSlotScale = 1.08f;
        [SerializeField] private Transform m_ItemBar;
        [SerializeField] private Text m_CurrentHandText;
        [SerializeField] private Image[] m_SlotImages = new Image[PlayerInventory.HotbarSize];
        [SerializeField] private Image[] m_SlotIconImages = new Image[PlayerInventory.HotbarSize];
        [SerializeField] private Text[] m_SlotTexts = new Text[PlayerInventory.HotbarSize];
        [SerializeField] private bool m_CreateMissingSlotIcons = true;
        [SerializeField] private bool m_CreateMissingSlotTexts = true;

        private readonly StringBuilder m_StringBuilder = new StringBuilder(16);
        private readonly StringBuilder m_AbbreviationBuilder = new StringBuilder(5);

        private PlayerInventory m_Inventory;

        public void Initialize(PlayerInventory inventory, Text currentHandText)
        {
            if (m_Inventory != null)
            {
                m_Inventory.Changed -= Refresh;
            }

            m_Inventory = inventory;

            if (currentHandText != null)
            {
                m_CurrentHandText = currentHandText;
            }

            if (m_Inventory != null)
            {
                m_Inventory.Changed += Refresh;
            }

            Refresh(m_Inventory);
        }

        private void OnDestroy()
        {
            if (m_Inventory != null)
            {
                m_Inventory.Changed -= Refresh;
            }
        }

        private void Refresh(PlayerInventory inventory)
        {
            if (inventory == null)
            {
                return;
            }

            EnsureSlots();
            UpdateCurrentHandText(inventory);

            if (m_SlotImages == null || m_SlotTexts == null)
            {
                return;
            }

            for (int i = 0; i < PlayerInventory.HotbarSize; i++)
            {
                PlayerInventorySlot slot = inventory.GetSlot(i);
                bool selected = i == inventory.SelectedIndex;
                bool hasIcon = UpdateSlotIcon(i, slot);

                if (m_SlotImages[i] != null)
                {
                    m_SlotImages[i].color = selected ? m_SelectedSlotColor : m_NormalSlotColor;
                    m_SlotImages[i].transform.localScale = Vector3.one * (selected ? m_SelectedSlotScale : 1);
                }

                if (m_SlotTexts[i] != null)
                {
                    m_SlotTexts[i].text = GetSlotText(i, slot, hasIcon);
                }
            }
        }

        private bool UpdateSlotIcon(int index, PlayerInventorySlot slot)
        {
            if (m_SlotIconImages == null || index < 0 || index >= m_SlotIconImages.Length || m_SlotIconImages[index] == null)
            {
                return false;
            }

            Image iconImage = m_SlotIconImages[index];

            if (slot == null || slot.IsEmpty)
            {
                iconImage.enabled = false;
                iconImage.sprite = null;
                return false;
            }

            Sprite icon = BlockIconUtility.GetIcon(World.Active, slot.BlockName);

            if (icon == null)
            {
                iconImage.enabled = false;
                iconImage.sprite = null;
                return false;
            }

            iconImage.enabled = true;
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.color = Color.white;
            return true;
        }

        private void EnsureSlots()
        {
            EnsureSlotArrays();

            if (m_ItemBar != null)
            {
                m_ItemBar.gameObject.SetActive(true);
            }

            if (HasCompleteSlotBinding())
            {
                return;
            }

            if (m_ItemBar == null)
            {
                m_ItemBar = FindSceneTransform(ItemBarName);
            }

            if (m_ItemBar == null)
            {
                return;
            }

            m_ItemBar.gameObject.SetActive(true);

            for (int i = 0; i < m_ItemBar.childCount; i++)
            {
                Transform child = m_ItemBar.GetChild(i);

                if (i >= PlayerInventory.HotbarSize)
                {
                    child.gameObject.SetActive(false);
                    continue;
                }

                child.gameObject.SetActive(true);

                if (m_SlotImages[i] == null)
                {
                    m_SlotImages[i] = child.GetComponent<Image>();
                }

                if (m_SlotIconImages[i] == null && m_CreateMissingSlotIcons)
                {
                    m_SlotIconImages[i] = GetOrCreateSlotIcon(child);
                }

                if (m_SlotTexts[i] == null && m_CreateMissingSlotTexts)
                {
                    m_SlotTexts[i] = GetOrCreateSlotText(child);
                }
            }
        }

        private void EnsureSlotArrays()
        {
            if (m_SlotImages == null || m_SlotImages.Length != PlayerInventory.HotbarSize)
            {
                Image[] oldImages = m_SlotImages;
                m_SlotImages = new Image[PlayerInventory.HotbarSize];

                if (oldImages != null)
                {
                    System.Array.Copy(oldImages, m_SlotImages, Mathf.Min(oldImages.Length, m_SlotImages.Length));
                }
            }

            if (m_SlotTexts == null || m_SlotTexts.Length != PlayerInventory.HotbarSize)
            {
                Text[] oldTexts = m_SlotTexts;
                m_SlotTexts = new Text[PlayerInventory.HotbarSize];

                if (oldTexts != null)
                {
                    System.Array.Copy(oldTexts, m_SlotTexts, Mathf.Min(oldTexts.Length, m_SlotTexts.Length));
                }
            }

            if (m_SlotIconImages == null || m_SlotIconImages.Length != PlayerInventory.HotbarSize)
            {
                Image[] oldIcons = m_SlotIconImages;
                m_SlotIconImages = new Image[PlayerInventory.HotbarSize];

                if (oldIcons != null)
                {
                    System.Array.Copy(oldIcons, m_SlotIconImages, Mathf.Min(oldIcons.Length, m_SlotIconImages.Length));
                }
            }
        }

        private bool HasCompleteSlotBinding()
        {
            for (int i = 0; i < PlayerInventory.HotbarSize; i++)
            {
                if (m_SlotImages[i] == null || m_SlotTexts[i] == null)
                {
                    return false;
                }

                if (m_CreateMissingSlotIcons && m_SlotIconImages[i] == null)
                {
                    return false;
                }
            }

            return true;
        }

        private void UpdateCurrentHandText(PlayerInventory inventory)
        {
            if (m_CurrentHandText == null)
            {
                return;
            }

            PlayerInventorySlot slot = inventory.GetSelectedSlot();

            if (slot == null || slot.IsEmpty)
            {
                m_CurrentHandText.text = BlockDisplayNameUtility.GetDisplayName(null);
                return;
            }

            m_CurrentHandText.text = BlockDisplayNameUtility.GetDisplayName(slot.BlockName) + " x" + slot.Count;
        }

        private string GetSlotText(int index, PlayerInventorySlot slot, bool hasIcon)
        {
            m_StringBuilder.Length = 0;
            m_StringBuilder.Append(index + 1);

            if (slot == null || slot.IsEmpty)
            {
                return m_StringBuilder.ToString();
            }

            if (hasIcon)
            {
                m_StringBuilder.Append("\n\n");
                m_StringBuilder.Append(slot.Count);
                return m_StringBuilder.ToString();
            }

            m_StringBuilder.Append('\n');
            m_StringBuilder.Append(Abbreviate(BlockDisplayNameUtility.GetDisplayName(slot.BlockName)));
            m_StringBuilder.Append('\n');
            m_StringBuilder.Append(slot.Count);
            return m_StringBuilder.ToString();
        }

        private string Abbreviate(string blockName)
        {
            if (string.IsNullOrEmpty(blockName))
            {
                return string.Empty;
            }

            if (blockName.Length <= 5)
            {
                return blockName;
            }

            m_AbbreviationBuilder.Length = 0;
            m_AbbreviationBuilder.Append(char.ToUpperInvariant(blockName[0]));

            for (int i = 1; i < blockName.Length && m_AbbreviationBuilder.Length < 5; i++)
            {
                if (blockName[i - 1] == '_' && blockName[i] != '_')
                {
                    m_AbbreviationBuilder.Append(char.ToUpperInvariant(blockName[i]));
                }
            }

            if (m_AbbreviationBuilder.Length == 1)
            {
                m_AbbreviationBuilder.Length = 0;
                m_AbbreviationBuilder.Append(blockName, 0, 5);
            }

            return m_AbbreviationBuilder.ToString();
        }

        private Image GetOrCreateSlotIcon(Transform slot)
        {
            Transform iconTransform = slot.Find(SlotIconName);
            Image icon = iconTransform != null ? iconTransform.GetComponent<Image>() : null;

            if (icon != null)
            {
                icon.transform.SetAsFirstSibling();
                return icon;
            }

            GameObject iconGO = new GameObject(SlotIconName, typeof(RectTransform));
            iconGO.layer = slot.gameObject.layer;

            RectTransform rect = iconGO.GetComponent<RectTransform>();
            rect.SetParent(slot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8, 8);
            rect.offsetMax = new Vector2(-8, -8);
            rect.SetAsFirstSibling();

            icon = iconGO.AddComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            icon.enabled = false;
            return icon;
        }

        private Text GetOrCreateSlotText(Transform slot)
        {
            Transform textTransform = slot.Find(SlotTextName);
            Text text = textTransform != null ? textTransform.GetComponent<Text>() : null;

            if (text != null)
            {
                text.transform.SetAsLastSibling();
                return text;
            }

            GameObject textGO = new GameObject(SlotTextName, typeof(RectTransform));
            textGO.layer = slot.gameObject.layer;

            RectTransform rect = textGO.GetComponent<RectTransform>();
            rect.SetParent(slot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(2, 2);
            rect.offsetMax = new Vector2(-2, -2);

            text = textGO.AddComponent<Text>();
            text.font = GetDefaultFont();
            text.alignment = TextAnchor.MiddleCenter;
            text.color = m_TextColor;
            text.fontSize = 12;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 8;
            text.resizeTextMaxSize = 12;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            text.transform.SetAsLastSibling();
            return text;
        }

        private Font GetDefaultFont()
        {
            if (m_CurrentHandText != null && m_CurrentHandText.font != null)
            {
                return m_CurrentHandText.font;
            }

            try
            {
                return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch
            {
                return Font.CreateDynamicFontFromOSFont("Arial", 12);
            }
        }

        private Transform FindSceneTransform(string objectName)
        {
            Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();

            for (int i = 0; i < transforms.Length; i++)
            {
                Transform transform = transforms[i];

                if (transform.name == objectName && transform.gameObject.scene.IsValid())
                {
                    return transform;
                }
            }

            return null;
        }
    }
}
