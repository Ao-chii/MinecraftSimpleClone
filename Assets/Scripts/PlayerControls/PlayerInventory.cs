using System;
using Minecraft.Lua;
using UnityEngine;

namespace Minecraft.PlayerControls
{
    [Serializable]
    public class PlayerInventorySlot : ILuaCallCSharp
    {
        public string BlockName;
        public int Count;

        public bool IsEmpty => string.IsNullOrEmpty(BlockName) || Count <= 0;

        public void Clear()
        {
            BlockName = string.Empty;
            Count = 0;
        }
    }

    [DisallowMultipleComponent]
    public class PlayerInventory : MonoBehaviour, ILuaCallCSharp
    {
        public const int HotbarSize = 9;

        [SerializeField] [Min(1)] private int m_MaxStackCount = 64;
        [SerializeField] [Min(1)] private int m_InitialStackCount = 64;
        [SerializeField] private string[] m_InitialBlocks =
        {
            "dirt",
            "stone",
            "planks_birch",
            "glass_block",
            "torch"
        };

        [SerializeField] private PlayerInventorySlot[] m_Hotbar = new PlayerInventorySlot[HotbarSize];

        [NonSerialized] private int m_SelectedIndex;

        public event Action<PlayerInventory> Changed;

        public int SelectedIndex => m_SelectedIndex;

        public int MaxStackCount => m_MaxStackCount;

        public int SlotCount => m_Hotbar.Length;

        private void Awake()
        {
            EnsureHotbar();
            FillInitialHotbar();
        }

        private void Start()
        {
            NotifyChanged();
        }

        public PlayerInventorySlot GetSlot(int index)
        {
            EnsureHotbar();
            return index >= 0 && index < m_Hotbar.Length ? m_Hotbar[index] : null;
        }

        public PlayerInventorySlot GetSelectedSlot()
        {
            return GetSlot(m_SelectedIndex);
        }

        public string GetSelectedBlockName()
        {
            PlayerInventorySlot slot = GetSelectedSlot();
            return slot == null || slot.IsEmpty ? string.Empty : slot.BlockName;
        }

        public void Select(int index)
        {
            EnsureHotbar();
            index = Mathf.Clamp(index, 0, m_Hotbar.Length - 1);

            if (m_SelectedIndex == index)
            {
                return;
            }

            m_SelectedIndex = index;
            NotifyChanged();
        }

        public void SelectDelta(int delta)
        {
            EnsureHotbar();

            if (m_Hotbar.Length == 0)
            {
                return;
            }

            int index = (m_SelectedIndex + delta) % m_Hotbar.Length;

            if (index < 0)
            {
                index += m_Hotbar.Length;
            }

            Select(index);
        }

        public int Add(string blockName, int count)
        {
            EnsureHotbar();

            if (string.IsNullOrEmpty(blockName) || count <= 0)
            {
                return 0;
            }

            int remaining = count;

            for (int i = 0; i < m_Hotbar.Length && remaining > 0; i++)
            {
                PlayerInventorySlot slot = m_Hotbar[i];

                if (slot.IsEmpty || slot.BlockName != blockName || slot.Count >= m_MaxStackCount)
                {
                    continue;
                }

                int amount = Mathf.Min(m_MaxStackCount - slot.Count, remaining);
                slot.Count += amount;
                remaining -= amount;
            }

            for (int i = 0; i < m_Hotbar.Length && remaining > 0; i++)
            {
                PlayerInventorySlot slot = m_Hotbar[i];

                if (!slot.IsEmpty)
                {
                    continue;
                }

                int amount = Mathf.Min(m_MaxStackCount, remaining);
                slot.BlockName = blockName;
                slot.Count = amount;
                remaining -= amount;
            }

            int added = count - remaining;

            if (added > 0)
            {
                NotifyChanged();
            }

            return added;
        }

        public bool TryConsumeSelected(int count)
        {
            EnsureHotbar();

            if (count <= 0)
            {
                return true;
            }

            PlayerInventorySlot slot = GetSelectedSlot();

            if (slot == null || slot.IsEmpty || slot.Count < count)
            {
                return false;
            }

            slot.Count -= count;

            if (slot.Count <= 0)
            {
                slot.Clear();
            }

            NotifyChanged();
            return true;
        }

        public void SetSelectedBlock(string blockName, int count)
        {
            EnsureHotbar();

            PlayerInventorySlot slot = GetSelectedSlot();

            if (slot == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(blockName) || count <= 0)
            {
                slot.Clear();
            }
            else
            {
                slot.BlockName = blockName;
                slot.Count = Mathf.Min(count, m_MaxStackCount);
            }

            NotifyChanged();
        }

        public void RemoveInvalidBlocks(Func<string, bool> isValidBlockName)
        {
            EnsureHotbar();

            if (isValidBlockName == null)
            {
                return;
            }

            bool changed = false;

            for (int i = 0; i < m_Hotbar.Length; i++)
            {
                PlayerInventorySlot slot = m_Hotbar[i];

                if (slot.IsEmpty || isValidBlockName(slot.BlockName))
                {
                    continue;
                }

                slot.Clear();
                changed = true;
            }

            if (changed)
            {
                NotifyChanged();
            }
        }

        private void EnsureHotbar()
        {
            if (m_Hotbar == null || m_Hotbar.Length != HotbarSize)
            {
                PlayerInventorySlot[] oldHotbar = m_Hotbar;
                m_Hotbar = new PlayerInventorySlot[HotbarSize];

                if (oldHotbar != null)
                {
                    Array.Copy(oldHotbar, m_Hotbar, Mathf.Min(oldHotbar.Length, m_Hotbar.Length));
                }
            }

            for (int i = 0; i < m_Hotbar.Length; i++)
            {
                if (m_Hotbar[i] == null)
                {
                    m_Hotbar[i] = new PlayerInventorySlot();
                }
            }

            m_SelectedIndex = Mathf.Clamp(m_SelectedIndex, 0, m_Hotbar.Length - 1);
        }

        private void FillInitialHotbar()
        {
            if (HasAnyItem())
            {
                return;
            }

            int count = Mathf.Clamp(m_InitialStackCount, 1, m_MaxStackCount);

            for (int i = 0; i < m_Hotbar.Length && i < m_InitialBlocks.Length; i++)
            {
                if (string.IsNullOrEmpty(m_InitialBlocks[i]))
                {
                    continue;
                }

                m_Hotbar[i].BlockName = m_InitialBlocks[i];
                m_Hotbar[i].Count = count;
            }
        }

        private bool HasAnyItem()
        {
            for (int i = 0; i < m_Hotbar.Length; i++)
            {
                if (!m_Hotbar[i].IsEmpty)
                {
                    return true;
                }
            }

            return false;
        }

        private void NotifyChanged()
        {
            Changed?.Invoke(this);
        }
    }
}
