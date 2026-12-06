using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Telegraphed pop-up iron floor spike trap for Gladiator Arena.
    /// Cycles cleanly through Idle -> Telegraph (pulsing crimson-gold rim + tremor) -> Active
    /// (fast upward spike snap dealing piercing damage, blood splatter & stagger to ANY gladiator
    /// standing on the plate — player OR rival!).
    /// </summary>
    public class ArenaSpikeTrap : MonoBehaviour
    {
        public static readonly List<ArenaSpikeTrap> ActiveTraps = new List<ArenaSpikeTrap>();

        public enum TrapPhase
        {
            Idle,
            Telegraph,
            Active
        }

        [Header("Cycle Timings")]
        [SerializeField] private float idleDuration = 5.4f;
        [SerializeField] private float telegraphDuration = 1.25f;
        [SerializeField] private float activeDuration = 1.65f;
        [SerializeField] private float phaseOffset;

        [Header("Combat Values")]
        [SerializeField] private float hitRadius = 1.48f;
        [SerializeField] private float spikeDamage = 20f;
        [SerializeField] private float recessedY = -1.18f;
        [SerializeField] private float extendedY = -0.02f;

        private static Material s_SharpSteelMat;
        private static Material s_CollarIronMat;
        private static Material s_BloodTipMat;
        private static Mesh s_CylinderMesh;

        [Header("Visual References")]
        [SerializeField] private Transform spikesRoot;
        [SerializeField] private Renderer warningRimRenderer;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _rimMpb;
        private readonly HashSet<GladiatorCombat> _hitThisCycle = new HashSet<GladiatorCombat>();
        private TrapPhase _phase = TrapPhase.Idle;
        private float _phaseTimer;
        private float _spikeHeight;
        private Vector3 _baseSpikesLocalPos;

        public TrapPhase CurrentPhase => _phase;
        public float HitRadius => hitRadius;

        public void Configure(Transform spikes, Renderer rimRenderer, float initialDelayOffset)
        {
            spikesRoot = spikes;
            warningRimRenderer = rimRenderer;
            phaseOffset = initialDelayOffset;
        }

        private void OnEnable()
        {
            if (!ActiveTraps.Contains(this))
                ActiveTraps.Add(this);
        }

        private void OnDisable()
        {
            ActiveTraps.Remove(this);
        }

        private void Start()
        {
            UpgradeSharpSpikeVisuals();
            _rimMpb = new MaterialPropertyBlock();
            if (spikesRoot != null)
            {
                _baseSpikesLocalPos = spikesRoot.localPosition;
                _spikeHeight = recessedY;
                spikesRoot.localPosition = new Vector3(_baseSpikesLocalPos.x, _spikeHeight, _baseSpikesLocalPos.z);
            }

            _phase = TrapPhase.Idle;
            _phaseTimer = Mathf.Max(0.8f, idleDuration - (phaseOffset % idleDuration));
            SetRimEmission(ArenaPalette.EmissionOff);
        }

        private void UpgradeSharpSpikeVisuals()
        {
            if (spikesRoot == null) return;

            for (int i = spikesRoot.childCount - 1; i >= 0; i--)
                Destroy(spikesRoot.GetChild(i).gameObject);

            if (s_SharpSteelMat == null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                s_SharpSteelMat = new Material(urpLit) { name = "SharpTrapSteelMat" };
                s_SharpSteelMat.color = ArenaPalette.SteelBlade;
                if (s_SharpSteelMat.HasProperty("_BaseColor")) s_SharpSteelMat.SetColor("_BaseColor", ArenaPalette.SteelBlade);
                if (s_SharpSteelMat.HasProperty("_Metallic")) s_SharpSteelMat.SetFloat("_Metallic", 0.86f);
                if (s_SharpSteelMat.HasProperty("_Smoothness")) s_SharpSteelMat.SetFloat("_Smoothness", 0.74f);

                s_CollarIronMat = new Material(urpLit) { name = "SharpTrapIronMat" };
                s_CollarIronMat.color = ArenaPalette.IronDark;
                if (s_CollarIronMat.HasProperty("_BaseColor")) s_CollarIronMat.SetColor("_BaseColor", ArenaPalette.IronDark);
                if (s_CollarIronMat.HasProperty("_Metallic")) s_CollarIronMat.SetFloat("_Metallic", 0.70f);
                if (s_CollarIronMat.HasProperty("_Smoothness")) s_CollarIronMat.SetFloat("_Smoothness", 0.45f);

                s_BloodTipMat = new Material(urpLit) { name = "SharpTrapBloodTipMat" };
                s_BloodTipMat.color = ArenaPalette.BloodDark;
                if (s_BloodTipMat.HasProperty("_BaseColor")) s_BloodTipMat.SetColor("_BaseColor", ArenaPalette.BloodDark);
                if (s_BloodTipMat.HasProperty("_Metallic")) s_BloodTipMat.SetFloat("_Metallic", 0.35f);
                if (s_BloodTipMat.HasProperty("_Smoothness")) s_BloodTipMat.SetFloat("_Smoothness", 0.60f);

                s_CylinderMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            }

            Mesh bladeMesh = LowPolyMeshLibrary.GetSharpFloorSpike();
            Mesh tipMesh = LowPolyMeshLibrary.GetSharpSpikeTip();

            // Center hero spear spike
            CreateSpearSpike("SharpSpike_Center", Vector3.zero, Quaternion.identity, new Vector3(1.18f, 1.24f, 1.18f), bladeMesh, tipMesh);

            // 6 inner-ring spikes angled slightly outward
            for (int i = 0; i < 6; i++)
            {
                float deg = i * 60f;
                float rad = deg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(rad) * 0.52f, 0f, Mathf.Cos(rad) * 0.52f);
                Quaternion rot = Quaternion.Euler(Mathf.Cos(rad) * 4f, deg, -Mathf.Sin(rad) * 4f);
                CreateSpearSpike($"SharpSpike_Inner_{i}", pos, rot, new Vector3(1.00f, 1.04f, 1.00f), bladeMesh, tipMesh);
            }

            // 6 outer-ring spikes alternating 30 deg
            for (int i = 0; i < 6; i++)
            {
                float deg = i * 60f + 30f;
                float rad = deg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(rad) * 1.04f, 0f, Mathf.Cos(rad) * 1.04f);
                Quaternion rot = Quaternion.Euler(Mathf.Cos(rad) * 6f, deg + 45f, -Mathf.Sin(rad) * 6f);
                CreateSpearSpike($"SharpSpike_Outer_{i}", pos, rot, new Vector3(0.92f, 0.88f, 0.92f), bladeMesh, tipMesh);
            }
        }

        private void CreateSpearSpike(string objName, Vector3 localPos, Quaternion localRot, Vector3 localScale, Mesh bladeMesh, Mesh tipMesh)
        {
            var root = new GameObject(objName);
            root.transform.SetParent(spikesRoot, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = localRot;
            root.transform.localScale = localScale;

            var bladeGo = new GameObject("Blade");
            bladeGo.transform.SetParent(root.transform, false);
            bladeGo.AddComponent<MeshFilter>().sharedMesh = bladeMesh;
            bladeGo.AddComponent<MeshRenderer>().sharedMaterial = s_SharpSteelMat;

            var tipGo = new GameObject("CrimsonTip");
            tipGo.transform.SetParent(root.transform, false);
            tipGo.AddComponent<MeshFilter>().sharedMesh = tipMesh;
            tipGo.AddComponent<MeshRenderer>().sharedMaterial = s_BloodTipMat;

            if (s_CylinderMesh != null)
            {
                var collarGo = new GameObject("ForgedCollar");
                collarGo.transform.SetParent(root.transform, false);
                collarGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                collarGo.transform.localScale = new Vector3(0.17f, 0.04f, 0.17f);
                collarGo.AddComponent<MeshFilter>().sharedMesh = s_CylinderMesh;
                collarGo.AddComponent<MeshRenderer>().sharedMaterial = s_CollarIronMat;
            }
        }

        /// <summary>
        /// Immediately snaps the trap into Active state (useful for deterministic testing or scripted triggers).
        /// </summary>
        public void ForceActivateNow()
        {
            EnterActive();
        }

        private void Update()
        {
            var loop = ArenaGameLoop.Instance;
            if (loop == null || loop.State != RunState.Playing)
            {
                if (_phase != TrapPhase.Idle && loop != null && loop.State == RunState.Title)
                {
                    _phase = TrapPhase.Idle;
                    _spikeHeight = recessedY;
                    ApplySpikeTransform(0f);
                    SetRimEmission(ArenaPalette.EmissionOff);
                }
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _phaseTimer -= dt;

            if (_phase == TrapPhase.Idle)
            {
                _spikeHeight = Mathf.MoveTowards(_spikeHeight, recessedY, dt * 6.5f);
                ApplySpikeTransform(0f);
                SetRimEmission(ArenaPalette.EmissionOff);

                if (_phaseTimer <= 0f)
                {
                    _phase = TrapPhase.Telegraph;
                    _phaseTimer = telegraphDuration;
                    ArenaVfx.Instance?.PlaySandPuff(transform.position + Vector3.up * 0.08f, 4);
                }
            }
            else if (_phase == TrapPhase.Telegraph)
            {
                float progress = 1f - Mathf.Clamp01(_phaseTimer / Mathf.Max(0.05f, telegraphDuration));
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(10f, 26f, progress));
                Color warnCol = Color.Lerp(ArenaPalette.GoldAccent, ArenaPalette.DangerBright, progress) * (0.9f + pulse * 1.4f);
                SetRimEmission(warnCol);

                // Peek tips slightly with menacing rattle right before springing!
                _spikeHeight = Mathf.Lerp(recessedY, recessedY + 0.16f, progress);
                float jitter = Mathf.Sin(Time.time * 48f) * 0.025f * progress;
                ApplySpikeTransform(jitter);

                if (_phaseTimer <= 0f)
                    EnterActive();
            }
            else if (_phase == TrapPhase.Active)
            {
                _spikeHeight = Mathf.MoveTowards(_spikeHeight, extendedY, dt * 15f);
                ApplySpikeTransform(0f);
                SetRimEmission(ArenaPalette.DangerBright * 1.35f);

                CheckSpikeHits();

                if (_phaseTimer <= 0f)
                {
                    _phase = TrapPhase.Idle;
                    _phaseTimer = idleDuration;
                    _hitThisCycle.Clear();
                }
            }
        }

        private void EnterActive()
        {
            _phase = TrapPhase.Active;
            _phaseTimer = activeDuration;
            _hitThisCycle.Clear();
            ArenaAudio.Instance?.PlaySpikeTrap(transform.position);
            ArenaVfx.Instance?.PlaySandPuff(transform.position + Vector3.up * 0.12f, 8);
        }

        private void CheckSpikeHits()
        {
            var all = GladiatorCombat.ActiveGladiators;
            for (int i = 0; i < all.Count; i++)
            {
                GladiatorCombat g = all[i];
                if (g == null || !g.IsAlive || _hitThisCycle.Contains(g))
                    continue;

                Vector3 diff = g.transform.position - transform.position;
                diff.y = 0f;
                if (diff.sqrMagnitude <= hitRadius * hitRadius)
                {
                    _hitThisCycle.Add(g);
                    Vector3 pushDir = diff.sqrMagnitude > 0.01f ? diff.normalized : g.transform.forward;
                    Vector3 hitPos = g.transform.position + Vector3.up * 0.75f;
                    g.ApplyEnvironmentDamage(spikeDamage, hitPos, pushDir * 6.8f, "DİKEN TUZAĞI!", ArenaPalette.DangerBright, applyBlood: true, staggerDuration: 0.48f);
                }
            }
        }

        private void ApplySpikeTransform(float jitterX)
        {
            if (spikesRoot == null) return;
            spikesRoot.localPosition = new Vector3(_baseSpikesLocalPos.x + jitterX, _spikeHeight, _baseSpikesLocalPos.z);
        }

        private void SetRimEmission(Color col)
        {
            if (warningRimRenderer == null || _rimMpb == null) return;
            warningRimRenderer.GetPropertyBlock(_rimMpb);
            _rimMpb.SetColor(EmissionColorId, col);
            warningRimRenderer.SetPropertyBlock(_rimMpb);
        }
    }
}
