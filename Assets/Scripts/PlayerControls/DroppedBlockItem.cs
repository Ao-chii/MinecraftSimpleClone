using Minecraft.PhysicSystem;
using UnityEngine;
using MinecraftPhysicMaterial = Minecraft.PhysicSystem.PhysicMaterial;
using Physics = Minecraft.PhysicSystem.Physics;

namespace Minecraft.PlayerControls
{
    [DisallowMultipleComponent]
    public class DroppedBlockItem : MonoBehaviour
    {
        [SerializeField] private string m_BlockName;
        [SerializeField] [Min(1)] private int m_Count = 1;
        [SerializeField] [Min(0.1f)] private float m_PickupRadius = 1.35f;
        [SerializeField] [Min(0)] private float m_PickupDelay = 0.45f;
        [SerializeField] [Min(1)] private float m_Lifetime = 300;
        [SerializeField] private float m_GravityMultiplier = 1;
        [SerializeField] private AABB m_BoundingBox = new AABB(new Vector3(-0.18f, -0.18f, -0.18f), new Vector3(0.18f, 0.18f, 0.18f));
        [SerializeField] private MinecraftPhysicMaterial m_PhysicMaterial = new MinecraftPhysicMaterial
        {
            CoefficientOfRestitution = 0.08f,
            CoefficientOfStaticFriction = 0.4f,
            CoefficientOfDynamicFriction = 0.4f
        };

        private IWorld m_World;
        private PlayerInventory m_PlayerInventory;
        private Transform m_Visual;
        private Vector3 m_Velocity;
        private float m_Age;
        private bool m_Initialized;

        public static DroppedBlockItem Spawn(IWorld world, string blockName, int count, Vector3 position, Vector3 initialVelocity)
        {
            if (world == null || string.IsNullOrEmpty(blockName) || count <= 0)
            {
                return null;
            }

            GameObject go = new GameObject("Dropped " + blockName);
            go.transform.position = position;

            DroppedBlockItem item = go.AddComponent<DroppedBlockItem>();
            item.Initialize(world, blockName, count, initialVelocity);
            return item;
        }

        public void Initialize(IWorld world, string blockName, int count, Vector3 initialVelocity)
        {
            m_World = world;
            m_BlockName = blockName;
            m_Count = Mathf.Max(1, count);
            m_Velocity = initialVelocity;
            m_Age = 0;
            m_Initialized = true;

            CreateVisual();
        }

        private void Start()
        {
            if (!m_Initialized)
            {
                if (World.Active == null || string.IsNullOrEmpty(m_BlockName))
                {
                    Destroy(gameObject);
                    return;
                }

                Initialize(World.Active, m_BlockName, m_Count, Vector3.zero);
            }
        }

        private void Update()
        {
            if (m_World == null)
            {
                m_World = World.Active;
            }

            if (m_World == null)
            {
                return;
            }

            m_Age += Time.deltaTime;

            if (m_Age >= m_Lifetime)
            {
                Destroy(gameObject);
                return;
            }

            AnimateVisual();

            if (m_Age >= m_PickupDelay)
            {
                TryPickup();
            }
        }

        private void FixedUpdate()
        {
            if (m_World == null)
            {
                return;
            }

            float time = Time.fixedDeltaTime;
            m_Velocity += Physics.Gravity * m_GravityMultiplier * time;

            CollisionFlags flags = Physics.CollideWithTerrainAABB(transform.position, m_BoundingBox, m_World, m_PhysicMaterial, time, ref m_Velocity, out Vector3 movement);
            transform.position += movement;

            if ((flags & CollisionFlags.Below) != 0)
            {
                m_Velocity.x *= 0.65f;
                m_Velocity.z *= 0.65f;
            }
        }

        private void LateUpdate()
        {
            if (m_Visual == null || m_World == null || m_World.MainCamera == null)
            {
                return;
            }

            Vector3 toCamera = m_World.MainCamera.transform.position - m_Visual.position;

            if (toCamera.sqrMagnitude > 0.0001f)
            {
                m_Visual.rotation = Quaternion.LookRotation(toCamera, Vector3.up);
            }
        }

        private void TryPickup()
        {
            PlayerInventory inventory = GetPlayerInventory();
            Transform player = m_World.PlayerTransform;

            if (inventory == null || player == null)
            {
                return;
            }

            float pickupRadiusSq = m_PickupRadius * m_PickupRadius;

            if ((player.position - transform.position).sqrMagnitude > pickupRadiusSq)
            {
                return;
            }

            int added = inventory.Add(m_BlockName, m_Count);

            if (added <= 0)
            {
                return;
            }

            m_Count -= added;

            if (m_Count <= 0)
            {
                Destroy(gameObject);
            }
        }

        private PlayerInventory GetPlayerInventory()
        {
            if (m_PlayerInventory != null)
            {
                return m_PlayerInventory;
            }

            if (m_World != null && m_World.PlayerTransform != null)
            {
                m_PlayerInventory = m_World.PlayerTransform.GetComponent<PlayerInventory>();
            }

            if (m_PlayerInventory == null)
            {
                m_PlayerInventory = FindObjectOfType<PlayerInventory>();
            }

            return m_PlayerInventory;
        }

        private void CreateVisual()
        {
            if (m_Visual != null)
            {
                Destroy(m_Visual.gameObject);
            }

            Sprite icon = BlockIconUtility.GetIcon(m_World, m_BlockName);

            if (icon != null)
            {
                GameObject go = new GameObject("Icon");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * 0.45f;

                SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = icon;
                renderer.sortingOrder = 1;
                m_Visual = go.transform;
                return;
            }

            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Fallback Cube";
            cube.transform.SetParent(transform, false);
            cube.transform.localScale = Vector3.one * 0.35f;

            Collider collider = cube.GetComponent<Collider>();

            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer cubeRenderer = cube.GetComponent<Renderer>();
            cubeRenderer.sharedMaterial = CreateFallbackMaterial();
            m_Visual = cube.transform;
        }

        private Material CreateFallbackMaterial()
        {
            Material material = new Material(GetFallbackShader())
            {
                name = m_BlockName + "_drop_material"
            };

            Color color = Color.HSVToRGB(Hash01(m_BlockName), 0.45f, 0.9f);

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            else if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            return material;
        }

        private Shader GetFallbackShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");

            if (shader != null)
            {
                return shader;
            }

            shader = Shader.Find("Standard");

            if (shader != null)
            {
                return shader;
            }

            shader = Shader.Find("Legacy Shaders/Diffuse");

            if (shader != null)
            {
                return shader;
            }

            return Shader.Find("Sprites/Default");
        }

        private float Hash01(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return 0;
            }

            int hash = 17;

            for (int i = 0; i < value.Length; i++)
            {
                hash = hash * 31 + value[i];
            }

            return (hash & 1023) / 1023f;
        }

        private void AnimateVisual()
        {
            if (m_Visual == null)
            {
                return;
            }

            float bob = Mathf.Sin(Time.time * 4f) * 0.05f;
            m_Visual.localPosition = new Vector3(0, bob, 0);
        }
    }
}
