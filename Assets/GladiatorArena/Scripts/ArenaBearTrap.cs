using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Deployable toothed iron bear trap spawned by Trapper Ronan's [R] DEMİR KAPAN ability.
    /// Lies open on the arena sand with a pulsing pressure plate, snaps violently shut when an
    /// opposing gladiator steps into range, deals bite + bleed damage, and immobilizes (roots)
    /// them in place for the trap's clamp duration.
    /// </summary>
    public class ArenaBearTrap : MonoBehaviour
    {
        public static readonly List<ArenaBearTrap> ActiveTraps = new List<ArenaBearTrap>();

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static Material s_IronMat;
        private static Material s_SteelTeethMat;
        private static Material s_PlateMat;
        private static Material s_GoldTrimMat;

        private GladiatorCombat _owner;
        private GladiatorTeam _ownerTeam;
        private Transform _jawRightPivot;
        private Transform _jawLeftPivot;
        private Transform _triggerPlate;
        private Renderer _plateRenderer;
        private MaterialPropertyBlock _plateMpb;

        private float _damage;
        private float _rootDuration;
        private float _bleedDps;
        private float _armTimer;
        private float _lifeTimer;
        private float _clampTimer;
        private float _jawAngle;
        private bool _snapped;
        private bool _releasing;
        private GladiatorCombat _clampedTarget;

        private const float TriggerRadius = 1.08f;
        private const float MaxTrapsPerOwner = 3;

        public bool IsArmed => !_snapped && _armTimer <= 0f;
        public bool IsSnapped => _snapped;
        public GladiatorCombat ClampedTarget => _clampedTarget;

        public static void ClearAllTraps()
        {
            for (int i = ActiveTraps.Count - 1; i >= 0; i--)
            {
                if (ActiveTraps[i] != null)
                    Destroy(ActiveTraps[i].gameObject);
            }
            ActiveTraps.Clear();
        }

        public static ArenaBearTrap SpawnTrap(
            GladiatorCombat owner,
            Vector3 worldPos,
            float damage,
            float rootDuration = 2.6f,
            float bleedDps = 4f)
        {
            EnforceOwnerCap(owner);

            float radiusLimit = ArenaGameLoop.Instance != null ? ArenaGameLoop.Instance.ArenaRadius - 1.25f : 19.5f;
            Vector2 xz = new Vector2(worldPos.x, worldPos.z);
            if (xz.magnitude > radiusLimit && xz.sqrMagnitude > 0.001f)
                xz = xz.normalized * radiusLimit;

            var go = new GameObject($"BearTrap_{(owner != null ? owner.DisplayName : "Arena")}");
            go.transform.position = new Vector3(xz.x, 0.02f, xz.y);
            go.transform.rotation = owner != null ? Quaternion.Euler(0f, owner.transform.eulerAngles.y, 0f) : Quaternion.identity;

            var trap = go.AddComponent<ArenaBearTrap>();
            trap.Initialize(owner, damage, rootDuration, bleedDps);
            return trap;
        }

        private static void EnforceOwnerCap(GladiatorCombat owner)
        {
            if (owner == null) return;
            int armedCount = 0;
            ArenaBearTrap oldestArmed = null;
            for (int i = 0; i < ActiveTraps.Count; i++)
            {
                var t = ActiveTraps[i];
                if (t == null || t._owner != owner || t._snapped) continue;
                armedCount++;
                if (oldestArmed == null) oldestArmed = t;
            }
            if (armedCount >= MaxTrapsPerOwner && oldestArmed != null)
                Destroy(oldestArmed.gameObject);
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

        private void Initialize(GladiatorCombat owner, float damage, float rootDuration, float bleedDps)
        {
            _owner = owner;
            _ownerTeam = owner != null ? owner.Team : GladiatorTeam.Player;
            _damage = Mathf.Max(1f, damage);
            _rootDuration = Mathf.Max(0.4f, rootDuration);
            _bleedDps = bleedDps;
            _armTimer = 0.22f;
            _lifeTimer = 24f;
            _jawAngle = 0f;
            _plateMpb = new MaterialPropertyBlock();

            BuildTrapVisuals();
        }

        private static void EnsureMaterials()
        {
            if (s_IronMat != null) return;
            Shader shader = Shader.Find("GladiatorArena/StylizedToon") ?? Shader.Find("Universal Render Pipeline/Lit");

            s_IronMat = CreateMat(shader, "BearTrapIronMat", ArenaPalette.IronDark, 0.35f);
            s_SteelTeethMat = CreateMat(shader, "BearTrapSteelMat", ArenaPalette.SteelBlade, 0.65f);
            s_PlateMat = CreateMat(shader, "BearTrapPlateMat", ArenaPalette.CharRonanBronze, 0.45f);
            s_GoldTrimMat = CreateMat(shader, "BearTrapGoldMat", ArenaPalette.GoldAccent, 0.55f);
        }

        private static Material CreateMat(Shader shader, string matName, Color col, float spec)
        {
            var m = new Material(shader) { name = matName };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", ArenaPalette.ToonShadowTint);
            if (m.HasProperty("_SpecStrength")) m.SetFloat("_SpecStrength", spec);
            if (m.HasProperty("_UseVertexColor")) m.SetFloat("_UseVertexColor", 1.0f);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", ArenaPalette.EmissionOff);
            if (m.HasProperty("_OutlineWidth")) m.SetFloat("_OutlineWidth", 0f);
            return m;
        }

        private void BuildTrapVisuals()
        {
            EnsureMaterials();

            // Base forged ring frame + cross spring bar
            AddPart(LowPolyMeshLibrary.GetBeltRing(), "TrapBaseRing", transform, new Vector3(0f, 0.015f, 0f), Vector3.zero, new Vector3(2.35f, 0.72f, 2.35f), s_IronMat);
            AddPart(LowPolyMeshLibrary.GetFacetedShaft(6), "CrossBar", transform, new Vector3(0f, 0.025f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.08f, 0.92f, 0.04f), s_IronMat);
            AddPart(LowPolyMeshLibrary.GetFacetedOrb(), "HingeFront", transform, new Vector3(0f, 0.04f, 0.40f), Vector3.zero, new Vector3(0.11f, 0.09f, 0.11f), s_GoldTrimMat);
            AddPart(LowPolyMeshLibrary.GetFacetedOrb(), "HingeBack", transform, new Vector3(0f, 0.04f, -0.40f), Vector3.zero, new Vector3(0.11f, 0.09f, 0.11f), s_GoldTrimMat);

            // Central pressure trigger plate
            var plateGo = AddPart(LowPolyMeshLibrary.GetKatanaTsuba(), "TriggerPan", transform, new Vector3(0f, 0.042f, 0f), Vector3.zero, new Vector3(1.95f, 1.4f, 1.95f), s_PlateMat);
            _triggerPlate = plateGo.transform;
            _plateRenderer = plateGo.GetComponent<Renderer>();

            // Hinged toothed jaws
            Mesh jawMesh = LowPolyMeshLibrary.GetBearTrapJaw();

            var rightPivotGo = new GameObject("JawRightPivot");
            rightPivotGo.transform.SetParent(transform, false);
            _jawRightPivot = rightPivotGo.transform;
            AddPart(jawMesh, "JawRightMesh", _jawRightPivot, Vector3.zero, Vector3.zero, Vector3.one, s_SteelTeethMat);

            var leftPivotGo = new GameObject("JawLeftPivot");
            leftPivotGo.transform.SetParent(transform, false);
            _jawLeftPivot = leftPivotGo.transform;
            AddPart(jawMesh, "JawLeftMesh", _jawLeftPivot, Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one, s_SteelTeethMat);

            ApplyJawAngles();
        }

        private static GameObject AddPart(Mesh mesh, string objName, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private void ApplyJawAngles()
        {
            if (_jawRightPivot != null)
                _jawRightPivot.localRotation = Quaternion.Euler(0f, 0f, _jawAngle);
            if (_jawLeftPivot != null)
                _jawLeftPivot.localRotation = Quaternion.Euler(0f, 0f, -_jawAngle);
        }

        private void SetPlateEmission(Color col)
        {
            if (_plateRenderer == null || _plateMpb == null) return;
            _plateRenderer.GetPropertyBlock(_plateMpb);
            _plateMpb.SetColor(EmissionColorId, col);
            _plateRenderer.SetPropertyBlock(_plateMpb);
        }

        private void Update()
        {
            var loop = ArenaGameLoop.Instance;
            if (loop == null || loop.State != RunState.Playing)
            {
                if (loop != null && loop.State == RunState.Title)
                    Destroy(gameObject);
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_releasing)
            {
                transform.position += Vector3.down * (dt * 0.9f);
                _clampTimer -= dt;
                if (_clampTimer <= 0f)
                    Destroy(gameObject);
                return;
            }

            if (_snapped)
            {
                _jawAngle = Mathf.MoveTowards(_jawAngle, 74f, dt * 1100f);
                ApplyJawAngles();
                SetPlateEmission(ArenaPalette.DangerBright * 1.4f);

                if (_clampedTarget != null && _clampedTarget.IsAlive)
                {
                    Vector3 tp = _clampedTarget.transform.position;
                    transform.position = new Vector3(tp.x, 0.02f, tp.z);
                }

                _clampTimer -= dt;
                if (_clampTimer <= 0f || _clampedTarget == null || !_clampedTarget.IsAlive)
                {
                    _releasing = true;
                    _clampTimer = 0.35f;
                }
                return;
            }

            if (_armTimer > 0f)
            {
                _armTimer = Mathf.Max(0f, _armTimer - dt);
                float bounce = Mathf.Sin((1f - _armTimer / 0.22f) * Mathf.PI) * 0.14f;
                transform.position = new Vector3(transform.position.x, 0.02f + bounce, transform.position.z);
                return;
            }

            transform.position = new Vector3(transform.position.x, 0.02f, transform.position.z);

            float pulse = 0.45f + 0.55f * Mathf.Sin(Time.time * 5.2f);
            Color armedGlow = (_ownerTeam == GladiatorTeam.Player ? ArenaPalette.GoldAccent : ArenaPalette.DangerBright) * (0.45f + pulse * 0.85f);
            SetPlateEmission(armedGlow);

            _lifeTimer -= dt;
            if (_lifeTimer <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            CheckTrapTrigger();
        }

        private void CheckTrapTrigger()
        {
            Vector3 trapPos = transform.position;
            GladiatorCombat caught = null;
            float bestDistSq = TriggerRadius * TriggerRadius;

            var all = GladiatorCombat.ActiveGladiators;
            for (int i = 0; i < all.Count; i++)
            {
                GladiatorCombat candidate = all[i];
                if (candidate == null || candidate == _owner || !candidate.IsAlive)
                    continue;
                if (_ownerTeam == GladiatorTeam.Player && candidate.Team == GladiatorTeam.Player)
                    continue;

                Vector3 diff = candidate.transform.position - trapPos;
                diff.y = 0f;
                float dSq = diff.sqrMagnitude;
                if (dSq <= bestDistSq)
                {
                    bestDistSq = dSq;
                    caught = candidate;
                }
            }

            if (caught != null)
                SnapOnVictim(caught);
        }

        private void SnapOnVictim(GladiatorCombat victim)
        {
            _snapped = true;
            _clampedTarget = victim;
            _clampTimer = _rootDuration;

            Vector3 snapPos = new Vector3(victim.transform.position.x, 0.02f, victim.transform.position.z);
            transform.position = snapPos;

            Vector3 hitPoint = snapPos + Vector3.up * 0.35f;
            ArenaAudio.Instance?.PlayGearClank(hitPoint, 1.0f);
            ArenaAudio.Instance?.PlayGuardBreak(hitPoint);
            ArenaVfx.Instance?.PlayBlockSparks(hitPoint, 18);
            ArenaVfx.Instance?.PlaySandPuff(snapPos + Vector3.up * 0.1f, 8);

            victim.ApplyEnvironmentDamage(
                _damage,
                hitPoint,
                Vector3.zero,
                $"KAPANA KISILDI! -{Mathf.RoundToInt(_damage)}",
                ArenaPalette.DangerBright,
                applyBlood: true,
                staggerDuration: 0.35f);

            if (victim.IsAlive)
            {
                victim.ApplyRoot(_rootDuration);
                victim.ApplyBleed(3.0f, _bleedDps);
                DamagePopupManager.Instance?.SpawnPopup(
                    victim.transform.position + Vector3.up * 2.1f,
                    "SABİTLENDİ!",
                    ArenaPalette.GoldAccent,
                    1.15f,
                    0.90f);
            }
        }
    }
}
