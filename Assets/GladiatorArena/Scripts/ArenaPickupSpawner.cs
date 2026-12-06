using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Periodically spawns glowing Health and Rage arena supply pickups in open sand clearings
    /// during active combat (max 2 active at once) to reward arena movement and spatial control.
    /// </summary>
    public class ArenaPickupSpawner : MonoBehaviour
    {
        public static ArenaPickupSpawner Instance { get; private set; }

        [Header("Materials")]
        [SerializeField] private Material healMaterial;
        [SerializeField] private Material rageMaterial;
        [SerializeField] private Material goldMaterial;

        [Header("Spawn Tuning")]
        [SerializeField] private float firstSpawnDelay = 5.5f;
        [SerializeField] private float spawnInterval = 10.0f;
        [SerializeField] private int maxActivePickups = 3;

        private readonly List<ArenaPickup> _active = new List<ArenaPickup>();
        private float _spawnTimer;
        private int _spawnIndex;

        private static readonly Vector3[] NormalizedSpawnDirs =
        {
            Vector3.zero,
            new Vector3(-1f, 0f, 0f),
            new Vector3(1f, 0f, 0f),
            new Vector3(0f, 0f, 1f),
            new Vector3(0f, 0f, -1f)
        };

        public int ActiveCount => _active.Count;

        public void ConfigureMaterials(Material healMat, Material rageMat, Material goldMat)
        {
            healMaterial = healMat;
            rageMaterial = rageMat;
            goldMaterial = goldMat;
        }

        private void Awake()
        {
            Instance = this;
            _spawnTimer = firstSpawnDelay;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            var loop = ArenaGameLoop.Instance;
            if (loop == null || loop.State != RunState.Playing)
                return;

            _active.RemoveAll(p => p == null);

            if (_active.Count >= maxActivePickups)
                return;

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                ArenaPickupType type = (_spawnIndex % 2 == 0) ? ArenaPickupType.Health : ArenaPickupType.Rage;
                // Bias toward Health if player is below 60% HP
                if (loop.PlayerCombat != null && loop.PlayerCombat.HealthNormalized < 0.6f && !HasActiveType(ArenaPickupType.Health))
                    type = ArenaPickupType.Health;

                SpawnPickup(type);
                _spawnIndex++;
                _spawnTimer = spawnInterval;
            }
        }

        public ArenaPickup SpawnPickup(ArenaPickupType type, Vector3? forcedPosition = null)
        {
            EnsureFallbackMaterials();

            Vector3 pos = forcedPosition ?? PickOpenSpot();
            var root = new GameObject(type == ArenaPickupType.Health ? "Pickup_Health" : "Pickup_Rage");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;

            // Trigger collider + kinematic rigidbody for clean trigger reliability
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.05f;
            col.center = new Vector3(0f, 0.85f, 0f);

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            // Glowing ground pedestal ring
            CreatePart(PrimitiveType.Cylinder, "GroundRing", root.transform,
                new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(1.15f, 0.03f, 1.15f), goldMaterial);

            var spinRoot = new GameObject("SpinRoot").transform;
            spinRoot.SetParent(root.transform, false);
            spinRoot.localPosition = new Vector3(0f, 0.92f, 0f);

            Material mainMat = type == ArenaPickupType.Rage ? rageMaterial : healMaterial;
            if (type == ArenaPickupType.Health)
            {
                // Stylized Roman Healing Chalice / Cross Emblem
                CreatePart(PrimitiveType.Cube, "CrossV", spinRoot, Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.72f, 0.24f), mainMat);
                CreatePart(PrimitiveType.Cube, "CrossH", spinRoot, Vector3.zero, Vector3.zero, new Vector3(0.72f, 0.24f, 0.24f), mainMat);
                CreatePart(PrimitiveType.Cylinder, "RingBand", spinRoot, new Vector3(0f, -0.42f, 0f), Vector3.zero, new Vector3(0.46f, 0.08f, 0.46f), goldMaterial);
            }
            else
            {
                // Stylized Roman Rage Crystal / Flame Diamond
                CreatePart(PrimitiveType.Cube, "RageCore", spinRoot, Vector3.zero, new Vector3(45f, 45f, 45f), new Vector3(0.48f, 0.48f, 0.48f), mainMat);
                CreatePart(PrimitiveType.Cube, "RageHalo", spinRoot, Vector3.zero, new Vector3(0f, 45f, 0f), new Vector3(0.68f, 0.14f, 0.68f), goldMaterial);
            }

            var pickup = root.AddComponent<ArenaPickup>();
            pickup.Configure(type, spinRoot);
            pickup.Collected += OnPickupCollected;
            _active.Add(pickup);

            ArenaVfx.Instance?.PlaySandPuff(pos + Vector3.up * 0.1f, 5);
            return pickup;
        }

        private void OnPickupCollected(ArenaPickup p)
        {
            _active.Remove(p);
        }

        private bool HasActiveType(ArenaPickupType type)
        {
            for (int i = 0; i < _active.Count; i++)
                if (_active[i] != null && _active[i].PickupType == type)
                    return true;
            return false;
        }

        private Vector3 PickOpenSpot()
        {
            var loop = ArenaGameLoop.Instance;
            Vector3 playerPos = loop != null && loop.PlayerCombat != null
                ? loop.PlayerCombat.transform.position
                : Vector3.zero;

            float radius = loop != null ? loop.ArenaRadius * 0.62f : 12.8f;
            Vector3 best = Vector3.zero;
            float bestScore = -1f;

            for (int i = 0; i < NormalizedSpawnDirs.Length; i++)
            {
                Vector3 pt = NormalizedSpawnDirs[i] * radius;
                bool occupied = false;
                for (int j = 0; j < _active.Count; j++)
                {
                    if (_active[j] != null && Vector3.Distance(_active[j].transform.position, pt) < 3.0f)
                    {
                        occupied = true;
                        break;
                    }
                }
                if (occupied) continue;

                // Prefer spots at medium tactical distance (5-12m) from player
                float d = Vector3.Distance(pt, playerPos);
                float score = 12f - Mathf.Abs(d - 8.5f) + Random.Range(0f, 2.5f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = pt;
                }
            }
            return best;
        }

        private void EnsureFallbackMaterials()
        {
            Shader toonShader = Shader.Find("GladiatorArena/StylizedToon");
            if (toonShader == null) toonShader = Shader.Find("Universal Render Pipeline/Lit");
            if (healMaterial == null)
            {
                healMaterial = new Material(toonShader) { name = "Mat_PickupHealRuntime" };
                healMaterial.SetColor("_BaseColor", ArenaPalette.HealAccent);
                healMaterial.SetColor("_EmissionColor", ArenaPalette.HealAccent * 1.4f);
            }
            if (rageMaterial == null)
            {
                rageMaterial = new Material(toonShader) { name = "Mat_PickupRageRuntime" };
                rageMaterial.SetColor("_BaseColor", ArenaPalette.RageAccent);
                rageMaterial.SetColor("_EmissionColor", ArenaPalette.RageAccent * 1.6f);
            }
            if (goldMaterial == null)
            {
                goldMaterial = new Material(toonShader) { name = "Mat_PickupGoldRuntime" };
                goldMaterial.SetColor("_BaseColor", ArenaPalette.GoldAccent);
            }
        }

        private static void CreatePart(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;

            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);

            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }
    }
}
