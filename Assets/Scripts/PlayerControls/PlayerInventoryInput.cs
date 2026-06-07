using Minecraft.Lua;
using UnityEngine;

namespace Minecraft.PlayerControls
{
    [DisallowMultipleComponent]
    public class PlayerInventoryInput : MonoBehaviour, ILuaCallCSharp
    {
        [SerializeField] private PlayerInventory m_Inventory;
        [SerializeField] private bool m_EnableNumberKeys = true;
        [SerializeField] private bool m_EnableMouseWheel = true;

        private void Awake()
        {
            if (m_Inventory == null)
            {
                m_Inventory = GetComponent<PlayerInventory>();
            }
        }

        public void Initialize(PlayerInventory inventory)
        {
            m_Inventory = inventory;
        }

        private void Update()
        {
            if (m_Inventory == null)
            {
                return;
            }

            SelectWithNumberKeys();
            SelectWithMouseWheel();
        }

        private void SelectWithNumberKeys()
        {
            if (!m_EnableNumberKeys)
            {
                return;
            }

            for (int i = 0; i < PlayerInventory.HotbarSize; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)) || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1 + i)))
                {
                    m_Inventory.Select(i);
                    return;
                }
            }
        }

        private void SelectWithMouseWheel()
        {
            if (!m_EnableMouseWheel)
            {
                return;
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");

            if (scroll > 0)
            {
                m_Inventory.SelectDelta(-1);
            }
            else if (scroll < 0)
            {
                m_Inventory.SelectDelta(1);
            }
        }
    }
}
