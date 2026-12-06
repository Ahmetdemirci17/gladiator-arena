using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Holds visual rig transforms and 4 weapon-class kits (SwordShield, TridentSpear, DualBlades, GreatAxe)
    /// for a Gladiator, drives MaterialPropertyBlock hit/block/windup/rage glows, and manages crisp
    /// primary + offhand sword/weapon slash TrailRenderers.
    /// </summary>
    public class GladiatorVisuals : MonoBehaviour
    {
        [Header("Rig Parts")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Transform plume;
        [SerializeField] private Transform leftArmPivot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private Transform leftLegPivot;
        [SerializeField] private Transform rightLegPivot;
        [SerializeField] private Transform swordPivot;
        [SerializeField] private Transform shieldPivot;
        [SerializeField] private Renderer bladeRenderer;

        [Header("Articulated Joints & Secondary Parts")]
        [SerializeField] private Transform leftKneePivot;
        [SerializeField] private Transform rightKneePivot;
        [SerializeField] private Transform leftElbowPivot;
        [SerializeField] private Transform rightElbowPivot;
        [SerializeField] private Transform capePivot;
        [SerializeField] private Transform loinClothPivot;
        [SerializeField] private Transform scarfPivot;
        [SerializeField] private Transform beardPivot;
        [SerializeField] private Transform twinTailLeft;
        [SerializeField] private Transform twinTailRight;
        [SerializeField] private Transform chestTransform;
        [SerializeField] private Transform eyeLeft;
        [SerializeField] private Transform eyeRight;
        [SerializeField] private Transform browLeft;
        [SerializeField] private Transform browRight;

        [Header("Optional Multi-Class Weapon Kits")]
        [SerializeField] private GameObject kitSwordShieldRight;
        [SerializeField] private GameObject kitSwordShieldLeft;
        [SerializeField] private GameObject kitTridentRight;
        [SerializeField] private GameObject kitTridentLeft;
        [SerializeField] private GameObject kitDualRight;
        [SerializeField] private GameObject kitDualLeft;
        [SerializeField] private GameObject kitAxeRight;
        [SerializeField] private GameObject kitAxeLeft;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private MaterialPropertyBlock _bladeMpb;
        private TrailRenderer _slashTrail;
        private TrailRenderer _offhandTrail;
        private Material _trailMaterial;
        private Coroutine _flashRoutine;
        private Color _currentFlashEmission;
        private float _windupIntensity;
        private bool _rageActive;
        private bool _isPlayer;
        private GladiatorWeaponType _activeWeapon = GladiatorWeaponType.SwordShield;

        // Detachable gear state (Feature 1: Flying Helmets & Pauldrons)
        private readonly List<Transform> _helmetParts = new List<Transform>();
        private readonly List<Transform> _pauldronParts = new List<Transform>();
        private GameObject _hiddenFaceDetails;
        private bool _helmetHasPlume;
        private bool _helmetIsMetal = true;
        private string _helmetPopLabel = "MİĞFER UÇTU!";
        private string _pauldronPopLabel = "OMUZLUK KOPTU!";
        private bool _helmetPopped;
        private bool _pauldronPopped;

        public Transform VisualRoot => visualRoot;
        public Transform Torso => torso;
        public Transform Head => head;
        public Transform Plume => plume;
        public Transform LeftArmPivot => leftArmPivot;
        public Transform RightArmPivot => rightArmPivot;
        public Transform LeftLegPivot => leftLegPivot;
        public Transform RightLegPivot => rightLegPivot;
        public Transform SwordPivot => swordPivot;
        public Transform ShieldPivot => shieldPivot;
        public Transform LeftKneePivot => leftKneePivot;
        public Transform RightKneePivot => rightKneePivot;
        public Transform LeftElbowPivot => leftElbowPivot;
        public Transform RightElbowPivot => rightElbowPivot;
        public Transform CapePivot => capePivot;
        public Transform LoinClothPivot => loinClothPivot;
        public Transform ScarfPivot => scarfPivot;
        public Transform BeardPivot => beardPivot;
        public Transform TwinTailLeft => twinTailLeft;
        public Transform TwinTailRight => twinTailRight;
        public Transform ChestTransform => chestTransform;
        public Transform EyeLeft => eyeLeft;
        public Transform EyeRight => eyeRight;
        public Transform BrowLeft => browLeft;
        public Transform BrowRight => browRight;
        public TrailRenderer SlashTrail => _slashTrail;
        public bool HasHelmetAttached => !_helmetPopped && _helmetParts.Count > 0;
        public bool HasPauldronAttached => !_pauldronPopped && _pauldronParts.Count > 0;
        public bool IsPlumeAttached => !_helmetPopped || !_helmetHasPlume;
        public float CurrentFlashIntensity => Mathf.Max(_currentFlashEmission.r, Mathf.Max(_currentFlashEmission.g, _currentFlashEmission.b));

        public void AssignRig(
            Transform root,
            Transform torsoT,
            Transform headT,
            Transform plumeT,
            Transform leftArm,
            Transform rightArm,
            Transform leftLeg,
            Transform rightLeg,
            Transform sword,
            Transform shield,
            Renderer blade)
        {
            visualRoot = root;
            torso = torsoT;
            head = headT;
            plume = plumeT;
            leftArmPivot = leftArm;
            rightArmPivot = rightArm;
            leftLegPivot = leftLeg;
            rightLegPivot = rightLeg;
            swordPivot = sword;
            shieldPivot = shield;
            bladeRenderer = blade;
        }

        public void AssignWeaponKits(
            GameObject swordR, GameObject shieldL,
            GameObject tridentR, GameObject bucklerL,
            GameObject dualR, GameObject dualL,
            GameObject axeR, GameObject axeL)
        {
            kitSwordShieldRight = swordR;
            kitSwordShieldLeft = shieldL;
            kitTridentRight = tridentR;
            kitTridentLeft = bucklerL;
            kitDualRight = dualR;
            kitDualLeft = dualL;
            kitAxeRight = axeR;
            kitAxeLeft = axeL;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _bladeMpb = new MaterialPropertyBlock();
            RefreshRenderers();

            var combat = GetComponent<GladiatorCombat>();
            _isPlayer = combat != null && combat.Team == GladiatorTeam.Player;
            if (combat != null)
                _activeWeapon = combat.WeaponType;

            EnsureSlashTrails();
            ApplyWeaponKitVisibility(_activeWeapon);
            DiscoverArticulatedRig();
            DiscoverDetachableGear();
        }

        public void RefreshAfterRigRebuild(GladiatorWeaponType weapon)
        {
            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }
            _currentFlashEmission = ArenaPalette.EmissionOff;
            _windupIntensity = 0f;
            _helmetPopped = false;
            _pauldronPopped = false;

            var combat = GetComponent<GladiatorCombat>();
            _isPlayer = combat != null && combat.Team == GladiatorTeam.Player;
            _activeWeapon = weapon;

            RefreshRenderers();
            EnsureSlashTrails();
            DiscoverArticulatedRig();
            DiscoverDetachableGear();
            ApplyEmission();
        }

        public void DiscoverArticulatedRig()
        {
            leftKneePivot = leftLegPivot != null ? leftLegPivot.Find("LeftKneePivot") : null;
            rightKneePivot = rightLegPivot != null ? rightLegPivot.Find("RightKneePivot") : null;
            leftElbowPivot = leftArmPivot != null ? leftArmPivot.Find("LeftElbowPivot") : null;
            rightElbowPivot = rightArmPivot != null ? rightArmPivot.Find("RightElbowPivot") : null;

            capePivot = torso != null ? torso.Find("CapePivot") : null;
            loinClothPivot = torso != null ? torso.Find("LoinClothPivot") : null;
            scarfPivot = torso != null ? torso.Find("ScarfPivot") : null;
            chestTransform = torso != null ? torso.Find("BareChest") : null;

            if (head != null)
            {
                eyeLeft = head.Find("EyeL") ?? head.Find("HiddenFaceDetails/EyeL");
                eyeRight = head.Find("EyeR") ?? head.Find("HiddenFaceDetails/EyeR");
                browLeft = head.Find("BrowL") ?? head.Find("HiddenFaceDetails/BrowL");
                browRight = head.Find("BrowR") ?? head.Find("HiddenFaceDetails/BrowR");
                beardPivot = head.Find("BeardPivot");
                twinTailLeft = head.Find("TwinTailL");
                twinTailRight = head.Find("TwinTailR");
            }
            else
            {
                eyeLeft = eyeRight = browLeft = browRight = beardPivot = twinTailLeft = twinTailRight = null;
            }
        }

        private void OnDestroy()
        {
            if (_trailMaterial != null)
                Destroy(_trailMaterial);
        }

        private void RefreshRenderers()
        {
            _renderers = visualRoot != null
                ? visualRoot.GetComponentsInChildren<Renderer>(true)
                : GetComponentsInChildren<Renderer>(true);
        }

        private float GetWeaponTipY(GladiatorWeaponType type)
        {
            return type switch
            {
                GladiatorWeaponType.WarClub => 1.34f,
                GladiatorWeaponType.BattleStaff => 1.44f,
                GladiatorWeaponType.GreatAxe => 1.32f,
                GladiatorWeaponType.WarHammer => 1.28f,
                GladiatorWeaponType.Katana => 1.32f,
                GladiatorWeaponType.HookSickle => 0.96f,
                GladiatorWeaponType.CurvedSabre => 1.05f,
                GladiatorWeaponType.SpikedMace => 0.96f,
                GladiatorWeaponType.DualBlades => 0.64f,
                GladiatorWeaponType.SwordShield => 0.83f,
                _ => 0.88f
            };
        }

        public void SetWeaponVisual(GladiatorWeaponType type)
        {
            _activeWeapon = type;
            ApplyWeaponKitVisibility(type);

            if (_slashTrail != null)
                _slashTrail.transform.localPosition = new Vector3(0f, GetWeaponTipY(type), 0f);
        }

        private void ApplyWeaponKitVisibility(GladiatorWeaponType type)
        {
            bool hasKits = kitSwordShieldRight != null || kitTridentRight != null || kitDualRight != null || kitAxeRight != null;
            if (!hasKits) return;

            SetKit(kitSwordShieldRight, type == GladiatorWeaponType.SwordShield);
            SetKit(kitSwordShieldLeft, type == GladiatorWeaponType.SwordShield);
            SetKit(kitTridentRight, type == GladiatorWeaponType.WarClub);
            SetKit(kitTridentLeft, type == GladiatorWeaponType.WarClub);
            SetKit(kitDualRight, type == GladiatorWeaponType.DualBlades);
            SetKit(kitDualLeft, type == GladiatorWeaponType.DualBlades);
            SetKit(kitAxeRight, type == GladiatorWeaponType.GreatAxe);
            SetKit(kitAxeLeft, type == GladiatorWeaponType.GreatAxe);
        }

        private static void SetKit(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }

        private void EnsureSlashTrails()
        {
            if (_trailMaterial == null)
            {
                Shader trailShader = Shader.Find("Sprites/Default");
                if (trailShader == null) trailShader = Shader.Find("Universal Render Pipeline/Unlit");
                _trailMaterial = new Material(trailShader) { name = "ArenaSwordTrailMat" };
            }

            if (swordPivot != null)
                _slashTrail = CreateTrailChild(swordPivot, "SwordSlashTrail", new Vector3(0f, GetWeaponTipY(_activeWeapon), 0f));

            if (_activeWeapon == GladiatorWeaponType.BattleStaff && swordPivot != null)
                _offhandTrail = CreateTrailChild(swordPivot, "OffhandSlashTrail", new Vector3(0f, -1.08f, 0f));
            else if (shieldPivot != null)
                _offhandTrail = CreateTrailChild(shieldPivot, "OffhandSlashTrail", new Vector3(0f, _activeWeapon == GladiatorWeaponType.DualBlades ? 0.64f : 0.72f, 0f));

            ApplyTrailColors(isHeavyOrCombo: false);
        }

        private TrailRenderer CreateTrailChild(Transform parent, string trailName, Vector3 localPos)
        {
            Transform existing = parent.Find(trailName);
            GameObject trailGo = existing != null ? existing.gameObject : new GameObject(trailName);
            trailGo.transform.SetParent(parent, false);
            trailGo.transform.localPosition = localPos;

            var tr = trailGo.GetComponent<TrailRenderer>();
            if (tr == null) tr = trailGo.AddComponent<TrailRenderer>();

            tr.sharedMaterial = _trailMaterial;
            tr.time = _isPlayer ? 0.17f : 0.13f;
            tr.minVertexDistance = 0.04f;
            tr.numCornerVertices = 3;
            tr.numCapVertices = 2;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.widthCurve = new AnimationCurve(
                new Keyframe(0f, _isPlayer ? 0.32f : 0.22f),
                new Keyframe(0.55f, _isPlayer ? 0.17f : 0.11f),
                new Keyframe(1f, 0.0f));
            tr.emitting = false;
            return tr;
        }

        private void ApplyTrailColors(bool isHeavyOrCombo, bool isSpecial = false)
        {
            Color startCol = isSpecial
                ? ArenaPalette.GoldAccent * 2.2f
                : (_rageActive
                    ? ArenaPalette.RageAccent * 1.9f
                    : (_isPlayer
                        ? (isHeavyOrCombo ? ArenaPalette.GoldAccent * 1.75f : ArenaPalette.TextLight * 1.35f)
                        : (isHeavyOrCombo ? ArenaPalette.RageAccent * 1.5f : ArenaPalette.DangerBright * 1.35f)));
            Color midCol = isSpecial
                ? ArenaPalette.RageAccent * 1.45f
                : (_rageActive ? ArenaPalette.DangerBright : (_isPlayer ? ArenaPalette.GoldAccent : ArenaPalette.SteelBlade));

            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(startCol, 0f),
                    new GradientColorKey(midCol, 0.55f),
                    new GradientColorKey(midCol, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.94f, 0f),
                    new GradientAlphaKey(0.58f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                });

            if (_slashTrail != null) _slashTrail.colorGradient = grad;
            if (_offhandTrail != null) _offhandTrail.colorGradient = grad;
        }

        public void SetSlashTrailActive(bool active, bool isHeavyOrCombo = false, bool isSpecial = false)
        {
            if (_slashTrail != null)
            {
                if (active)
                {
                    ApplyTrailColors(isHeavyOrCombo, isSpecial);
                    _slashTrail.widthMultiplier = isSpecial ? 1.55f : 1.0f;
                    _slashTrail.Clear();
                    _slashTrail.emitting = true;
                }
                else
                {
                    _slashTrail.emitting = false;
                }
            }

            if (_offhandTrail != null)
            {
                bool useOffhand = active && (_activeWeapon == GladiatorWeaponType.DualBlades
                    || _activeWeapon == GladiatorWeaponType.BattleStaff
                    || (isSpecial && _activeWeapon == GladiatorWeaponType.SwordShield));
                if (useOffhand)
                {
                    _offhandTrail.widthMultiplier = isSpecial ? 1.45f : 1.0f;
                    _offhandTrail.Clear();
                    _offhandTrail.emitting = true;
                }
                else
                {
                    _offhandTrail.emitting = false;
                }
            }
        }

        private void DiscoverDetachableGear()
        {
            _helmetParts.Clear();
            _pauldronParts.Clear();
            _helmetHasPlume = false;
            _helmetIsMetal = true;
            _helmetPopLabel = "MİĞFER UÇTU!";
            _pauldronPopLabel = "OMUZLUK KOPTU!";

            if (head != null)
            {
                for (int i = 0; i < head.childCount; i++)
                {
                    Transform child = head.GetChild(i);
                    string n = child.name;
                    if (n == "HiddenFaceDetails")
                    {
                        _hiddenFaceDetails = child.gameObject;
                        _hiddenFaceDetails.SetActive(false);
                        continue;
                    }

                    if (n == "HelmDome" || n == "OpenHelmCap" || n == "HelmBrim" || n == "NeckFlap"
                        || n == "CheekGuardL" || n == "CheekGuardR" || n == "CuteHornL" || n == "CuteHornR"
                        || n == "HelmBand" || n == "SecutorDome" || n == "VisorSlit" || n == "VisorRidge"
                        || n == "KabutoDome" || n == "KabutoCrest" || n == "KabutoCord")
                    {
                        _helmetParts.Add(child);
                        _helmetIsMetal = true;
                        _helmetPopLabel = "MİĞFER UÇTU!";
                    }
                    else if (n == "HunterHoodCap" || n == "HunterBrowBand" || n == "HunterFangL" || n == "HunterFangR")
                    {
                        _helmetParts.Add(child);
                        _helmetIsMetal = false;
                        _helmetPopLabel = "BAŞLIK UÇTU!";
                    }
                    else if (n == "GoldCirclet")
                    {
                        _helmetParts.Add(child);
                        _helmetIsMetal = true;
                        _helmetPopLabel = "TAÇ UÇTU!";
                    }
                    else if (n == "TurbanWrap" || n == "TurbanBand" || n == "RubyGem")
                    {
                        _helmetParts.Add(child);
                        _helmetIsMetal = false;
                        _helmetPopLabel = "SARIK UÇTU!";
                    }
                    else if (n == "Headband" || n == "BrowBand")
                    {
                        _helmetParts.Add(child);
                        _helmetIsMetal = false;
                        _helmetPopLabel = "BANT UÇTU!";
                    }
                }

                if (plume != null && plume.Find("Ponytail") == null && _helmetParts.Count > 0)
                {
                    _helmetParts.Add(plume);
                    _helmetHasPlume = true;
                }
            }

            if (torso != null)
            {
                for (int i = 0; i < torso.childCount; i++)
                {
                    Transform child = torso.GetChild(i);
                    string n = child.name;
                    if (n == "LeftPauldron" || n == "LeftShoulderGuard" || n == "GalerusFin" || n == "RightHeavyPauldron"
                        || n == "FurPauldronL" || n == "FurPauldronR")
                    {
                        _pauldronParts.Add(child);
                        _pauldronPopLabel = "OMUZLUK KOPTU!";
                    }
                    else if (n == "StrapClasp")
                    {
                        _pauldronParts.Add(child);
                        _pauldronPopLabel = "TOKA KOPTU!";
                    }
                }
            }
        }

        public bool TryPopPauldron(Vector3 hitDir, out string popLabel, out Vector3 popWorldPos)
        {
            popLabel = _pauldronPopLabel;
            popWorldPos = torso != null ? torso.position + Vector3.up * 0.25f : transform.position + Vector3.up * 1.3f;
            if (!HasPauldronAttached)
                return false;

            _pauldronPopped = true;
            popWorldPos = LaunchGearGroup(_pauldronParts, $"FlyingPauldron_{gameObject.name}", hitDir, upwardSpeed: 5.4f, pushSpeed: 4.8f, restHeight: 0.11f, isMetal: true);
            return true;
        }

        public bool TryPopHelmet(Vector3 hitDir, out string popLabel, out Vector3 popWorldPos)
        {
            popLabel = _helmetPopLabel;
            popWorldPos = head != null ? head.position : transform.position + Vector3.up * 1.65f;
            if (!HasHelmetAttached)
                return false;

            _helmetPopped = true;
            popWorldPos = LaunchGearGroup(_helmetParts, $"FlyingHelmet_{gameObject.name}", hitDir, upwardSpeed: 7.2f, pushSpeed: 4.4f, restHeight: 0.16f, isMetal: _helmetIsMetal);

            if (_hiddenFaceDetails != null)
                _hiddenFaceDetails.SetActive(true);

            return true;
        }

        private Vector3 LaunchGearGroup(List<Transform> parts, string holderName, Vector3 hitDir, float upwardSpeed, float pushSpeed, float restHeight, bool isMetal)
        {
            Vector3 centroid = Vector3.zero;
            int valid = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] == null) continue;
                centroid += parts[i].position;
                valid++;
            }
            if (valid > 0) centroid /= valid;
            else centroid = transform.position + Vector3.up * 1.5f;

            var holder = new GameObject(holderName);
            holder.transform.position = centroid;
            holder.transform.rotation = transform.rotation;

            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] == null) continue;
                parts[i].SetParent(holder.transform, true);

                // Clear hit-flash emission on detached gear so it settles with clean toon colors
                var pieceRenderers = parts[i].GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < pieceRenderers.Length; r++)
                {
                    if (pieceRenderers[r] == null || _mpb == null) continue;
                    pieceRenderers[r].GetPropertyBlock(_mpb);
                    _mpb.SetColor(EmissionColorId, ArenaPalette.EmissionOff);
                    pieceRenderers[r].SetPropertyBlock(_mpb);
                }
            }

            RefreshRenderers();

            Vector3 dir = hitDir;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;
            dir.Normalize();

            float sideSign = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            Vector3 side = Vector3.Cross(Vector3.up, dir) * (sideSign * UnityEngine.Random.Range(1.8f, 2.8f));
            Vector3 vel = dir * (pushSpeed + UnityEngine.Random.Range(0f, 1.4f)) + side + Vector3.up * (upwardSpeed + UnityEngine.Random.Range(0.2f, 1.1f));
            Vector3 angVel = new Vector3(
                UnityEngine.Random.Range(280f, 520f) * (UnityEngine.Random.value < 0.5f ? 1f : -1f),
                UnityEngine.Random.Range(180f, 380f) * (UnityEngine.Random.value < 0.5f ? 1f : -1f),
                UnityEngine.Random.Range(240f, 460f) * (UnityEngine.Random.value < 0.5f ? 1f : -1f));

            var piece = holder.AddComponent<FlyingGearPiece>();
            piece.Launch(vel, angVel, restHeight, isMetal);
            return centroid;
        }

        public void ClearSlashTrails()
        {
            if (_slashTrail != null)
            {
                _slashTrail.emitting = false;
                _slashTrail.Clear();
            }
            if (_offhandTrail != null)
            {
                _offhandTrail.emitting = false;
                _offhandTrail.Clear();
            }
        }

        public void SetRageVisual(bool active)
        {
            if (_rageActive == active) return;
            _rageActive = active;
            ApplyEmission();
        }

        public void TriggerHitFlash(bool heavy = false)
        {
            // Subtle warm crimson skin bruise/hurt tint — NEVER blinding solid gold statue emission!
            Color peak = heavy ? ArenaPalette.DangerBright * 0.68f : ArenaPalette.BloodBright * 0.50f;
            StartFlash(peak, heavy ? 0.12f : 0.085f);
        }

        public void TriggerBlockFlash(bool perfectParry = false)
        {
            Color peak = perfectParry ? ArenaPalette.GoldAccent * 1.15f : ArenaPalette.BlockTint * 0.85f;
            StartFlash(peak, perfectParry ? 0.16f : 0.11f);
        }

        public void SetWindupTelegraph(float normalizedIntensity)
        {
            _windupIntensity = Mathf.Clamp01(normalizedIntensity);
            ApplyEmission();
        }

        private void StartFlash(Color peakEmission, float duration)
        {
            if (_flashRoutine != null)
                StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashCoroutine(peakEmission, duration));
        }

        private IEnumerator FlashCoroutine(Color peakEmission, float duration)
        {
            Color zero = ArenaPalette.EmissionOff;
            yield return Ease.Tween(duration, t =>
            {
                _currentFlashEmission = Color.Lerp(peakEmission, zero, t);
                ApplyEmission();
            }, Ease.OutCubic, unscaled: false);

            _currentFlashEmission = zero;
            ApplyEmission();
            _flashRoutine = null;
        }

        private void ApplyEmission()
        {
            if (_renderers == null || _mpb == null) return;

            Color rageTint = _rageActive ? ArenaPalette.RageAccent * 0.42f : ArenaPalette.EmissionOff;
            Color bodyEmission = _currentFlashEmission + rageTint;

            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null || r is TrailRenderer) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, bodyEmission);
                r.SetPropertyBlock(_mpb);
            }

            if (bladeRenderer != null && (_windupIntensity > 0.01f || _rageActive))
            {
                Color windGlow = _windupIntensity > 0.01f
                    ? Color.Lerp(ArenaPalette.GoldAccent, ArenaPalette.DangerBright, _windupIntensity) * (1.8f * _windupIntensity)
                    : ArenaPalette.EmissionOff;
                Color rageBlade = _rageActive ? ArenaPalette.RageAccent * 1.25f : ArenaPalette.EmissionOff;
                bladeRenderer.GetPropertyBlock(_bladeMpb);
                _bladeMpb.SetColor(EmissionColorId, windGlow + rageBlade + _currentFlashEmission);
                bladeRenderer.SetPropertyBlock(_bladeMpb);
            }
        }
    }
}
