using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GladiatorArena
{
    /// <summary>
    /// Drives a hidden native Unity Humanoid shadow skeleton via the Playables API using
    /// curated Kevin Iglesias + Blink motion-capture clips, and retargets exact character-space
    /// joint rotations onto the gladiator's custom procedural heroic rig.
    /// </summary>
    public class GladiatorHumanoidDriver : MonoBehaviour
    {
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private readonly Dictionary<AnimationClip, int> _clipToPort = new Dictionary<AnimationClip, int>();
        private readonly List<AnimationClipPlayable> _clipPlayables = new List<AnimationClipPlayable>();
        private readonly List<float> _portWeights = new List<float>();

        private GameObject _puppetRoot;
        private Animator _puppetAnimator;
        private bool _isFemaleRig;
        private bool _initialized;

        // Shadow puppet Humanoid bones + bind pose rotations in puppet root space
        private Transform _pHips, _pSpine, _pChest, _pHead;
        private Transform _pLULeg, _pLLLeg, _pRULeg, _pRLLeg;
        private Transform _pLUArm, _pLLArm, _pRUArm, _pRLArm;

        private Quaternion _bHips, _bSpine, _bChest, _bHead;
        private Quaternion _bLULeg, _bLLLeg, _bRULeg, _bRLLeg;
        private Quaternion _bLUArm, _bLLArm, _bRUArm, _bRLArm;
        private float _bindHipsY;

        private AnimationClip _activeClip;
        private int _activePort = -1;
        private float _blendSpeed = 10f;
        private float _activeClipSpeed = 1f;
        private bool _lastWasAttacking;
        private int _lastComboStep = -1;
        private bool _lastWasDodging;
        private bool _lastWasStaggered;

        // Static T-pose alignment: our gladiator arms hang down (-Y) at identity,
        // whereas Humanoid T-pose arms point out (+X right, -X left).
        // Also GetForearmAndHand() is sculpted with a baked ~-52 deg forward crook around +X;
        // canceling it (+52 deg) prevents double-bent elbows on mocap-driven characters.
        private static readonly Quaternion RightArmTPose = Quaternion.Euler(0f, 0f, 90f);
        private static readonly Quaternion LeftArmTPose  = Quaternion.Euler(0f, 0f, -90f);
        private static readonly Quaternion ForearmBakedOffsetInv = Quaternion.Euler(52f, 0f, 0f);

        public bool IsReady => _initialized && _graph.IsValid() && _puppetAnimator != null;
        public string ActiveClipName => _activeClip != null ? _activeClip.name : "None";
        public int RegisteredClipCount => _clipToPort.Count;

        public void EnsureInitialized(GladiatorCharacterId charId)
        {
            bool wantFemale = GladiatorAnimationLibrary.IsFemaleCharacter(charId);
            if (_initialized && _isFemaleRig == wantFemale && _graph.IsValid() && _puppetRoot != null)
                return;

            Teardown();

            var lib = GladiatorAnimationLibrary.Load();
            if (lib == null) return;

            GameObject prefab = lib.GetRigPrefab(charId);
            if (prefab == null) return;

            _isFemaleRig = wantFemale;
            _puppetRoot = Instantiate(prefab, transform);
            _puppetRoot.name = "_HumanoidRetargetPuppet";
            _puppetRoot.transform.localPosition = Vector3.zero;
            _puppetRoot.transform.localRotation = Quaternion.identity;
            _puppetRoot.transform.localScale = Vector3.one;
            _puppetRoot.hideFlags = HideFlags.HideAndDontSave;

            // Disable all visual renderers & colliders on the shadow puppet — skeleton evaluation only!
            foreach (var r in _puppetRoot.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
            foreach (var c in _puppetRoot.GetComponentsInChildren<Collider>(true))
                c.enabled = false;

            _puppetAnimator = _puppetRoot.GetComponent<Animator>();
            if (_puppetAnimator == null || _puppetAnimator.avatar == null || !_puppetAnimator.avatar.isHuman)
            {
                Teardown();
                return;
            }

            _puppetAnimator.applyRootMotion = false;
            _puppetAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Cache Humanoid bone transforms & their bind-pose character-space rotations BEFORE playing any clip
            _pHips  = _puppetAnimator.GetBoneTransform(HumanBodyBones.Hips);
            _pSpine = _puppetAnimator.GetBoneTransform(HumanBodyBones.Spine);
            _pChest = _puppetAnimator.GetBoneTransform(HumanBodyBones.UpperChest)
                   ?? _puppetAnimator.GetBoneTransform(HumanBodyBones.Chest)
                   ?? _pSpine;
            _pHead  = _puppetAnimator.GetBoneTransform(HumanBodyBones.Head);
            _pLULeg = _puppetAnimator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            _pLLLeg = _puppetAnimator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            _pRULeg = _puppetAnimator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            _pRLLeg = _puppetAnimator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            _pLUArm = _puppetAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            _pLLArm = _puppetAnimator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            _pRUArm = _puppetAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _pRLArm = _puppetAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);

            if (_pHips == null || _pSpine == null || _pRUArm == null || _pLUArm == null)
            {
                Teardown();
                return;
            }

            Quaternion invRoot = Quaternion.Inverse(_puppetRoot.transform.rotation);
            _bHips  = invRoot * _pHips.rotation;
            _bSpine = invRoot * _pSpine.rotation;
            _bChest = invRoot * _pChest.rotation;
            _bHead  = _pHead  != null ? invRoot * _pHead.rotation  : Quaternion.identity;
            _bLULeg = _pLULeg != null ? invRoot * _pLULeg.rotation : Quaternion.identity;
            _bLLLeg = _pLLLeg != null ? invRoot * _pLLLeg.rotation : Quaternion.identity;
            _bRULeg = _pRULeg != null ? invRoot * _pRULeg.rotation : Quaternion.identity;
            _bRLLeg = _pRLLeg != null ? invRoot * _pRLLeg.rotation : Quaternion.identity;
            _bLUArm = invRoot * _pLUArm.rotation;
            _bLLArm = _pLLArm != null ? invRoot * _pLLArm.rotation : _bLUArm;
            _bRUArm = invRoot * _pRUArm.rotation;
            _bRLArm = _pRLArm != null ? invRoot * _pRLArm.rotation : _bRUArm;
            _bindHipsY = _puppetRoot.transform.InverseTransformPoint(_pHips.position).y;

            // Create Playables graph with dynamic mixer
            _graph = PlayableGraph.Create($"GladiatorHumanoid_{name}");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _mixer = AnimationMixerPlayable.Create(_graph, 0);
            var output = AnimationPlayableOutput.Create(_graph, "HumanoidOut", _puppetAnimator);
            output.SetSourcePlayable(_mixer);

            HumanoidClipSet set = lib.GetClipSet(charId);
            RegisterClipSet(set);

            if (_clipPlayables.Count == 0)
            {
                Teardown();
                return;
            }

            _graph.Play();
            _initialized = true;
        }

        private void RegisterClipSet(HumanoidClipSet s)
        {
            if (s == null) return;
            RegisterClip(s.idleRelaxed);
            RegisterClip(s.combatIdle1H);
            RegisterClip(s.combatIdle2H);
            RegisterClip(s.combatIdlePolearm);
            RegisterClip(s.runForward);
            RegisterClip(s.runBackward);
            RegisterClip(s.strafeLeft);
            RegisterClip(s.strafeRight);
            RegisterClip(s.attack1HRight);
            RegisterClip(s.attack1HLeft);
            RegisterClip(s.attack1HAlt);
            RegisterClip(s.attackShield);
            RegisterClip(s.attack2HPrimary);
            RegisterClip(s.attack2HAlt);
            RegisterClip(s.attackPolearm);
            RegisterClip(s.blockLoop);
            RegisterClip(s.rollForward);
            RegisterClip(s.rollBackward);
            RegisterClip(s.rollLeft);
            RegisterClip(s.rollRight);
            RegisterClip(s.getHit);
            RegisterClip(s.stunnedLoop);
            RegisterClip(s.specialBuff);
        }

        private void RegisterClip(AnimationClip clip)
        {
            if (clip == null || _clipToPort.ContainsKey(clip)) return;
            int port = _clipPlayables.Count;
            _mixer.SetInputCount(port + 1);
            var playable = AnimationClipPlayable.Create(_graph, clip);
            playable.SetApplyFootIK(false);
            playable.SetApplyPlayableIK(false);
            _graph.Connect(playable, 0, _mixer, port);
            _mixer.SetInputWeight(port, 0f);
            _clipToPort[clip] = port;
            _clipPlayables.Add(playable);
            _portWeights.Add(0f);
        }

        /// <summary>
        /// Selects the weapon-appropriate & state-appropriate imported Humanoid clip (idle, run,
        /// strafe, dodge roll, block, hit reaction), advances the Playables graph, and smoothly
        /// blends the retargeted joint rotations onto the gladiator rig by blendWeight (0..1).
        /// When preserveCustomArms is true (e.g., 2H heavy weapons), legs/torso/head use mocap
        /// while arms remain under custom diagonal 2H pose + Analytic 2-Bone IK control.
        /// </summary>
        public bool EvaluateAndApply(
            float dt,
            GladiatorCombat combat,
            GladiatorVisuals visuals,
            Vector3 localVelocity,
            bool isTitleShowcase,
            bool isDodging,
            float blendWeight,
            bool preserveCustomArms,
            Vector3 baseVisualLocalPos,
            Vector3 baseTorsoLocalPos,
            Vector3 baseVisualLocalScale)
        {
            if (combat == null || visuals == null || visuals.VisualRoot == null || visuals.Torso == null)
                return false;

            EnsureInitialized(combat.CharacterId);
            if (!IsReady) return false;

            var lib = GladiatorAnimationLibrary.Load();
            HumanoidClipSet set = lib.GetClipSet(combat.CharacterId);
            if (set == null) return false;

            // Choose the exact weapon-appropriate non-attack clip for current locomotion/stance state
            AnimationClip desired = SelectDesiredClip(combat, set, localVelocity, isTitleShowcase, isDodging,
                out float clipSpeed, out float fadeTime, out bool restartClip);

            if (desired != null && _clipToPort.TryGetValue(desired, out int port))
            {
                bool changed = port != _activePort || restartClip;
                _activeClip = desired;
                _activePort = port;
                _activeClipSpeed = clipSpeed;
                _blendSpeed = fadeTime > 0.005f ? (1f / fadeTime) : 40f;

                if (changed)
                {
                    var pl = _clipPlayables[port];
                    pl.SetTime(0.0);
                    pl.SetSpeed(clipSpeed);
                }
                else
                {
                    _clipPlayables[port].SetSpeed(clipSpeed);
                }
            }

            // Smoothly crossfade port weights
            float weightSum = 0f;
            for (int i = 0; i < _portWeights.Count; i++)
            {
                float target = (i == _activePort) ? 1f : 0f;
                float w = Mathf.MoveTowards(_portWeights[i], target, dt * _blendSpeed);
                _portWeights[i] = w;
                weightSum += w;
            }
            if (weightSum > 0.0001f)
            {
                for (int i = 0; i < _portWeights.Count; i++)
                    _mixer.SetInputWeight(i, _portWeights[i] / weightSum);
            }
            else if (_activePort >= 0)
            {
                _mixer.SetInputWeight(_activePort, 1f);
            }

            // Always advance PlayableGraph so return from attack is seamless
            _graph.Evaluate(Mathf.Max(0.0001f, dt));

            if (blendWeight <= 0.001f)
                return false;

            // Blend evaluated Humanoid bone orientations cleanly onto our gladiator rig!
            ApplyRetargetedPose(visuals, blendWeight, preserveCustomArms, baseVisualLocalPos, baseTorsoLocalPos, baseVisualLocalScale);
            return true;
        }

        private AnimationClip SelectDesiredClip(
            GladiatorCombat combat,
            HumanoidClipSet s,
            Vector3 localVel,
            bool isTitleShowcase,
            bool isDodging,
            out float speed,
            out float fadeTime,
            out bool restart)
        {
            speed = 1.0f;
            fadeTime = 0.14f;
            restart = false;

            GladiatorWeaponType weapon = combat.WeaponType;
            bool is2H = weapon == GladiatorWeaponType.GreatAxe || weapon == GladiatorWeaponType.WarHammer || weapon == GladiatorWeaponType.Katana || weapon == GladiatorWeaponType.WarClub;
            bool isPolearm = weapon == GladiatorWeaponType.BattleStaff;
            bool isDual = weapon == GladiatorWeaponType.DualBlades;
            bool hasShield = weapon == GladiatorWeaponType.SwordShield || weapon == GladiatorWeaponType.SpikedMace;

            if (isTitleShowcase)
            {
                _lastWasAttacking = false;
                _lastWasDodging = false;
                _lastWasStaggered = false;
                fadeTime = 0.20f;
                if (is2H && s.combatIdle2H != null) return s.combatIdle2H;
                if (isPolearm && s.combatIdlePolearm != null) return s.combatIdlePolearm;
                return s.combatIdle1H ?? s.idleRelaxed;
            }

            // 1. Dodge Roll
            bool dodging = isDodging;
            if (dodging)
            {
                restart = !_lastWasDodging;
                _lastWasDodging = true;
                _lastWasAttacking = false;
                speed = 1.45f;
                fadeTime = 0.07f;
                if (localVel.z < -0.5f && s.rollBackward != null) return s.rollBackward;
                if (localVel.x < -0.5f && s.rollLeft != null) return s.rollLeft;
                if (localVel.x > 0.5f && s.rollRight != null) return s.rollRight;
                return s.rollForward ?? s.runForward;
            }
            _lastWasDodging = false;

            // 2. Stagger / Hit Reaction
            bool staggered = combat.IsStaggered;
            if (staggered)
            {
                restart = !_lastWasStaggered;
                _lastWasStaggered = true;
                _lastWasAttacking = false;
                speed = 1.15f;
                fadeTime = 0.07f;
                return s.getHit ?? s.stunnedLoop ?? s.combatIdle1H;
            }
            _lastWasStaggered = false;

            // Attacks use our custom edge-aligned weapon-specific animation system in GladiatorMotion!
            // Keep shadow puppet poised in combat stance/locomotion so blending back after attacks is silky-smooth.
            _lastWasAttacking = false;
            _lastComboStep = -1;

            // 4. Blocking Loop (non-shield weapon parries use Blink BlockingLoop; shield bearers use custom raised-shield guard + marching legs!)
            bool hasActualShield = weapon == GladiatorWeaponType.SwordShield
                                || weapon == GladiatorWeaponType.SpikedMace;
            if (combat.IsBlocking && !hasActualShield)
            {
                fadeTime = 0.09f;
                return s.blockLoop ?? s.combatIdle1H;
            }

            // 5. Directional Locomotion (Deliberate Walk vs Shift Sprint)
            float planarSpeed = new Vector2(localVel.x, localVel.z).magnitude;
            if (planarSpeed > 0.35f)
            {
                speed = Mathf.Clamp(planarSpeed / 4.8f, 0.52f, 1.22f);
                fadeTime = 0.12f;
                if (Mathf.Abs(localVel.x) > Mathf.Abs(localVel.z) * 1.15f)
                    return localVel.x < 0f ? (s.strafeLeft ?? s.runForward) : (s.strafeRight ?? s.runForward);
                if (localVel.z < -0.5f && s.runBackward != null)
                    return s.runBackward;
                return s.runForward ?? s.combatIdle1H;
            }

            // 6. Weapon-Specific Combat Idle
            fadeTime = 0.16f;
            if (is2H && s.combatIdle2H != null) return s.combatIdle2H;
            if (isPolearm && s.combatIdlePolearm != null) return s.combatIdlePolearm;
            return s.combatIdle1H ?? s.idleRelaxed;
        }

        private void ApplyRetargetedPose(
            GladiatorVisuals visuals,
            float weight,
            bool preserveCustomArms,
            Vector3 baseVisualLocalPos,
            Vector3 baseTorsoLocalPos,
            Vector3 baseVisualLocalScale)
        {
            float w = Mathf.Clamp01(weight);
            Quaternion invRoot = Quaternion.Inverse(_puppetRoot.transform.rotation);

            // Subtle vertical hips bounce (clamped so sandals stay grounded on sand!)
            float curHipsY = _puppetRoot.transform.InverseTransformPoint(_pHips.position).y;
            float hipsDeltaY = Mathf.Clamp((curHipsY - _bindHipsY) * 0.55f, -0.22f, 0.14f);
            Vector3 mocapRootPos = baseVisualLocalPos + new Vector3(0f, hipsDeltaY, 0f);
            visuals.VisualRoot.localPosition = w >= 0.999f ? mocapRootPos : Vector3.Lerp(visuals.VisualRoot.localPosition, mocapRootPos, w);
            visuals.VisualRoot.localRotation = w >= 0.999f ? Quaternion.identity : Quaternion.Slerp(visuals.VisualRoot.localRotation, Quaternion.identity, w);
            visuals.VisualRoot.localScale = w >= 0.999f ? baseVisualLocalScale : Vector3.Lerp(visuals.VisualRoot.localScale, baseVisualLocalScale, w);

            // Torso orientation = Spine/Chest delta in character space
            Quaternion chestDelta = (invRoot * _pChest.rotation) * Quaternion.Inverse(_bChest);
            Quaternion hipsDelta  = (invRoot * _pHips.rotation)  * Quaternion.Inverse(_bHips);
            Quaternion torsoCharRot = Quaternion.Slerp(hipsDelta, chestDelta, 0.72f);

            visuals.Torso.localPosition = w >= 0.999f ? baseTorsoLocalPos : Vector3.Lerp(visuals.Torso.localPosition, baseTorsoLocalPos, w);
            visuals.Torso.localRotation = w >= 0.999f ? torsoCharRot : Quaternion.Slerp(visuals.Torso.localRotation, torsoCharRot, w);
            Quaternion invTorso = Quaternion.Inverse(torsoCharRot);

            // Head
            if (visuals.Head != null && _pHead != null)
            {
                Quaternion headCharRot = (invRoot * _pHead.rotation) * Quaternion.Inverse(_bHead);
                Quaternion headLoc = invTorso * headCharRot;
                visuals.Head.localRotation = w >= 0.999f ? headLoc : Quaternion.Slerp(visuals.Head.localRotation, headLoc, w);
            }

            // Left Leg & Knee
            if (visuals.LeftLegPivot != null && _pLULeg != null)
            {
                Quaternion luCharRot = (invRoot * _pLULeg.rotation) * Quaternion.Inverse(_bLULeg);
                visuals.LeftLegPivot.localRotation = w >= 0.999f ? luCharRot : Quaternion.Slerp(visuals.LeftLegPivot.localRotation, luCharRot, w);
                if (visuals.LeftKneePivot != null && _pLLLeg != null)
                {
                    Quaternion llCharRot = (invRoot * _pLLLeg.rotation) * Quaternion.Inverse(_bLLLeg);
                    Quaternion llLoc = Quaternion.Inverse(luCharRot) * llCharRot;
                    visuals.LeftKneePivot.localRotation = w >= 0.999f ? llLoc : Quaternion.Slerp(visuals.LeftKneePivot.localRotation, llLoc, w);
                }
            }

            // Right Leg & Knee
            if (visuals.RightLegPivot != null && _pRULeg != null)
            {
                Quaternion ruCharRot = (invRoot * _pRULeg.rotation) * Quaternion.Inverse(_bRULeg);
                visuals.RightLegPivot.localRotation = w >= 0.999f ? ruCharRot : Quaternion.Slerp(visuals.RightLegPivot.localRotation, ruCharRot, w);
                if (visuals.RightKneePivot != null && _pRLLeg != null)
                {
                    Quaternion rlCharRot = (invRoot * _pRLLeg.rotation) * Quaternion.Inverse(_bRLLeg);
                    Quaternion rlLoc = Quaternion.Inverse(ruCharRot) * rlCharRot;
                    visuals.RightKneePivot.localRotation = w >= 0.999f ? rlLoc : Quaternion.Slerp(visuals.RightKneePivot.localRotation, rlLoc, w);
                }
            }

            if (!preserveCustomArms)
            {
                // Right Arm & Elbow (with T-pose -> hanging arm alignment!)
                if (visuals.RightArmPivot != null && _pRUArm != null)
                {
                    Quaternion rArmDelta = (invRoot * _pRUArm.rotation) * Quaternion.Inverse(_bRUArm);
                    Quaternion rArmCharRot = rArmDelta * RightArmTPose;
                    Quaternion rArmLoc = invTorso * rArmCharRot;
                    visuals.RightArmPivot.localRotation = w >= 0.999f ? rArmLoc : Quaternion.Slerp(visuals.RightArmPivot.localRotation, rArmLoc, w);

                    if (visuals.RightElbowPivot != null && _pRLArm != null)
                    {
                        Quaternion rElbDelta = (invRoot * _pRLArm.rotation) * Quaternion.Inverse(_bRLArm);
                        Quaternion rElbCharRot = rElbDelta * RightArmTPose;
                        Quaternion rElbLoc = Quaternion.Inverse(rArmCharRot) * rElbCharRot * ForearmBakedOffsetInv;
                        visuals.RightElbowPivot.localRotation = w >= 0.999f ? rElbLoc : Quaternion.Slerp(visuals.RightElbowPivot.localRotation, rElbLoc, w);
                    }
                }

                // Left Arm & Elbow (with T-pose -> hanging arm alignment!)
                if (visuals.LeftArmPivot != null && _pLUArm != null)
                {
                    Quaternion lArmDelta = (invRoot * _pLUArm.rotation) * Quaternion.Inverse(_bLUArm);
                    Quaternion lArmCharRot = lArmDelta * LeftArmTPose;
                    Quaternion lArmLoc = invTorso * lArmCharRot;
                    visuals.LeftArmPivot.localRotation = w >= 0.999f ? lArmLoc : Quaternion.Slerp(visuals.LeftArmPivot.localRotation, lArmLoc, w);

                    if (visuals.LeftElbowPivot != null && _pLLArm != null)
                    {
                        Quaternion lElbDelta = (invRoot * _pLLArm.rotation) * Quaternion.Inverse(_bLLArm);
                        Quaternion lElbCharRot = lElbDelta * LeftArmTPose;
                        Quaternion lElbLoc = Quaternion.Inverse(lArmCharRot) * lElbCharRot * ForearmBakedOffsetInv;
                        visuals.LeftElbowPivot.localRotation = w >= 0.999f ? lElbLoc : Quaternion.Slerp(visuals.LeftElbowPivot.localRotation, lElbLoc, w);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            Teardown();
        }

        private void Teardown()
        {
            if (_graph.IsValid())
                _graph.Destroy();

            _clipToPort.Clear();
            _clipPlayables.Clear();
            _portWeights.Clear();
            _activeClip = null;
            _activePort = -1;

            if (_puppetRoot != null)
            {
                if (Application.isPlaying) Destroy(_puppetRoot);
                else DestroyImmediate(_puppetRoot);
                _puppetRoot = null;
            }
            _puppetAnimator = null;
            _initialized = false;
        }
    }
}
