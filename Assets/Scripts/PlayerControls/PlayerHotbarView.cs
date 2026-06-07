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
        private const string SlotTextName = "Inventory Text";

        [SerializeField] private Color m_NormalSlotColor = new Color(1, 1, 1, 0.2f);
        [SerializeField] private Color m_SelectedSlotColor = new Color(1, 0.84f, 0.25f, 0.65f);
        [SerializeField] private Color m_TextColor = new Color(0, 0, 0, 0.95f);

        private readonly StringBuilder m_StringBuilder = new StringBuilder(16);
        private readonly StringBuilder m_AbbreviationBuilder = new StringBuilder(5);

        private PlayerInventory m_Inventory;
        private Text m_CurrentHandText;
        private Image[] m_SlotImages;
        private Text[] m_SlotTexts;

        public void Initialize(PlayerInventory inventory, Text currentHandText)
        {
            if (m_Inventory != null)
            {
                m_Inventory.Changed -= Refresh;
            }

            m_Inventory = inventory;
            m_CurrentHandText = currentHandText;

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

                if (m_SlotImages[i] != null)
                {
                    m_SlotImages[i].color = i == inventory.SelectedIndex ? m_SelectedSlotColor : m_NormalSlotColor;
                }

                if (m_SlotTexts[i] != null)
                {
                    m_SlotTexts[i].text = GetSlotText(i, slot);
                }
            }
        }

        private void EnsureSlots()
        {
            if (m_SlotImages != null && m_SlotTexts != null)
            {
                return;
            }

            Transform itemBar = FindSceneTransform(ItemBarName);

            if (itemBar == null)
            {
                return;
            }

            itemBar.gameObject.SetActive(true);

            m_SlotImages = new Image[PlayerInventory.HotbarSize];
            m_SlotTexts = new Text[PlayerInventory.HotbarSize];

            for (int i = 0; i < itemBar.childCount; i++)
            {
                Transform child = itemBar.GetChild(i);

                if (i >= PlayerInventory.HotbarSize)
                {
                    child.gameObject.SetActive(false);
                    continue;
                }

                child.gameObject.SetActive(true);
                m_SlotImages[i] = child.GetComponent<Image>();
                m_SlotTexts[i] = GetOrCreateSlotText(child);
            }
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
                m_CurrentHandText.text = "empty";
                return;
            }

            m_CurrentHandText.text = slot.BlockName + " x" + slot.Count;
        }

        private string GetSlotText(int index, PlayerInventorySlot slot)
        {
            m_StringBuilder.Length = 0;
            m_StringBuilder.Append(index + 1);

            if (slot == null || slot.IsEmpty)
            {
                return m_StringBuilder.ToString();
            }

            m_StringBuilder.Append('\n');
            m_StringBuilder.Append(Abbreviate(slot.BlockName));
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

        private Text GetOrCreateSlotText(Transform slot)
        {
            Transform textTransform = slot.Find(SlotTextName);
            Text text = textTransform != null ? textTransform.GetComponent<Text>() : null;

            if (text != null)
            {
                return text;
            }

            GameObject textGO = new GameObject(SlotTextName);
            textGO.layer = slot.gameObject.layer;
            textGO.transform.SetParent(slot, false);

            RectTransform rect = textGO.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(2, 2);
            rect.offsetMax = new Vector2(-2, -2);

            text = textGO.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.color = m_TextColor;
            text.fontSize = 12;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 8;
            text.resizeTextMaxSize = 12;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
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
