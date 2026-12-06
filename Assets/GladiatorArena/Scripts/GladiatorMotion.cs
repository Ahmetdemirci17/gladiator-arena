using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// High-craft layered procedural animation system for articulated stylized gladiators:
    /// - Critically-smoothed zero-snap pose transitions across Idle, Sprint, Strafe, Dodge, Block,
    ///   Light/Combo/Heavy/4x Special Attacks, Stagger, Directional Death Collapse, and Victory Cheer.
    /// - True articulated Knees, Elbows, and Weapon Wrist Whip/Follow-Through.
    /// - Dynamic Head Look-At target tracking, natural eye blinking, and reactive battle/shock eyebrows.
    /// - Spring-lagged secondary motion for Capes, Loincloths, Plumes, and chest breathing.
    /// </summary>
    public class GladiatorMotion : MonoBehaviour
    {
        [Header("Locomotion Tunables")]
        [SerializeField] private float maxSpeed = 6.2f;
        [SerializeField] private float bobAmplitude = 0.072f;
        [SerializeField] private float stepFrequency = 2.55f;
        [SerializeField] private float limbSwingAngle = 40f;
        [SerializeField] private float leanPitchMax = 11f;
        [SerializeField] private float bankRollMax = 7.5f;
        [SerializeField] private float plumeLagRate = 9.5f;

        [Header("References")]
        [SerializeField] private GladiatorVisuals visuals;
        [SerializeField] private GladiatorCombat combat;

        private PlayerGladiatorController _playerController;
        private EnemyGladiatorAI _enemyAI;
        private GladiatorHumanoidDriver _humanoidDriver;

        [Header("Imported Humanoid Retargeting")]
        [SerializeField] private bool useImportedHumanoidClips = true;
        private float _mocapPoseWeight = 1f;

        public GladiatorHumanoidDriver HumanoidDriver => _humanoidDriver;
        public float MocapPoseWeight => _mocapPoseWeight;

        // Captured base transforms (never drifted)
        private Vector3 _baseVisualLocalPos;
        private Vector3 _baseVisualLocalScale;
        private Vector3 _baseTorsoLocalPos;
        private Vector3 _baseRightArmLocalPos;
        private Vector3 _baseLeftArmLocalPos;
        private Vector3 _baseChestLocalScale;
        private Quaternion _baseSwordLocalRot;
        private Quaternion _baseShieldLocalRot;
        private Quaternion _baseCapeLocalRot;
        private Quaternion _baseLoinClothLocalRot;
        private Vector3 _baseEyeLScale;
        private Vector3 _baseEyeRScale;
        private Vector3 _baseBrowLPos;
        private Vector3 _baseBrowRPos;
        private Vector3 _baseBrowLEuler;
        private Vector3 _baseBrowREuler;

        // Kinematics & gait state
        private Vector3 _prevWorldPos;
        private Vector3 _smoothedVelocity;
        private float _prevYaw;
        private float _gaitPhase;
        private float _gaitBlend;
        private float _blockBlend;
        private float _phaseSeed;
        private bool _initialized;

        // Torso envelope bounds cached per character build for runtime arm-torso clearance
        private float _torsoHalfW = 0.30f;
        private float _torsoHalfD = 0.20f;
        private float _torsoHeight = 1.00f;
        private float _limbThickness = 1.00f;

        // Smoothly damped 2nd-order spring pose state (eliminates robotic popping and adds weighty follow-through!)
        private struct SpringFloat
        {
            public float Value;
            public float Velocity;

            public float Step(float target, float stiffness, float damping, float dt)
            {
                float safeDt = Mathf.Clamp(dt, 0.0001f, 0.033f);
                float force = (target - Value) * stiffness - Velocity * damping;
                Velocity += force * safeDt;
                Value += Velocity * safeDt;
                return Value;
            }

            public void Reset(float v = 0f)
            {
                Value = v;
                Velocity = 0f;
            }
        }

        private struct SpringVec3
        {
            public Vector3 Value;
            public Vector3 Velocity;

            public Vector3 StepAngle(Vector3 target, float stiffness, float damping, float dt)
            {
                float safeDt = Mathf.Clamp(dt, 0.0001f, 0.033f);
                Vector3 err = new Vector3(
                    Mathf.DeltaAngle(Value.x, target.x),
                    Mathf.DeltaAngle(Value.y, target.y),
                    Mathf.DeltaAngle(Value.z, target.z));
                Vector3 force = err * stiffness - Velocity * damping;
                Velocity += force * safeDt;
                Value += Velocity * safeDt;
                return Value;
            }

            public void Reset(Vector3 v = default)
            {
                Value = v;
                Velocity = Vector3.zero;
            }
        }

        private struct AttackPoseTargets
        {
            public Vector3 Torso;
            public Vector3 RightArm;
            public Vector3 LeftArm;
            public float RightElbow;
            public float LeftElbow;
            public Vector3 SwordWrist;
            public Vector3 ShieldWrist;
            public float RightThrustZ;
            public float LeftThrustZ;
            public float LeftHipPitch;
            public float RightHipPitch;
            public float LeftKnee;
            public float RightKnee;
            public float HipYaw;
            public float CrouchDelta;
            public float RootPitch;
            public float RootRoll;
        }

        private SpringVec3 _springTorso;
        private SpringVec3 _springHead;
        private SpringVec3 _springRightArm;
        private SpringVec3 _springLeftArm;
        private SpringFloat _pelvisSwaySpring;
        private float _strideFreqMult = 1.0f;
        private float _bounceMult = 1.0f;
        private float _weightSwayMult = 1.0f;
        private float _pelvisSwayX;
        private float _leftHipRoll;
        private float _rightHipRoll;
        private float _leftHipYaw;
        private float _rightHipYaw;
        private float _curAttackRootPitch;
        private float _curAttackRootRoll;
        private AttackPoseTargets _lastFollowThroughPose;
        private bool _hasFollowThroughPose;
        private float _selectEmoteTimer;
        private float _stopSettleTimer;
        private float _prevSpeedN;
        private Quaternion _baseScarfLocalRot;
        private Quaternion _baseBeardLocalRot;
        private Quaternion _baseTwinTailLLocalRot;
        private Quaternion _baseTwinTailRLocalRot;
        private float _twoHandIkWeight;
        private float _scarfPitchOffset;
        private float _twinTailFlapOffset;
        private float _beardBounceOffset;
        private float _prevTorsoYaw;

        private Vector3 _curTorsoEuler;
        private Vector3 _curHeadEuler;
        private Vector3 _curRightArmEuler;
        private Vector3 _curLeftArmEuler;
        private float _curRightArmThrustZ;
        private float _curLeftArmThrustZ;
        private float _curRightElbowPitch;
        private float _curLeftElbowPitch;
        private Vector3 _curSwordWristOffset;
        private Vector3 _curShieldWristOffset;
        private float _curLeftHipPitch;
        private float _curRightHipPitch;
        private float _curLeftKneePitch;
        private float _curRightKneePitch;
        private float _curCrouchY;

        // Secondary lag springs (plume, cape, loincloth)
        private float _plumeYawOffset;
        private float _plumePitchOffset;
        private float _capePitchOffset;
        private float _capeRollOffset;
        private float _loinClothPitchOffset;

        // Reactive action & expression timers
        private float _dodgeAnimTimer;
        private float _dodgeAnimDuration = 0.28f;
        private Vector3 _dodgeLocalDir = Vector3.forward;
        private float _impactPunchTimer;
        private float _impactPunchDuration;
        private float _impactStrength;
        private int _impactSlashSide = 1;
        private bool _impactWasBlocked;
        private bool _impactWasHeavy;
        private float _impactShudderTimer;
        private float _impactShudderDuration;
        private Vector3 _impactLocalDir = Vector3.back;
        private float _shieldJoltTimer;
        private float _shockExprTimer;
        private float _winceExprTimer;
        private float _blinkCooldown;
        private float _blinkTimer;
        private float _landingSquashTimer;
        private bool _wasAirborneSpecial;

        // Directional death collapse & sand footstep cadence
        private float _deathProgress;
        private Vector3 _deathLocalDir = Vector3.back;
        private bool _deathLandingPuffFired;
        private float _prevGaitSin;
        private float _footstepCooldown;

        public float BobAmplitude { get => bobAmplitude; set => bobAmplitude = value; }
        public float StepFrequency { get => stepFrequency; set => stepFrequency = value; }
        public float CurrentSpeedNormalized { get; private set; }
        public float CurrentTurnRate { get; private set; }
        public float CurrentTorsoTwistVelocity { get; private set; }
        public bool IsDodging => _dodgeAnimTimer > 0f;
        public bool IsAttackingMotion => combat != null && combat.IsAttacking;
        public float CurrentLeftKneePitch => _curLeftKneePitch;
        public float CurrentRightKneePitch => _curRightKneePitch;
        public float CurrentRightElbowPitch => _curRightElbowPitch;
        public float CurrentCapePitch => _capePitchOffset;
        public float CurrentHeadYaw => _curHeadEuler.y;
        public float CurrentTorsoYaw => _curTorsoEuler.y;
        public float CurrentSwordWristPitch => _curSwordWristOffset.x;
        public float CurrentPelvisSwayX => _pelvisSwayX;
        public bool IsShuddering => _impactShudderTimer > 0f;
        public int BlinkCount { get; private set; }

        public void Configure(GladiatorVisuals vis, GladiatorCombat comb, float moveMaxSpeed)
        {
            visuals = vis;
            combat = comb;
            maxSpeed = Mathf.Max(1f, moveMaxSpeed);
        }

        private void Start()
        {
            if (visuals == null) visuals = GetComponent<GladiatorVisuals>();
            if (combat == null) combat = GetComponent<GladiatorCombat>();
            _playerController = GetComponent<PlayerGladiatorController>();
            _enemyAI = GetComponent<EnemyGladiatorAI>();

            _phaseSeed = (Mathf.Abs(GetHashCode()) % 97) * 0.13f;
            _blinkCooldown = 1.4f + (_phaseSeed % 2.4f);
            _prevWorldPos = transform.position;
            _prevYaw = transform.eulerAngles.y;

            CaptureBaseTransforms();
            _initialized = true;
        }

        public void RecaptureRig(GladiatorCharacterSpec spec)
        {
            if (visuals == null) visuals = GetComponent<GladiatorVisuals>();
            if (combat == null) combat = GetComponent<GladiatorCombat>();

            _strideFreqMult = Mathf.Max(0.55f, spec.StrideFreqMult);
            _bounceMult = Mathf.Max(0.55f, spec.BounceMult);
            _weightSwayMult = Mathf.Max(0.55f, spec.WeightSwayMult);

            TorsoBuildType build = spec.HasRoundBelly
                ? TorsoBuildType.StoutBelly
                : (spec.TorsoWidthScale >= 1.20f ? TorsoBuildType.HeroicBrute : (spec.TorsoWidthScale <= 0.86f ? TorsoBuildType.Slim : TorsoBuildType.Athletic));
            float baseW = build == TorsoBuildType.StoutBelly ? 0.358f : (build == TorsoBuildType.HeroicBrute ? 0.355f : (build == TorsoBuildType.Slim ? 0.238f : 0.298f));
            float baseD = build == TorsoBuildType.StoutBelly ? 0.246f : (build == TorsoBuildType.HeroicBrute ? 0.235f : (build == TorsoBuildType.Slim ? 0.165f : 0.200f));
            _torsoHalfW = baseW * Mathf.Max(0.7f, spec.TorsoWidthScale);
            _torsoHalfD = baseD * Mathf.Max(0.7f, spec.BellyDepthScale);
            _torsoHeight = Mathf.Max(0.7f, spec.HeightScale);
            _limbThickness = Mathf.Max(0.7f, spec.LimbThicknessScale);

            CaptureBaseTransforms();

            _springTorso.Reset();
            _springHead.Reset();
            _springRightArm.Reset(new Vector3(-18f, 10f, -8f));
            _springLeftArm.Reset(new Vector3(-18f, -10f, 8f));
            _pelvisSwaySpring.Reset();
            _curTorsoEuler = Vector3.zero;
            _curHeadEuler = Vector3.zero;
            _curRightArmEuler = new Vector3(-18f, 10f, -8f);
            _curLeftArmEuler = new Vector3(-18f, -10f, 8f);
            _curLeftHipPitch = _curRightHipPitch = 0f;
            _curLeftKneePitch = _curRightKneePitch = 14f;
            _curCrouchY = 0f;
            _pelvisSwayX = 0f;
            _leftHipYaw = _rightHipYaw = 0f;
            _curAttackRootPitch = _curAttackRootRoll = 0f;
            _hasFollowThroughPose = false;
            _impactPunchTimer = 0f;
            _impactShudderTimer = 0f;
            _dodgeAnimTimer = 0f;
            _prevWorldPos = transform.position;
            _prevYaw = transform.eulerAngles.y;
            _initialized = true;
        }

        private void CaptureBaseTransforms()
        {
            if (visuals == null) return;
            visuals.DiscoverArticulatedRig();

            if (visuals.VisualRoot != null)
            {
                _baseVisualLocalPos = visuals.VisualRoot.localPosition;
                _baseVisualLocalScale = visuals.VisualRoot.localScale;
            }
            if (visuals.Torso != null) _baseTorsoLocalPos = visuals.Torso.localPosition;
            if (visuals.RightArmPivot != null) _baseRightArmLocalPos = visuals.RightArmPivot.localPosition;
            if (visuals.LeftArmPivot != null) _baseLeftArmLocalPos = visuals.LeftArmPivot.localPosition;
            if (visuals.ChestTransform != null) _baseChestLocalScale = visuals.ChestTransform.localScale;
            if (visuals.SwordPivot != null) _baseSwordLocalRot = visuals.SwordPivot.localRotation;
            if (visuals.ShieldPivot != null) _baseShieldLocalRot = visuals.ShieldPivot.localRotation;
            if (visuals.CapePivot != null) _baseCapeLocalRot = visuals.CapePivot.localRotation;
            if (visuals.LoinClothPivot != null) _baseLoinClothLocalRot = visuals.LoinClothPivot.localRotation;
            if (visuals.ScarfPivot != null) _baseScarfLocalRot = visuals.ScarfPivot.localRotation;
            if (visuals.BeardPivot != null) _baseBeardLocalRot = visuals.BeardPivot.localRotation;
            if (visuals.TwinTailLeft != null) _baseTwinTailLLocalRot = visuals.TwinTailLeft.localRotation;
            if (visuals.TwinTailRight != null) _baseTwinTailRLocalRot = visuals.TwinTailRight.localRotation;
            if (visuals.EyeLeft != null) _baseEyeLScale = visuals.EyeLeft.localScale;
            if (visuals.EyeRight != null) _baseEyeRScale = visuals.EyeRight.localScale;
            if (visuals.BrowLeft != null)
            {
                _baseBrowLPos = visuals.BrowLeft.localPosition;
                _baseBrowLEuler = visuals.BrowLeft.localEulerAngles;
            }
            if (visuals.BrowRight != null)
            {
                _baseBrowRPos = visuals.BrowRight.localPosition;
                _baseBrowREuler = visuals.BrowRight.localEulerAngles;
            }
        }

        public void TriggerSelectEmote()
        {
            _selectEmoteTimer = 0.56f;
            _blinkTimer = 0.12f;
        }

        public void TriggerDodgeSquash()
        {
            TriggerDodge(transform.forward);
        }

        public void TriggerDodge(Vector3 worldDodgeDir)
        {
            Vector3 local = transform.InverseTransformDirection(worldDodgeDir);
            local.y = 0f;
            _dodgeLocalDir = local.sqrMagnitude > 0.01f ? local.normalized : Vector3.forward;
            _dodgeAnimDuration = 0.28f;
            _dodgeAnimTimer = _dodgeAnimDuration;
        }

        public void TriggerShockExpression(float duration = 0.65f)
        {
            _shockExprTimer = Mathf.Max(_shockExprTimer, duration);
        }

        public void TriggerDeathCollapse(Vector3 worldHitDir)
        {
            Vector3 local = transform.InverseTransformDirection(worldHitDir);
            local.y = 0f;
            _deathLocalDir = local.sqrMagnitude > 0.01f ? local.normalized : Vector3.back;
            _deathProgress = 0f;
            _deathLandingPuffFired = false;
            _shockExprTimer = 1.2f;
        }

        public void TriggerImpactPunch(Vector3 worldHitDir, bool wasBlocked, bool heavy, int slashSide = 1)
        {
            Vector3 localDir = transform.InverseTransformDirection(worldHitDir);
            localDir.y = 0f;
            if (localDir.sqrMagnitude < 0.001f) localDir = Vector3.back;
            _impactLocalDir = localDir.normalized;
            _impactSlashSide = slashSide >= 0 ? 1 : -1;
            _impactWasBlocked = wasBlocked;
            _impactWasHeavy = heavy;

            if (wasBlocked)
            {
                _shieldJoltTimer = 0.20f;
                _impactPunchDuration = 0.16f;
                _impactPunchTimer = _impactPunchDuration;
                _impactStrength = 0.55f;
                _impactShudderDuration = 0.05f;
                _impactShudderTimer = _impactShudderDuration;
            }
            else
            {
                // Multi-bone organic flesh recoil + hit-stop shudder + pain wince!
                _impactPunchDuration = heavy ? 0.36f : 0.26f;
                _impactPunchTimer = _impactPunchDuration;
                _impactStrength = heavy ? 1.48f : 1.08f;
                _impactShudderDuration = heavy ? 0.115f : 0.075f;
                _impactShudderTimer = _impactShudderDuration;
                _winceExprTimer = heavy ? 0.22f : 0.15f;
                _shockExprTimer = Mathf.Max(_shockExprTimer, heavy ? 0.65f : 0.38f);
            }
        }

        private void LateUpdate()
        {
            if (!_initialized || visuals == null || visuals.VisualRoot == null)
                return;

            // Unscaled impact shudder vibrates the struck fighter EVEN during hit-stop freeze frames!
            Vector3 shudderOffset = Vector3.zero;
            if (_impactShudderTimer > 0f)
            {
                _impactShudderTimer = Mathf.Max(0f, _impactShudderTimer - Time.unscaledDeltaTime);
                float shNorm = _impactShudderDuration > 0.001f ? _impactShudderTimer / _impactShudderDuration : 0f;
                float amp = (_impactWasBlocked ? 0.025f : (_impactWasHeavy ? 0.068f : 0.048f)) * shNorm;
                float osc = Mathf.Sin(Time.unscaledTime * 95f);
                shudderOffset = new Vector3(osc * amp * _impactSlashSide, Mathf.Abs(osc) * amp * 0.35f, -osc * amp * 0.45f);
            }

            float dt = Time.deltaTime;
            if (dt <= 0.00001f)
            {
                if (shudderOffset.sqrMagnitude > 0f)
                    visuals.VisualRoot.localPosition = _baseVisualLocalPos + new Vector3(shudderOffset.x, _curCrouchY + shudderOffset.y, shudderOffset.z);
                return;
            }

            // --- 1. DRAMATIC DIRECTIONAL 2-STAGE DEATH COLLAPSE ---
            if (combat != null && !combat.IsAlive)
            {
                UpdateDeathAnimation(dt);
                return;
            }

            // --- 2. KINEMATICS, GAIT & TURN VELOCITY ---
            Vector3 rawVel = (transform.position - _prevWorldPos) / dt;
            rawVel.y = 0f;
            _prevWorldPos = transform.position;

            Vector3 prevSmoothed = _smoothedVelocity;
            _smoothedVelocity = Vector3.Lerp(_smoothedVelocity, rawVel, 1f - Mathf.Exp(-13f * dt));
            Vector3 accel = (_smoothedVelocity - prevSmoothed) / dt;

            float speed = _smoothedVelocity.magnitude;
            float speedN = Mathf.Clamp01(speed / Mathf.Max(0.5f, maxSpeed));
            CurrentSpeedNormalized = speedN;

            Vector3 localAccel = transform.InverseTransformDirection(accel);
            Vector3 localVel = transform.InverseTransformDirection(_smoothedVelocity);

            // Detect crisp sprint-to-idle stop for athletic deceleration settle
            if (_prevSpeedN > 0.42f && speedN < 0.14f)
                _stopSettleTimer = 0.22f;
            _prevSpeedN = speedN;

            float settleLeanPitch = 0f;
            float settleCrouchY = 0f;
            if (_stopSettleTimer > 0f)
            {
                _stopSettleTimer = Mathf.Max(0f, _stopSettleTimer - dt);
                float sp = Mathf.Sin((_stopSettleTimer / 0.22f) * Mathf.PI);
                settleLeanPitch = sp * 7.5f;
                settleCrouchY = -sp * 0.045f;
            }

            float targetBlend = speedN > 0.05f ? speedN : 0f;
            _gaitBlend = Mathf.MoveTowards(_gaitBlend, targetBlend, dt * 4.8f);
            float moveDirSign = localVel.z < -0.55f ? -1f : 1f;
            if (_gaitBlend > 0.01f)
                _gaitPhase += dt * stepFrequency * _strideFreqMult * (0.72f + 0.50f * speedN) * Mathf.PI * 2f * moveDirSign;

            // Grounded sand footsteps + subtle sand puffs synced to stride zero-crossings
            if (_footstepCooldown > 0f)
                _footstepCooldown = Mathf.Max(0f, _footstepCooldown - dt);
            float curGaitSin = Mathf.Sin(_gaitPhase);
            if (speedN > 0.28f && _dodgeAnimTimer <= 0f && ArenaGameLoop.Instance != null && ArenaGameLoop.Instance.State == RunState.Playing)
            {
                bool zeroCrossed = (_prevGaitSin <= 0f && curGaitSin > 0f) || (_prevGaitSin >= 0f && curGaitSin < 0f);
                if (zeroCrossed && _footstepCooldown <= 0f)
                {
                    _footstepCooldown = 0.22f;
                    bool isPlayer = combat != null && combat.Team == GladiatorTeam.Player;
                    ArenaAudio.Instance?.PlaySandFootstep(transform.position, isPlayer: isPlayer, isHeavy: _weightSwayMult > 1.05f);
                    ArenaVfx.Instance?.PlaySandPuff(transform.position + Vector3.up * 0.06f, 2);
                }
            }
            _prevGaitSin = curGaitSin;

            float currentYaw = transform.eulerAngles.y;
            float deltaYaw = Mathf.DeltaAngle(_prevYaw, currentYaw);
            _prevYaw = currentYaw;
            CurrentTurnRate = Mathf.Lerp(CurrentTurnRate, deltaYaw / Mathf.Max(0.005f, dt), 1f - Mathf.Exp(-12f * dt));

            float idleTime = Time.time + _phaseSeed;
            float breathWave = Mathf.Sin(idleTime * 2.9f);
            float doubleGait = Mathf.Cos(_gaitPhase * 2f);
            float idleWeightSway = Mathf.Sin(idleTime * 1.15f) * 0.022f * (1f - _gaitBlend) * _weightSwayMult;
            float idleBob = breathWave * 0.026f * (1f - _gaitBlend * 0.65f);
            float gaitBob = (-doubleGait * 0.52f + (Mathf.Abs(Mathf.Sin(_gaitPhase)) - 0.32f) * 0.68f) * bobAmplitude * _bounceMult * _gaitBlend;
            float weightRoll = Mathf.Sin(_gaitPhase) * 5.2f * _weightSwayMult * _gaitBlend;
            float targetPelvisSway = Mathf.Sin(_gaitPhase) * 0.072f * _weightSwayMult * _gaitBlend + idleWeightSway;
            _pelvisSwayX = _pelvisSwaySpring.Step(targetPelvisSway, 150f, 16f, dt);

            float forwardPitch = Mathf.Clamp(localVel.z / maxSpeed * leanPitchMax + localAccel.z * 0.30f + settleLeanPitch, -leanPitchMax, leanPitchMax + 5f);
            float sideRoll = Mathf.Clamp(-localVel.x / maxSpeed * bankRollMax - deltaYaw * 0.38f, -bankRollMax * 1.45f, bankRollMax * 1.45f);

            // --- 3. ORGANIC MULTI-BONE IMPACT RECOIL, DODGE DIVE-LEAN & LANDING SQUASH ---
            float recoilPitch = 0f;
            float recoilRoll = 0f;
            float fleshHitPulse = 0f;
            float dodgePitch = 0f;
            float dodgeRoll = 0f;
            float dodgeCrouchY = 0f;
            float dodgeKneeAdd = 0f;
            Vector3 scaleMod = _baseVisualLocalScale;

            if (_impactPunchTimer > 0f)
            {
                _impactPunchTimer = Mathf.Max(0f, _impactPunchTimer - dt);
                float progress = 1f - (_impactPunchDuration > 0.001f ? _impactPunchTimer / _impactPunchDuration : 0f);
                // Instant snap on impact (peaks at ~20% elapsed right after hit-stop), then organic spring recovery!
                float punch = Mathf.Sin(Mathf.Pow(Mathf.Clamp01(progress), 0.45f) * Mathf.PI) * _impactStrength;

                if (_impactWasBlocked)
                {
                    recoilPitch = _impactLocalDir.z * 11f * punch;
                    recoilRoll = -_impactLocalDir.x * 10f * punch;
                }
                else
                {
                    // Soft organic body reaction: grounded root tilt while torso, head, knees & arms absorb the blow!
                    fleshHitPulse = punch;
                    recoilPitch = Mathf.Clamp(_impactLocalDir.z * 6.5f * punch, -8.5f, 8.5f);
                    recoilRoll = Mathf.Clamp(-_impactLocalDir.x * 7.5f * punch, -9f, 9f);

                    float sq = 0.13f * Mathf.Clamp01(punch);
                    scaleMod = new Vector3(
                        _baseVisualLocalScale.x * (1f + sq * 0.9f),
                        _baseVisualLocalScale.y * Mathf.Max(0.78f, 1f - sq * 0.85f),
                        _baseVisualLocalScale.z * (1f + sq * 0.9f));
                }
            }
            else if (_dodgeAnimTimer > 0f)
            {
                _dodgeAnimTimer = Mathf.Max(0f, _dodgeAnimTimer - dt);
                float progress = 1f - (_dodgeAnimTimer / Mathf.Max(0.01f, _dodgeAnimDuration));
                float arc = Mathf.Sin(progress * Mathf.PI);

                dodgePitch = _dodgeLocalDir.z * 32f * arc;
                dodgeRoll = -_dodgeLocalDir.x * 30f * arc;
                dodgeCrouchY = -0.15f * arc;
                dodgeKneeAdd = 48f * arc;

                // Subtle stretch mid-dash -> snappy landing settle!
                float stretch = Mathf.Sin(progress * Mathf.PI * 2f) * 0.09f;
                scaleMod = new Vector3(
                    _baseVisualLocalScale.x * (1f - stretch * 0.6f),
                    _baseVisualLocalScale.y * (1f + stretch),
                    _baseVisualLocalScale.z * (1f + stretch * 0.6f));

                if (_dodgeAnimTimer <= 0f)
                    _landingSquashTimer = 0.12f;
            }
            else if (_landingSquashTimer > 0f)
            {
                _landingSquashTimer = Mathf.Max(0f, _landingSquashTimer - dt);
                float sq = Mathf.Sin((_landingSquashTimer / 0.12f) * Mathf.PI) * 0.11f;
                scaleMod = new Vector3(
                    _baseVisualLocalScale.x * (1f + sq * 0.8f),
                    _baseVisualLocalScale.y * (1f - sq),
                    _baseVisualLocalScale.z * (1f + sq * 0.8f));
            }

            if (_shieldJoltTimer > 0f)
                _shieldJoltTimer = Mathf.Max(0f, _shieldJoltTimer - dt);

            float staggerPitch = 0f;
            float staggerRoll = 0f;
            if (combat != null && combat.IsStaggered)
            {
                float stSin = Mathf.Sin(combat.StaggerNormalized * Mathf.PI);
                // Suppress root stagger tilt while multi-bone fleshHitPulse drives the upper-body recoil so fighters stay grounded!
                float rootBlend = 1f - Mathf.Clamp01(fleshHitPulse * 0.85f);
                staggerPitch = -11f * stSin * rootBlend;
                staggerRoll = Mathf.Sin(Time.time * 16f) * 7f * stSin;
            }

            // --- 4. WEAPON SPECIAL ROOT MOTION (LEAP, SPIN, CHARGE) ---
            float specialJumpY = 0f;
            float specialSpinYaw = 0f;
            float specialTiltPitch = 0f;
            float specialKneeTuck = 0f;

            bool isGreatAxeLeap = false;
            if (combat != null && combat.IsSpecialAttack)
            {
                var sw = combat.WeaponType;
                float p = combat.AttackPhaseProgress;
                if (sw == GladiatorWeaponType.SwordShield)
                {
                    if (combat.IsWindingUp)
                    {
                        specialTiltPitch = -10f * p;
                        specialJumpY = -0.10f * p;
                        specialKneeTuck = 28f * p;
                    }
                    else if (combat.IsInActiveSwing)
                    {
                        specialTiltPitch = 20f * Mathf.Sin(p * Mathf.PI);
                        specialJumpY = -0.08f;
                        specialKneeTuck = 32f;
                    }
                }
                else if (sw == GladiatorWeaponType.DualBlades || sw == GladiatorWeaponType.BattleStaff)
                {
                    if (combat.IsInActiveSwing)
                    {
                        specialSpinYaw = p * 720f;
                        specialJumpY = Mathf.Sin(p * Mathf.PI) * (sw == GladiatorWeaponType.BattleStaff ? 0.28f : 0.22f);
                        specialKneeTuck = Mathf.Sin(p * Mathf.PI) * 34f;
                    }
                }
                else if (sw == GladiatorWeaponType.GreatAxe || sw == GladiatorWeaponType.WarHammer || sw == GladiatorWeaponType.WarClub)
                {
                    if (combat.IsWindingUp)
                    {
                        isGreatAxeLeap = true;
                        float hop = Mathf.Sin(p * Mathf.PI * 0.82f);
                        specialJumpY = hop * (sw == GladiatorWeaponType.WarHammer ? 1.32f : 1.25f);
                        specialTiltPitch = -16f * p;
                        specialKneeTuck = hop * 68f;
                        // Stretch upward on rise!
                        float riseStr = hop * 0.12f;
                        scaleMod = new Vector3(
                            _baseVisualLocalScale.x * (1f - riseStr * 0.45f),
                            _baseVisualLocalScale.y * (1f + riseStr),
                            _baseVisualLocalScale.z * (1f - riseStr * 0.45f));
                    }
                    else if (combat.IsInActiveSwing)
                    {
                        float e = Ease.OutCubic(p);
                        specialJumpY = Mathf.Lerp(0.45f, -0.10f, e);
                        specialTiltPitch = 22f * e;
                        specialKneeTuck = Mathf.Lerp(54f, 26f, e);
                        float slamSq = Mathf.Sin(p * Mathf.PI) * 0.22f;
                        scaleMod = new Vector3(
                            _baseVisualLocalScale.x * (1f + slamSq),
                            _baseVisualLocalScale.y * Mathf.Max(0.72f, 1f - slamSq),
                            _baseVisualLocalScale.z * (1f + slamSq));
                    }
                }
                else if (sw == GladiatorWeaponType.SpikedMace || sw == GladiatorWeaponType.CurvedSabre)
                {
                    if (combat.IsWindingUp)
                    {
                        specialJumpY = -0.14f * p;
                        specialTiltPitch = -10f * p;
                        specialKneeTuck = 32f * p;
                    }
                    else if (combat.IsInActiveSwing)
                    {
                        specialTiltPitch = (sw == GladiatorWeaponType.CurvedSabre ? 26f : 18f) * Mathf.Sin(p * Mathf.PI);
                        specialJumpY = -0.05f;
                        specialKneeTuck = 28f;
                    }
                }
            }

            if (_wasAirborneSpecial && !isGreatAxeLeap)
                _landingSquashTimer = 0.14f;
            _wasAirborneSpecial = isGreatAxeLeap;

            // --- 5. VICTORY CELEBRATION & SELECTION EMOTE ---
            bool isVictoryCheer = combat != null && combat.Team == GladiatorTeam.Player
                && ArenaGameLoop.Instance != null && ArenaGameLoop.Instance.State == RunState.Won;

            float victoryHopY = 0f;
            if (isVictoryCheer)
            {
                float hopSin = Mathf.Abs(Mathf.Sin(Time.time * 5.2f));
                victoryHopY = hopSin * 0.20f;
                float stretch = (hopSin - 0.4f) * 0.14f;
                scaleMod = new Vector3(
                    _baseVisualLocalScale.x * (1f - stretch * 0.45f),
                    _baseVisualLocalScale.y * (1f + stretch),
                    _baseVisualLocalScale.z * (1f - stretch * 0.45f));
            }
            else if (_selectEmoteTimer > 0f)
            {
                _selectEmoteTimer = Mathf.Max(0f, _selectEmoteTimer - dt);
                float ep = 1f - (_selectEmoteTimer / 0.56f);
                float arc = Mathf.Sin(ep * Mathf.PI);
                victoryHopY = arc * 0.34f;
                float stretch = Mathf.Sin(ep * Mathf.PI * 2f) * 0.11f;
                scaleMod = new Vector3(
                    _baseVisualLocalScale.x * (1f - stretch * 0.4f),
                    _baseVisualLocalScale.y * (1f + stretch),
                    _baseVisualLocalScale.z * (1f - stretch * 0.4f));
            }

            // --- 6. COMPUTE TARGET POSE FOR ALL ARTICULATED JOINTS ---
            GladiatorWeaponType wType = combat != null ? combat.WeaponType : GladiatorWeaponType.SwordShield;

            // Weapon-specific athletic base combat stance (NEVER rigid T-pose or identical idle!)
            float stanceKneeBase = 13f;
            float stanceCrouchY = -0.025f;
            Vector3 targetTorsoEuler = new Vector3(0f, 0f, 0f);
            Vector3 targetRightArmEuler = new Vector3(-16f, 10f, -8f);
            Vector3 targetLeftArmEuler = new Vector3(-18f, -12f, 10f);
            float targetRightElbow = -22f;
            float targetLeftElbow = -24f;
            Vector3 targetSwordWrist = Vector3.zero;
            Vector3 targetShieldWrist = Vector3.zero;
            float targetRightThrustZ = 0f;
            float targetLeftThrustZ = 0f;

            bool isTwoHandedGrip = wType == GladiatorWeaponType.GreatAxe
                || wType == GladiatorWeaponType.WarHammer
                || wType == GladiatorWeaponType.BattleStaff
                || wType == GladiatorWeaponType.Katana
                || wType == GladiatorWeaponType.WarClub;

            switch (wType)
            {
                case GladiatorWeaponType.SwordShield:
                    // Disciplined Roman centurion guard: scutum held poised left-side (face unobstructed!), gladius ready
                    stanceKneeBase = 14f;
                    stanceCrouchY = -0.006f;
                    targetTorsoEuler = new Vector3(3f, 12f + breathWave * 1.5f, 0f);
                    targetRightArmEuler = new Vector3(-22f + breathWave * 3.2f, 16f, -16f);
                    targetRightElbow = -32f - breathWave * 4f;
                    targetSwordWrist = new Vector3(8f, 0f, -6f);
                    targetLeftArmEuler = new Vector3(-16f - breathWave * 2.4f, 10f, 24f);
                    targetLeftElbow = -28f;
                    targetShieldWrist = new Vector3(4f, 18f, -10f);
                    break;

                case GladiatorWeaponType.WarClub:
                    // Brutal two-handed spiked war-club guard: diagonal mid-chest grip within comfortable left-arm reach!
                    stanceKneeBase = 16f;
                    stanceCrouchY = -0.010f;
                    targetTorsoEuler = new Vector3(4f, 14f + breathWave * 1.6f, 0f);
                    targetRightArmEuler = new Vector3(-40f + breathWave * 1.8f, -34f, 4f);
                    targetRightElbow = -24f - breathWave * 2.5f;
                    targetSwordWrist = new Vector3(-2f, 0f, 54f);
                    targetLeftArmEuler = new Vector3(-42f + breathWave * 2.0f, 24f, 8f);
                    targetLeftElbow = -24f - breathWave * 2.5f;
                    targetShieldWrist = new Vector3(12f, 0f, -16f);
                    break;

                case GladiatorWeaponType.DualBlades:
                    // Coiled low acrobat crouch: twin daggers poised forward & flanking with nimble weight shift (feet planted flush!)
                    stanceKneeBase = 20f;
                    stanceCrouchY = -0.012f;
                    targetTorsoEuler = new Vector3(7f, Mathf.Sin(idleTime * 2.2f) * 7f, 0f);
                    targetRightArmEuler = new Vector3(-30f + breathWave * 4f, 20f, -22f);
                    targetRightElbow = -48f - breathWave * 5f;
                    targetSwordWrist = new Vector3(-6f + Mathf.Sin(idleTime * 3.4f) * 6f, 0f, -10f);
                    targetLeftArmEuler = new Vector3(-30f - breathWave * 4f, -20f, 22f);
                    targetLeftElbow = -48f + breathWave * 5f;
                    targetShieldWrist = new Vector3(-6f - Mathf.Sin(idleTime * 3.4f) * 6f, 0f, 10f);
                    break;

                case GladiatorWeaponType.GreatAxe:
                    // Heroic two-handed battle-axe guard: diagonal mid-chest haft clearly in front of pecs & inside 2H reach!
                    stanceKneeBase = 14f;
                    stanceCrouchY = -0.006f;
                    targetTorsoEuler = new Vector3(3f, 12f + breathWave * 1.8f, 0f);
                    targetRightArmEuler = new Vector3(-40f + breathWave * 2.0f, -34f, 4f);
                    targetRightElbow = -24f - breathWave * 2.5f;
                    targetSwordWrist = new Vector3(-2f, 0f, 54f);
                    targetLeftArmEuler = new Vector3(-42f + breathWave * 2.2f, 24f, 8f);
                    targetLeftElbow = -24f - breathWave * 2.5f;
                    targetShieldWrist = new Vector3(12f, 0f, -16f);
                    break;

                case GladiatorWeaponType.WarHammer:
                    // Colossal two-handed berserker guard: forward-held diagonal haft clearing chest & within 2H reach!
                    stanceKneeBase = 15f;
                    stanceCrouchY = -0.008f;
                    targetTorsoEuler = new Vector3(4f, 12f + breathWave * 1.6f, 0f);
                    targetRightArmEuler = new Vector3(-42f + breathWave * 1.8f, -36f, 4f);
                    targetRightElbow = -24f - breathWave * 2.5f;
                    targetSwordWrist = new Vector3(-2f, 0f, 56f);
                    targetLeftArmEuler = new Vector3(-44f + breathWave * 2.0f, 24f, 8f);
                    targetLeftElbow = -24f - breathWave * 2.5f;
                    targetShieldWrist = new Vector3(14f, 0f, -18f);
                    break;

                case GladiatorWeaponType.BattleStaff:
                    // Martial two-handed lancer stance: long staff diagonally crossing cleanly in front of chest!
                    stanceKneeBase = 17f;
                    stanceCrouchY = -0.010f;
                    targetTorsoEuler = new Vector3(4f, 22f + Mathf.Sin(idleTime * 1.8f) * 5f, 0f);
                    targetRightArmEuler = new Vector3(-38f + breathWave * 2.5f, -14f, -4f);
                    targetRightElbow = -22f - breathWave * 3f;
                    targetSwordWrist = new Vector3(-2f, 0f, 38f);
                    targetLeftArmEuler = new Vector3(-44f - breathWave * 2.5f, 18f, 8f);
                    targetLeftElbow = -24f;
                    targetShieldWrist = new Vector3(8f, 0f, -12f);
                    break;

                case GladiatorWeaponType.SpikedMace:
                    // Fierce pit-fighter brawler stance: buckler angled left-low (face clear!), morningstar cocked right-high!
                    stanceKneeBase = 18f;
                    stanceCrouchY = -0.010f;
                    targetTorsoEuler = new Vector3(6f, 12f + breathWave * 2f, 0f);
                    targetRightArmEuler = new Vector3(-30f + breathWave * 3.5f, 18f, -18f);
                    targetRightElbow = -38f - breathWave * 4f;
                    targetSwordWrist = new Vector3(-8f, 0f, -6f);
                    targetLeftArmEuler = new Vector3(-16f, 8f, 24f);
                    targetLeftElbow = -26f;
                    targetShieldWrist = new Vector3(6f, 16f, -8f);
                    break;

                case GladiatorWeaponType.CurvedSabre:
                    // Sleek desert duelist profile: curved scimitar extended gracefully forward-diagonal, left arm counter-balanced!
                    stanceKneeBase = 16f;
                    stanceCrouchY = -0.008f;
                    targetTorsoEuler = new Vector3(5f, 28f + breathWave * 1.5f, 0f);
                    targetRightArmEuler = new Vector3(-26f + breathWave * 3f, 22f, -16f);
                    targetRightElbow = -32f - breathWave * 4f;
                    targetSwordWrist = new Vector3(14f, 0f, -10f);
                    targetLeftArmEuler = new Vector3(16f, -20f, 24f);
                    targetLeftElbow = -26f;
                    break;

                case GladiatorWeaponType.Katana:
                    // Disciplined Samurai Chudan-no-Kamae two-handed guard: katana centered in front of chest so both hands lock on tsuka!
                    stanceKneeBase = 17f;
                    stanceCrouchY = -0.012f;
                    targetTorsoEuler = new Vector3(6f, 24f + breathWave * 1.4f, 0f);
                    targetRightArmEuler = new Vector3(-38f + breathWave * 2.0f, -40f, 8f);
                    targetRightElbow = -30f - breathWave * 2.5f;
                    targetSwordWrist = new Vector3(14f, -12f, 20f);
                    targetLeftArmEuler = new Vector3(-42f + breathWave * 2.0f, 28f, -4f);
                    targetLeftElbow = -30f - breathWave * 2.5f;
                    targetShieldWrist = new Vector3(10f, 0f, -14f);
                    break;

                case GladiatorWeaponType.HookSickle:
                    // Low stalking hunter crouch: jagged hook sickle poised low-right, iron trap tucked chest-side!
                    stanceKneeBase = 19f;
                    stanceCrouchY = -0.014f;
                    targetTorsoEuler = new Vector3(8f, 16f + breathWave * 1.8f, 0f);
                    targetRightArmEuler = new Vector3(-24f + breathWave * 3.0f, 22f, -18f);
                    targetRightElbow = -38f - breathWave * 3.5f;
                    targetSwordWrist = new Vector3(16f, -18f, -8f);
                    targetLeftArmEuler = new Vector3(-22f - breathWave * 2.0f, 12f, 20f);
                    targetLeftElbow = -36f;
                    targetShieldWrist = new Vector3(8f, 14f, -8f);
                    break;
            }

            // Articulated Running & Strafe Gait — cross-step abduction when strafing + elastic knees, spine counter-bend & wrist lag!
            bool isStumblingBack = (fleshHitPulse > 0.08f || (combat != null && combat.IsStaggered)) && localVel.z < -0.9f;
            float gaitScale = isStumblingBack ? 0.55f : 1.0f;
            float sinG = Mathf.Sin(isStumblingBack ? _gaitPhase * 1.75f : _gaitPhase);
            float cosG = Mathf.Cos(isStumblingBack ? _gaitPhase * 1.75f : _gaitPhase);
            float leftLegSwing = sinG * limbSwingAngle * _gaitBlend * gaitScale;
            float rightLegSwing = -sinG * limbSwingAngle * _gaitBlend * gaitScale;
            float strafeNorm = Mathf.Clamp(localVel.x / Mathf.Max(1f, maxSpeed), -1f, 1f);
            float targetHipRollL = 3f + strafeNorm * 14f * _gaitBlend + sinG * 4.5f * _gaitBlend;
            float targetHipRollR = -3f + strafeNorm * 14f * _gaitBlend - sinG * 4.5f * _gaitBlend;
            float targetHipYawL = sinG * 5.5f * _gaitBlend;
            float targetHipYawR = -sinG * 5.5f * _gaitBlend;
            float targetAttackRootPitch = 0f;
            float targetAttackRootRoll = 0f;

            // Asymmetric elastic knee bend: lifts high on pass, absorbs landing weight on heel plant!
            float leftLift = Mathf.Clamp01(cosG * 0.72f + Mathf.Max(0f, -sinG) * 0.85f);
            float rightLift = Mathf.Clamp01(-cosG * 0.72f + Mathf.Max(0f, sinG) * 0.85f);
            float landFlex = Mathf.Max(0f, -doubleGait) * 7.5f * _gaitBlend;
            float targetLeftHip = leftLegSwing - stanceKneeBase * 0.45f * (1f - _gaitBlend * 0.5f) - dodgeKneeAdd * 0.45f - specialKneeTuck * 0.55f;
            float targetRightHip = rightLegSwing - stanceKneeBase * 0.45f * (1f - _gaitBlend * 0.5f) - dodgeKneeAdd * 0.45f - specialKneeTuck * 0.55f;
            float targetLeftKnee = Mathf.Clamp(stanceKneeBase + leftLift * 62f * _gaitBlend + landFlex + dodgeKneeAdd + specialKneeTuck, 2f, 86f);
            float targetRightKnee = Mathf.Clamp(stanceKneeBase + rightLift * 62f * _gaitBlend + landFlex + dodgeKneeAdd + specialKneeTuck, 2f, 86f);

            // Counter-rotating shoulders, spine counter-tilt & natural inward-arcing arm/elbow/wrist swing!
            // Two-handed weapons keep both fists coherently gripping & bobbing with the haft while sprinting!
            float armSwingMult = isTwoHandedGrip ? 0.30f : 0.72f;
            float leftCarrySwing = isTwoHandedGrip ? leftLegSwing : rightLegSwing;
            targetTorsoEuler.y += -sinG * (isTwoHandedGrip ? 11f : 15f) * _gaitBlend;
            targetTorsoEuler.x += speedN * 8.5f - doubleGait * 3.8f * _gaitBlend;
            targetTorsoEuler.z += -sinG * 3.6f * _weightSwayMult * _gaitBlend;
            targetRightArmEuler.x += -leftLegSwing * armSwingMult;
            targetRightArmEuler.y += -leftLegSwing * (isTwoHandedGrip ? 0.08f : 0.14f);
            targetRightArmEuler.z += Mathf.Max(0f, -leftLegSwing) * (isTwoHandedGrip ? 0.08f : 0.16f);
            targetLeftArmEuler.x += -leftCarrySwing * armSwingMult;
            targetLeftArmEuler.y += -leftCarrySwing * (isTwoHandedGrip ? 0.08f : 0.14f);
            targetLeftArmEuler.z -= Mathf.Max(0f, -leftCarrySwing) * (isTwoHandedGrip ? 0.06f : 0.16f);
            targetRightElbow += -Mathf.Max(0f, -leftLegSwing) * (isTwoHandedGrip ? 0.22f : 0.45f) - Mathf.Abs(sinG) * (isTwoHandedGrip ? 6f : 11f) * _gaitBlend;
            targetLeftElbow += -Mathf.Max(0f, -leftCarrySwing) * (isTwoHandedGrip ? 0.22f : 0.45f) - Mathf.Abs(sinG) * (isTwoHandedGrip ? 6f : 11f) * _gaitBlend;
            targetSwordWrist += new Vector3(cosG * (isTwoHandedGrip ? 6f : 11f) * _gaitBlend, 0f, sinG * (isTwoHandedGrip ? 4f : 7f) * _gaitBlend);
            targetShieldWrist += new Vector3(-cosG * 7f * _gaitBlend, 0f, -sinG * 5f * _gaitBlend);

            // --- 7. COMBAT OVERLAYS (ATTACKS, SPECIALS, BLOCK, STAGGER, EMOTE, VICTORY) ---
            float springStiff = 210f;
            float springDamp = 22f;
            float poseSmoothRate = 14f;
            bool isAttackingPose = false;

            if (isVictoryCheer)
            {
                springStiff = 190f;
                springDamp = 20f;
                poseSmoothRate = 12f;
                float pump = Mathf.Sin(Time.time * 5.2f);
                targetTorsoEuler = new Vector3(-8f, Mathf.Sin(Time.time * 2.6f) * 14f, 0f);
                targetRightArmEuler = new Vector3(-124f + pump * 14f, 12f, -14f + pump * 8f);
                targetRightElbow = -12f - Mathf.Max(0f, -pump) * 16f;
                targetSwordWrist = new Vector3(16f + pump * 10f, 0f, 0f);
                targetLeftArmEuler = new Vector3(-48f - pump * 10f, -22f, 22f);
                targetLeftElbow = -32f;
                targetLeftKnee = 12f + Mathf.Abs(pump) * 26f;
                targetRightKnee = 12f + Mathf.Abs(pump) * 26f;
            }
            else if (_selectEmoteTimer > 0f)
            {
                springStiff = 230f;
                springDamp = 19f;
                float ep = 1f - (_selectEmoteTimer / 0.56f);
                float arc = Mathf.Sin(ep * Mathf.PI);
                targetTorsoEuler = new Vector3(-8f * arc, Mathf.Sin(ep * Mathf.PI * 2f) * 14f, 0f);
                if (isTwoHandedGrip)
                {
                    // Heroic two-handed salute lift — never drop heavy axe/hammer/staff into one hand!
                    targetRightArmEuler += new Vector3(-22f * arc, -6f * arc, 4f * arc);
                    targetRightElbow = Mathf.Lerp(targetRightElbow, -32f, arc);
                    targetSwordWrist += new Vector3(10f * arc, 0f, 4f * arc);
                    targetLeftArmEuler += new Vector3(-18f * arc, 6f * arc, 0f);
                }
                else
                {
                    targetRightArmEuler = new Vector3(Mathf.Lerp(-22f, -126f, arc), 18f, -24f * arc);
                    targetRightElbow = Mathf.Lerp(-32f, -14f, arc);
                    targetSwordWrist = new Vector3(18f * arc, 0f, Mathf.Sin(ep * Mathf.PI * 3f) * 16f);
                    targetLeftArmEuler = new Vector3(-34f * arc - 14f, -18f, 22f);
                }
                targetLeftKnee += arc * 22f;
                targetRightKnee += arc * 22f;
            }
            else if (combat != null)
            {
                bool special = combat.IsSpecialAttack;

                if (special && combat.IsWindingUp)
                {
                    isAttackingPose = true;
                    springStiff = 320f;
                    springDamp = 26f;
                    poseSmoothRate = 22f;
                    float w = Ease.OutCubic(combat.AttackPhaseProgress);
                    if (wType == GladiatorWeaponType.SwordShield)
                    {
                        targetTorsoEuler = new Vector3(10f * w, Mathf.Lerp(8f, 38f, w), 0f);
                        targetLeftArmEuler = new Vector3(Mathf.Lerp(-26f, -48f, w), Mathf.Lerp(20f, 74f, w), -14f);
                        targetLeftElbow = Mathf.Lerp(-38f, -62f, w);
                        targetRightArmEuler = new Vector3(Mathf.Lerp(-18f, 24f, w), 22f, -18f);
                        targetRightElbow = -45f;
                    }
                    else if (wType == GladiatorWeaponType.DualBlades || wType == GladiatorWeaponType.BattleStaff)
                    {
                        targetTorsoEuler = new Vector3(12f * w, Mathf.Lerp(0f, -56f, w), 0f);
                        targetRightArmEuler = new Vector3(-20f, 72f, -12f);
                        targetRightElbow = -16f;
                        targetSwordWrist = new Vector3(50f, 0f, 0f);
                        targetLeftArmEuler = new Vector3(-20f, -72f, 12f);
                        targetLeftElbow = -16f;
                        targetShieldWrist = new Vector3(54f, 0f, 0f);
                    }
                    else if (wType == GladiatorWeaponType.CurvedSabre)
                    {
                        targetTorsoEuler = new Vector3(12f * w, Mathf.Lerp(28f, -58f, w), 8f * w);
                        targetRightArmEuler = new Vector3(-18f, Mathf.Lerp(24f, -74f, w), 10f * w);
                        targetRightElbow = Mathf.Lerp(-30f, -18f, w);
                        targetSwordWrist = new Vector3(Mathf.Lerp(10f, 54f, w), 90f * w, 0f);
                        targetLeftArmEuler = new Vector3(24f, -30f, 34f);
                    }
                    else if (wType == GladiatorWeaponType.Katana)
                    {
                        // IAIDO KESİĞİ windup: coiled low samurai draw across left hip
                        targetTorsoEuler = new Vector3(16f * w, Mathf.Lerp(24f, -64f, w), 10f * w);
                        targetRightArmEuler = new Vector3(-24f, Mathf.Lerp(-26f, -68f, w), 12f);
                        targetRightElbow = Mathf.Lerp(-44f, -26f, w);
                        targetSwordWrist = new Vector3(Mathf.Lerp(18f, 52f, w), -90f * w, 0f);
                        targetLeftArmEuler = new Vector3(-28f, 34f, -8f);
                        targetLeftElbow = -36f;
                    }
                    else if (wType == GladiatorWeaponType.HookSickle)
                    {
                        // DEMİR KAPAN windup: athletic crouch lowering iron trap toward the sand
                        targetTorsoEuler = new Vector3(26f * w, -12f * w, 0f);
                        targetLeftArmEuler = new Vector3(Mathf.Lerp(-22f, 36f, w), 18f, 6f);
                        targetLeftElbow = Mathf.Lerp(-36f, -12f, w);
                        targetRightArmEuler = new Vector3(10f, 26f, -22f);
                        targetRightElbow = -44f;
                        stanceCrouchY -= 0.14f * w;
                        targetLeftKnee += 32f * w;
                        targetRightKnee += 28f * w;
                    }
                    else // GreatAxe, WarHammer & SpikedMace crushing windup!
                    {
                        float axeEdgeY = wType == GladiatorWeaponType.GreatAxe ? 90f : 0f;
                        targetTorsoEuler = new Vector3(-14f * w, Mathf.Lerp(14f, 20f, w), 0f);
                        targetRightArmEuler = new Vector3(Mathf.Lerp(-24f, -118f, w), 14f, -10f);
                        targetRightElbow = Mathf.Lerp(-24f, -28f, w);
                        targetSwordWrist = new Vector3(Mathf.Lerp(-8f, 0f, w), axeEdgeY * w, 0f);
                        targetLeftArmEuler = new Vector3(Mathf.Lerp(-18f, -112f, w), 24f, 10f);
                        targetLeftElbow = -28f;
                    }
                }
                else if (special && combat.IsInActiveSwing)
                {
                    isAttackingPose = true;
                    springStiff = 500f;
                    springDamp = 28f;
                    poseSmoothRate = 36f;
                    float s = Ease.OutCubic(combat.AttackPhaseProgress);
                    if (wType == GladiatorWeaponType.SwordShield)
                    {
                        targetTorsoEuler = new Vector3(16f, 40f, -6f);
                        targetLeftArmEuler = new Vector3(-34f, 78f, -18f);
                        targetLeftElbow = -24f;
                        targetLeftThrustZ = 0.22f;
                        targetRightArmEuler = new Vector3(28f, 26f, -22f);
                        targetRightElbow = -30f;
                    }
                    else if (wType == GladiatorWeaponType.DualBlades || wType == GladiatorWeaponType.BattleStaff)
                    {
                        targetTorsoEuler = new Vector3(10f, 0f, 0f);
                        targetRightArmEuler = new Vector3(-18f, 78f, -10f);
                        targetRightElbow = -8f;
                        targetSwordWrist = new Vector3(48f, 0f, 0f);
                        targetLeftArmEuler = new Vector3(-18f, -78f, 10f);
                        targetLeftElbow = -8f;
                        targetShieldWrist = new Vector3(52f, 0f, 0f);
                    }
                    else if (wType == GladiatorWeaponType.CurvedSabre)
                    {
                        targetTorsoEuler = new Vector3(14f, Mathf.Lerp(-58f, 64f, s), -10f);
                        targetRightArmEuler = new Vector3(-18f, Mathf.Lerp(-74f, 78f, s), Mathf.Lerp(10f, -12f, s));
                        targetRightElbow = Mathf.Lerp(-18f, -6f, s);
                        targetSwordWrist = new Vector3(Mathf.Lerp(54f, 46f, s), 90f, 0f);
                    }
                    else if (wType == GladiatorWeaponType.Katana)
                    {
                        // IAIDO KESİĞİ dash-slash: explosive two-handed horizontal sweep!
                        targetTorsoEuler = new Vector3(14f, Mathf.Lerp(-64f, 62f, s), -10f * s);
                        targetRightArmEuler = new Vector3(-24f, Mathf.Lerp(-68f, 72f, s), Mathf.Lerp(12f, -12f, s));
                        targetRightElbow = Mathf.Lerp(-26f, -8f, s);
                        targetSwordWrist = new Vector3(Mathf.Lerp(52f, 46f, s), -90f, 0f);
                        targetLeftArmEuler = new Vector3(-26f, Mathf.Lerp(34f, -44f, s), 8f);
                        targetLeftElbow = -14f;
                    }
                    else if (wType == GladiatorWeaponType.HookSickle)
                    {
                        // DEMİR KAPAN snap-plant onto the sand
                        targetTorsoEuler = new Vector3(24f, Mathf.Lerp(-12f, 10f, s), 0f);
                        targetLeftArmEuler = new Vector3(44f, 12f, 4f);
                        targetLeftElbow = -8f;
                        targetRightArmEuler = new Vector3(-16f, 24f, -20f);
                        targetRightElbow = -38f;
                        stanceCrouchY -= 0.14f;
                        targetLeftKnee += 32f;
                        targetRightKnee += 28f;
                    }
                    else // GreatAxe, WarHammer & SpikedMace crushing slam!
                    {
                        float axeEdgeY = wType == GladiatorWeaponType.GreatAxe ? 90f : 0f;
                        targetTorsoEuler = new Vector3(Mathf.Lerp(-14f, 26f, s), Mathf.Lerp(20f, -28f, s), 0f);
                        targetRightArmEuler = new Vector3(Mathf.Lerp(-118f, 28f, s), Mathf.Lerp(14f, -20f, s), Mathf.Lerp(-10f, 14f, s));
                        targetRightElbow = Mathf.Lerp(-28f, -6f, s);
                        targetSwordWrist = new Vector3(Mathf.Lerp(0f, 56f, s), axeEdgeY, 0f);
                        targetLeftArmEuler = new Vector3(Mathf.Lerp(-112f, 22f, s), 18f, 10f);
                        targetLeftElbow = Mathf.Lerp(-28f, -10f, s);
                    }
                    CaptureFollowThrough(new AttackPoseTargets
                    {
                        Torso = targetTorsoEuler,
                        RightArm = targetRightArmEuler,
                        LeftArm = targetLeftArmEuler,
                        RightElbow = targetRightElbow,
                        LeftElbow = targetLeftElbow,
                        SwordWrist = targetSwordWrist,
                        ShieldWrist = targetShieldWrist,
                        RightThrustZ = targetRightThrustZ,
                        LeftThrustZ = targetLeftThrustZ,
                        LeftHipPitch = targetLeftHip,
                        RightHipPitch = targetRightHip,
                        LeftKnee = targetLeftKnee,
                        RightKnee = targetRightKnee,
                        HipYaw = targetHipYawL,
                        CrouchDelta = 0f,
                        RootPitch = targetAttackRootPitch,
                        RootRoll = targetAttackRootRoll
                    });
                }
                else if (combat.IsWindingUp)
                {
                    isAttackingPose = true;
                    springStiff = 310f;
                    springDamp = 22f;
                    poseSmoothRate = 22f;
                    float w = Ease.OutCubic(combat.AttackPhaseProgress);

                    BuildWeaponSwingPair(wType, combat.CurrentSwingVariant, out AttackPoseTargets windupPose, out _);
                    AttackPoseTargets idleBase = new AttackPoseTargets
                    {
                        Torso = targetTorsoEuler,
                        RightArm = targetRightArmEuler,
                        LeftArm = targetLeftArmEuler,
                        RightElbow = targetRightElbow,
                        LeftElbow = targetLeftElbow,
                        SwordWrist = targetSwordWrist,
                        ShieldWrist = targetShieldWrist,
                        RightThrustZ = targetRightThrustZ,
                        LeftThrustZ = targetLeftThrustZ,
                        LeftHipPitch = targetLeftHip,
                        RightHipPitch = targetRightHip,
                        LeftKnee = targetLeftKnee,
                        RightKnee = targetRightKnee,
                        HipYaw = 0f,
                        CrouchDelta = 0f,
                        RootPitch = 0f,
                        RootRoll = 0f
                    };

                    AttackPoseTargets blended = BlendAttackPose(idleBase, windupPose, w, wristWhip: false);
                    ApplyAttackPoseTargets(
                        blended,
                        out targetTorsoEuler,
                        out targetRightArmEuler,
                        out targetLeftArmEuler,
                        out targetRightElbow,
                        out targetLeftElbow,
                        out targetSwordWrist,
                        out targetShieldWrist,
                        out targetRightThrustZ,
                        out targetLeftThrustZ,
                        ref targetLeftHip,
                        ref targetRightHip,
                        ref targetLeftKnee,
                        ref targetRightKnee,
                        out targetHipYawL,
                        out targetHipYawR,
                        ref stanceCrouchY,
                        out targetAttackRootPitch,
                        out targetAttackRootRoll);
                }
                else if (combat.IsInActiveSwing)
                {
                    isAttackingPose = true;
                    springStiff = 540f;
                    springDamp = 29f;
                    poseSmoothRate = 40f;
                    float s = Ease.OutCubic(combat.AttackPhaseProgress);

                    BuildWeaponSwingPair(wType, combat.CurrentSwingVariant, out AttackPoseTargets windupPose, out AttackPoseTargets swingPose);
                    AttackPoseTargets blended = BlendAttackPose(windupPose, swingPose, s, wristWhip: true);
                    ApplyAttackPoseTargets(
                        blended,
                        out targetTorsoEuler,
                        out targetRightArmEuler,
                        out targetLeftArmEuler,
                        out targetRightElbow,
                        out targetLeftElbow,
                        out targetSwordWrist,
                        out targetShieldWrist,
                        out targetRightThrustZ,
                        out targetLeftThrustZ,
                        ref targetLeftHip,
                        ref targetRightHip,
                        ref targetLeftKnee,
                        ref targetRightKnee,
                        out targetHipYawL,
                        out targetHipYawR,
                        ref stanceCrouchY,
                        out targetAttackRootPitch,
                        out targetAttackRootRoll);
                    CaptureFollowThrough(blended);
                }
                else if (combat.IsRecovering)
                {
                    // Hold natural full-body follow-through briefly before springing smoothly back to athletic guard!
                    float recP = combat.AttackPhaseProgress;
                    float holdWeight = Mathf.Clamp01(1f - (recP / 0.36f));
                    springStiff = Mathf.Lerp(145f, 235f, recP);
                    springDamp = Mathf.Lerp(15f, 22f, recP);
                    poseSmoothRate = 12f;
                    if (_hasFollowThroughPose && holdWeight > 0.01f)
                    {
                        AttackPoseTargets restPose = new AttackPoseTargets
                        {
                            Torso = targetTorsoEuler,
                            RightArm = targetRightArmEuler,
                            LeftArm = targetLeftArmEuler,
                            RightElbow = targetRightElbow,
                            LeftElbow = targetLeftElbow,
                            SwordWrist = targetSwordWrist,
                            ShieldWrist = targetShieldWrist,
                            RightThrustZ = targetRightThrustZ,
                            LeftThrustZ = targetLeftThrustZ,
                            LeftHipPitch = targetLeftHip,
                            RightHipPitch = targetRightHip,
                            LeftKnee = targetLeftKnee,
                            RightKnee = targetRightKnee,
                            HipYaw = targetHipYawL,
                            CrouchDelta = 0f,
                            RootPitch = 0f,
                            RootRoll = 0f
                        };
                        AttackPoseTargets settled = BlendAttackPose(restPose, _lastFollowThroughPose, holdWeight, wristWhip: false);
                        ApplyAttackPoseTargets(
                            settled,
                            out targetTorsoEuler,
                            out targetRightArmEuler,
                            out targetLeftArmEuler,
                            out targetRightElbow,
                            out targetLeftElbow,
                            out targetSwordWrist,
                            out targetShieldWrist,
                            out targetRightThrustZ,
                            out targetLeftThrustZ,
                            ref targetLeftHip,
                            ref targetRightHip,
                            ref targetLeftKnee,
                            ref targetRightKnee,
                            out targetHipYawL,
                            out targetHipYawR,
                            ref stanceCrouchY,
                            out targetAttackRootPitch,
                            out targetAttackRootRoll);
                    }
                }
                else if (combat.IsStaggered)
                {
                    springStiff = 220f;
                    springDamp = 20f;
                    poseSmoothRate = 14f;
                    float st = Mathf.Sin(combat.StaggerNormalized * Mathf.PI);
                    targetTorsoEuler = new Vector3(-16f * st, Mathf.Sin(Time.time * 14f) * 14f * st, 0f);
                    targetRightArmEuler += new Vector3(-32f * st, 18f * st, -38f * st);
                    targetLeftArmEuler += new Vector3(-26f * st, -18f * st, 36f * st);
                    targetRightElbow = -14f;
                    targetLeftElbow = -14f;
                }
            }

            // Shield Block Blend (shield bearers raise shield squarely in front of chest + tuck weapon behind for riposte!)
            bool hasShield = wType == GladiatorWeaponType.SwordShield
                          || wType == GladiatorWeaponType.SpikedMace;
            bool isBlocking = combat != null && combat.IsBlocking && !isVictoryCheer;
            _blockBlend = Mathf.MoveTowards(_blockBlend, isBlocking ? 1f : 0f, dt * 11f);
            if (_blockBlend > 0.001f)
            {
                float jolt = _shieldJoltTimer > 0f ? Mathf.Sin((_shieldJoltTimer / 0.20f) * Mathf.PI) * 22f : 0f;
                if (hasShield)
                {
                    targetLeftArmEuler = Vector3.Lerp(targetLeftArmEuler, new Vector3(-34f - jolt, 42f - jolt * 0.4f, 6f), _blockBlend);
                    targetLeftElbow = Mathf.Lerp(targetLeftElbow, -44f - jolt * 0.5f, _blockBlend);
                    targetShieldWrist = Vector3.Lerp(targetShieldWrist, Vector3.zero, _blockBlend);
                    targetRightArmEuler = Vector3.Lerp(targetRightArmEuler, new Vector3(-24f, 22f, -18f), _blockBlend);
                    targetRightElbow = Mathf.Lerp(targetRightElbow, -46f, _blockBlend);
                    targetSwordWrist = Vector3.Lerp(targetSwordWrist, new Vector3(12f, 0f, -8f), _blockBlend);
                    targetTorsoEuler.y = Mathf.Lerp(targetTorsoEuler.y, 18f, _blockBlend * 0.78f);
                    targetTorsoEuler.x = Mathf.Lerp(targetTorsoEuler.x, 10f, _blockBlend);
                    targetLeftKnee += 18f * _blockBlend;
                    targetRightKnee += 18f * _blockBlend;
                    stanceCrouchY -= 0.06f * _blockBlend;
                }
                else
                {
                    targetLeftArmEuler = Vector3.Lerp(targetLeftArmEuler, new Vector3(-40f - jolt, 62f - jolt * 0.5f, -14f), _blockBlend);
                    targetLeftElbow = Mathf.Lerp(targetLeftElbow, -56f - jolt * 0.6f, _blockBlend);
                    targetShieldWrist = Vector3.Lerp(targetShieldWrist, new Vector3(-8f, 12f, 0f), _blockBlend);
                    targetTorsoEuler.y = Mathf.Lerp(targetTorsoEuler.y, 24f, _blockBlend * 0.72f);
                    targetTorsoEuler.x = Mathf.Lerp(targetTorsoEuler.x, 8f, _blockBlend);
                    targetLeftKnee += 18f * _blockBlend;
                    targetRightKnee += 18f * _blockBlend;
                    stanceCrouchY -= 0.055f * _blockBlend;
                }
            }

            // --- 7B. ARTICULATED ORGANIC FLESH HIT REACTION (WHIPLASH + TORSO TWIST + KNEE BUCKLE + ARM FLAIL!) ---
            if (fleshHitPulse > 0.02f && !isVictoryCheer)
            {
                springStiff = 460f;
                springDamp = 24f;
                poseSmoothRate = 28f;
                float hp = Mathf.Clamp(fleshHitPulse, 0f, 1.30f);
                // Light slashes crunch the gut/ribs forward & twist violently in blade direction; heavy cleaves arch chest back athletically!
                float torsoPitchHit = _impactWasHeavy ? -19f * hp : 21f * hp;
                float torsoYawHit = 38f * _impactSlashSide * hp;
                float torsoRollHit = -14f * _impactSlashSide * hp;

                targetTorsoEuler = new Vector3(torsoPitchHit, torsoYawHit, torsoRollHit);

                // Arms fling open / recoil defensively instead of staying frozen like a dummy!
                targetRightArmEuler += new Vector3(_impactWasHeavy ? -36f * hp : 18f * hp, 28f * hp, -42f * hp);
                targetLeftArmEuler += new Vector3(_impactWasHeavy ? -32f * hp : 14f * hp, -28f * hp, 38f * hp);
                targetRightElbow = _impactWasHeavy ? -16f : -42f;
                targetLeftElbow = _impactWasHeavy ? -16f : -42f;

                // Knees visibly buckle & hips drop as the fighter absorbs the blow!
                targetLeftKnee = Mathf.Clamp(targetLeftKnee + 38f * hp, 4f, 82f);
                targetRightKnee = Mathf.Clamp(targetRightKnee + 34f * hp, 4f, 82f);
                targetLeftHip -= 16f * hp;
                targetRightHip -= 12f * hp;
                stanceCrouchY -= 0.13f * Mathf.Clamp01(hp);
            }

            // --- 7C. BEAR-TRAP ROOT STRUGGLE TREMOR ---
            if (combat != null && combat.IsRooted && !isVictoryCheer)
            {
                float struggle = Mathf.Sin(Time.time * 28f);
                targetTorsoEuler.x += 12f;
                targetTorsoEuler.z += struggle * 6f;
                targetLeftKnee = Mathf.Clamp(targetLeftKnee + 24f, 10f, 84f);
                targetRightKnee = Mathf.Clamp(targetRightKnee + 24f, 10f, 84f);
                stanceCrouchY -= 0.08f;
            }

            // --- 8. SMOOTHLY DAMP ALL ARTICULATED BONES (2ND-ORDER SPRINGS FOR NATURAL WEIGHT & FOLLOW-THROUGH!) ---
            float boneAlpha = 1f - Mathf.Exp(-poseSmoothRate * dt);
            float legAlpha = 1f - Mathf.Exp(-18f * dt);

            _curTorsoEuler = _springTorso.StepAngle(targetTorsoEuler, springStiff, springDamp, dt);
            float torsoTwistDelta = Mathf.DeltaAngle(_prevTorsoYaw, _curTorsoEuler.y);
            _prevTorsoYaw = _curTorsoEuler.y;
            CurrentTorsoTwistVelocity = Mathf.Lerp(CurrentTorsoTwistVelocity, torsoTwistDelta / Mathf.Max(0.005f, dt), 1f - Mathf.Exp(-14f * dt));
            _curRightArmEuler = _springRightArm.StepAngle(targetRightArmEuler, springStiff * 1.08f, springDamp * 0.96f, dt);
            _curLeftArmEuler = _springLeftArm.StepAngle(targetLeftArmEuler, springStiff * 1.05f, springDamp * 0.96f, dt);
            _curRightArmThrustZ = Mathf.Lerp(_curRightArmThrustZ, targetRightThrustZ, boneAlpha);
            _curLeftArmThrustZ = Mathf.Lerp(_curLeftArmThrustZ, targetLeftThrustZ, boneAlpha);
            _curRightElbowPitch = Mathf.Clamp(Mathf.Lerp(_curRightElbowPitch, Mathf.Clamp(targetRightElbow, -98f, -2f), boneAlpha), -98f, -2f);
            _curLeftElbowPitch = Mathf.Clamp(Mathf.Lerp(_curLeftElbowPitch, Mathf.Clamp(targetLeftElbow, -98f, -2f), boneAlpha), -98f, -2f);
            _curSwordWristOffset = LerpEuler(_curSwordWristOffset, targetSwordWrist, boneAlpha);
            _curShieldWristOffset = LerpEuler(_curShieldWristOffset, targetShieldWrist, boneAlpha);

            _curLeftHipPitch = Mathf.Lerp(_curLeftHipPitch, targetLeftHip, legAlpha);
            _curRightHipPitch = Mathf.Lerp(_curRightHipPitch, targetRightHip, legAlpha);
            _leftHipRoll = Mathf.Lerp(_leftHipRoll, targetHipRollL, legAlpha);
            _rightHipRoll = Mathf.Lerp(_rightHipRoll, targetHipRollR, legAlpha);
            _leftHipYaw = Mathf.Lerp(_leftHipYaw, targetHipYawL, legAlpha);
            _rightHipYaw = Mathf.Lerp(_rightHipYaw, targetHipYawR, legAlpha);
            _curAttackRootPitch = Mathf.Lerp(_curAttackRootPitch, targetAttackRootPitch, legAlpha);
            _curAttackRootRoll = Mathf.Lerp(_curAttackRootRoll, targetAttackRootRoll, legAlpha);
            _curLeftKneePitch = Mathf.Lerp(_curLeftKneePitch, targetLeftKnee, legAlpha);
            _curRightKneePitch = Mathf.Lerp(_curRightKneePitch, targetRightKnee, legAlpha);
            _curCrouchY = Mathf.Lerp(_curCrouchY, stanceCrouchY + dodgeCrouchY + settleCrouchY, legAlpha);

            // Apply Root, Pelvis Weight-Shift, Torso, Legs, Knees, Arms, Elbows, Wrists!
            visuals.VisualRoot.localPosition = _baseVisualLocalPos + new Vector3(
                shudderOffset.x + _pelvisSwayX,
                idleBob + gaitBob + _curCrouchY + specialJumpY + victoryHopY + shudderOffset.y,
                shudderOffset.z);
            visuals.VisualRoot.localRotation = Quaternion.Euler(
                forwardPitch + staggerPitch + recoilPitch + dodgePitch + specialTiltPitch + _curAttackRootPitch,
                specialSpinYaw,
                weightRoll + sideRoll + recoilRoll + dodgeRoll + staggerRoll + _curAttackRootRoll);
            visuals.VisualRoot.localScale = scaleMod;

            if (visuals.LeftLegPivot != null)
                visuals.LeftLegPivot.localRotation = Quaternion.Euler(_curLeftHipPitch, _leftHipYaw, _leftHipRoll);
            if (visuals.RightLegPivot != null)
                visuals.RightLegPivot.localRotation = Quaternion.Euler(_curRightHipPitch, _rightHipYaw, _rightHipRoll);
            if (visuals.LeftKneePivot != null)
                visuals.LeftKneePivot.localRotation = Quaternion.Euler(_curLeftKneePitch, 0f, 0f);
            if (visuals.RightKneePivot != null)
                visuals.RightKneePivot.localRotation = Quaternion.Euler(_curRightKneePitch, 0f, 0f);

            if (visuals.Torso != null)
            {
                visuals.Torso.localPosition = _baseTorsoLocalPos;
                visuals.Torso.localRotation = Quaternion.Euler(_curTorsoEuler);
            }

            if (visuals.ChestTransform != null && _baseChestLocalScale.sqrMagnitude > 0.001f)
            {
                float chestBreath = 1f + breathWave * 0.032f;
                visuals.ChestTransform.localScale = new Vector3(
                    _baseChestLocalScale.x * chestBreath,
                    _baseChestLocalScale.y * (1f + breathWave * 0.018f),
                    _baseChestLocalScale.z * chestBreath);
            }

            // Scapular forward-inward protraction during 2H stances gives heavy & katana characters comfortable 2-hand reach!
            float protractZ = (isTwoHandedGrip && !isVictoryCheer) ? Mathf.Clamp(_torsoHalfD * 0.24f, 0.03f, 0.06f) : 0f;
            float protractInX = (isTwoHandedGrip && !isVictoryCheer) ? Mathf.Clamp(_torsoHalfW * 0.07f, 0.015f, 0.035f) : 0f;
            if (visuals.RightArmPivot != null)
            {
                visuals.RightArmPivot.localPosition = _baseRightArmLocalPos + new Vector3(-protractInX, 0f, _curRightArmThrustZ + protractZ);
                visuals.RightArmPivot.localRotation = Quaternion.Euler(_curRightArmEuler);
            }
            if (visuals.LeftArmPivot != null)
            {
                visuals.LeftArmPivot.localPosition = _baseLeftArmLocalPos + new Vector3(protractInX, 0f, _curLeftArmThrustZ + protractZ);
                visuals.LeftArmPivot.localRotation = Quaternion.Euler(_curLeftArmEuler);
            }

            if (visuals.RightElbowPivot != null)
                visuals.RightElbowPivot.localRotation = Quaternion.Euler(_curRightElbowPitch, 0f, 0f);
            if (visuals.LeftElbowPivot != null)
                visuals.LeftElbowPivot.localRotation = Quaternion.Euler(_curLeftElbowPitch, 0f, 0f);

            // Apply handle-roll (Y) rightmost so rolling the blade edge around the weapon shaft NEVER bends the shaft sideways!
            if (visuals.SwordPivot != null)
                visuals.SwordPivot.localRotation = _baseSwordLocalRot
                    * Quaternion.Euler(_curSwordWristOffset.x, 0f, _curSwordWristOffset.z)
                    * Quaternion.Euler(0f, _curSwordWristOffset.y, 0f);
            if (visuals.ShieldPivot != null)
                visuals.ShieldPivot.localRotation = _baseShieldLocalRot
                    * Quaternion.Euler(_curShieldWristOffset.x, 0f, _curShieldWristOffset.z)
                    * Quaternion.Euler(0f, _curShieldWristOffset.y, 0f);

            // --- 8A. HYBRID IMPORTED MOCAP (Stance, Run, Strafe, Roll, Block, Hit) + CUSTOM EDGE-ALIGNED ATTACKS ---
            bool isTitleShowcase = ArenaGameLoop.Instance != null && ArenaGameLoop.Instance.State == RunState.Title;
            if (useImportedHumanoidClips && !isVictoryCheer && combat != null && GladiatorAnimationLibrary.Load() != null)
            {
                if (_humanoidDriver == null)
                    _humanoidDriver = GetComponent<GladiatorHumanoidDriver>() ?? gameObject.AddComponent<GladiatorHumanoidDriver>();

                // Smoothly hand off to our custom edge-aligned weapon attack system during attacks (0.06s),
                // then glide seamlessly back to imported mocap stance/locomotion when the swing finishes (0.11s)!
                float targetMocapW = isAttackingPose ? 0f : 1f;
                float blendSpeed = isAttackingPose ? 16f : 9f;
                _mocapPoseWeight = Mathf.MoveTowards(_mocapPoseWeight, targetMocapW, dt * blendSpeed);

                // Heavy 2H weapons AND active shield guard preserve custom articulated arms + wrist orientation
                // while mocap drives grounded legs/locomotion smoothly!
                bool preserveCustomArms = isTwoHandedGrip || (_blockBlend > 0.05f);
                if (_humanoidDriver.EvaluateAndApply(
                    dt, combat, visuals, localVel, isTitleShowcase, _dodgeAnimTimer > 0f, _mocapPoseWeight, preserveCustomArms,
                    _baseVisualLocalPos, _baseTorsoLocalPos, _baseVisualLocalScale))
                {
                    if (shudderOffset.sqrMagnitude > 0f)
                        visuals.VisualRoot.localPosition += shudderOffset;
                    if (!preserveCustomArms)
                    {
                        if (visuals.SwordPivot != null)
                            visuals.SwordPivot.localRotation = Quaternion.Slerp(visuals.SwordPivot.localRotation, _baseSwordLocalRot, _mocapPoseWeight);
                        if (visuals.ShieldPivot != null)
                            visuals.ShieldPivot.localRotation = Quaternion.Slerp(visuals.ShieldPivot.localRotation, _baseShieldLocalRot, _mocapPoseWeight);
                    }
                    else if (hasShield && _blockBlend > 0.05f && visuals.Torso != null)
                    {
                        visuals.Torso.localRotation = Quaternion.Slerp(visuals.Torso.localRotation, Quaternion.Euler(_curTorsoEuler), _blockBlend);
                    }
                }
            }

            if (hasShield && _blockBlend > 0.01f && visuals.ShieldPivot != null)
            {
                Vector3 shieldFaceDir = (transform.forward - transform.right * 0.14f).normalized;
                Quaternion desiredShieldWorldRot = Quaternion.LookRotation(shieldFaceDir, Vector3.up) * Quaternion.Euler(-6f, 0f, 0f);
                visuals.ShieldPivot.rotation = Quaternion.Slerp(visuals.ShieldPivot.rotation, desiredShieldWorldRot, _blockBlend);
            }

            // --- 8B. TORSO CLEARANCE & ANALYTIC 2-BONE IK TWO-HANDED GRIP ---
            EnforceArmTorsoClearance(wType, isTwoHandedGrip);
            ApplyTwoHandedHeavyGripIK(wType, dt, isVictoryCheer, fleshHitPulse);

            // --- 9. DYNAMIC HEAD LOOK-AT + BLINKING EYES + REACTIVE EYEBROWS ---
            UpdateHeadAndFace(dt, idleTime, isVictoryCheer, isAttackingPose, recoilPitch, fleshHitPulse);

            // --- 10. SPRING-LAGGED SECONDARY MOTION (PLUME, CAPE, LOINCLOTH) ---
            UpdateSecondaryClothAndPlume(dt, idleTime, speedN, deltaYaw, specialSpinYaw, sinG);
        }

        public static bool TryGetTwoHandGripLocalY(GladiatorWeaponType wType, out float gripLocalY)
        {
            switch (wType)
            {
                case GladiatorWeaponType.GreatAxe:
                    gripLocalY = 0.34f;
                    return true;
                case GladiatorWeaponType.WarHammer:
                    gripLocalY = 0.36f;
                    return true;
                case GladiatorWeaponType.BattleStaff:
                    gripLocalY = 0.42f;
                    return true;
                case GladiatorWeaponType.Katana:
                    gripLocalY = -0.21f;
                    return true;
                case GladiatorWeaponType.WarClub:
                    gripLocalY = 0.34f;
                    return true;
                default:
                    gripLocalY = 0f;
                    return false;
            }
        }

        public static float GetTwoHandGripLocalY(GladiatorWeaponType wType)
        {
            return TryGetTwoHandGripLocalY(wType, out float gripLocalY) ? gripLocalY : 0f;
        }

        private void ApplyTwoHandedHeavyGripIK(GladiatorWeaponType wType, float dt, bool isVictoryCheer, float fleshHitPulse)
        {
            if (!TryGetTwoHandGripLocalY(wType, out float gripLocalY) || visuals == null || visuals.LeftArmPivot == null || visuals.LeftElbowPivot == null
                || visuals.ShieldPivot == null || visuals.SwordPivot == null || visuals.Torso == null)
            {
                _twoHandIkWeight = 0f;
                return;
            }

            bool releaseForEmoteOrStagger = isVictoryCheer
                || (combat != null && combat.IsStaggered)
                || fleshHitPulse > 0.35f;

            float targetWeight = releaseForEmoteOrStagger ? 0f : 1f;
            float blendRate = targetWeight > _twoHandIkWeight ? 18f : 14f;
            _twoHandIkWeight = Mathf.Lerp(_twoHandIkWeight, targetWeight, 1f - Mathf.Exp(-blendRate * dt));
            if (_twoHandIkWeight < 0.01f)
                return;

            Transform shoulder = visuals.LeftArmPivot;
            Transform elbow = visuals.LeftElbowPivot;
            Transform hand = visuals.ShieldPivot;

            Vector3 gripTargetWS = visuals.SwordPivot.TransformPoint(new Vector3(0f, gripLocalY, 0f));
            Vector3 sPos = shoulder.position;
            Vector3 ePos = elbow.position;
            Vector3 hPos = hand.position;

            float l1 = Vector3.Distance(sPos, ePos);
            float l2 = Vector3.Distance(ePos, hPos);
            if (l1 < 0.05f || l2 < 0.05f)
                return;

            Vector3 toTarget = gripTargetWS - sPos;
            float rawDist = toTarget.magnitude;
            if (rawDist < 0.001f)
                return;

            Vector3 dir = toTarget / rawDist;
            float maxReach = (l1 + l2) * 0.988f;
            float minReach = Mathf.Abs(l1 - l2) + 0.025f;
            float dist = Mathf.Clamp(rawDist, minReach, maxReach);

            // Law of cosines for exact shoulder-to-elbow elevation angle
            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));

            // Natural outward-left, forward elbow pole so left arm frames chest cleanly without chest penetration
            Vector3 poleRaw = visuals.Torso.TransformDirection(new Vector3(-0.80f, -0.30f, 0.56f));
            Vector3 bendDir = Vector3.ProjectOnPlane(poleRaw, dir);
            if (bendDir.sqrMagnitude < 1e-4f)
                bendDir = Vector3.ProjectOnPlane(-visuals.Torso.right, dir);
            bendDir.Normalize();

            Vector3 targetElbowPos = sPos + dir * (l1 * cosA) + bendDir * (l1 * sinA);
            Vector3 elbowLS = visuals.Torso.InverseTransformPoint(targetElbowPos);
            if (PushPointOutsideTorso(elbowLS, 0.080f * _limbThickness, -1f, out Vector3 pushedElbowLS))
            {
                // Redirect bendDir strictly inside the 2-bone intersection circle plane so |elbow - gripTargetWS| stays == l2!
                Vector3 circleCenter = sPos + dir * (l1 * cosA);
                Vector3 safeBend = Vector3.ProjectOnPlane(visuals.Torso.TransformPoint(pushedElbowLS) - circleCenter, dir);
                if (safeBend.sqrMagnitude > 1e-4f)
                {
                    bendDir = safeBend.normalized;
                    targetElbowPos = circleCenter + bendDir * (l1 * sinA);
                }
            }

            // Step 1: Aim upper arm (shoulder -> elbow) cleanly toward targetElbowPos
            Vector3 curUpper = (ePos - sPos).normalized;
            Vector3 desUpper = (targetElbowPos - sPos).normalized;
            Quaternion ikShoulderRot = Quaternion.FromToRotation(curUpper, desUpper) * shoulder.rotation;
            shoulder.rotation = Quaternion.Slerp(shoulder.rotation, ikShoulderRot, _twoHandIkWeight);

            // Step 2: Aim forearm (elbow -> hand/ShieldPivot) directly onto wooden weapon haft gripTargetWS
            Vector3 updatedEPos = elbow.position;
            Vector3 curFore = (hand.position - updatedEPos).normalized;
            Vector3 desFore = (gripTargetWS - updatedEPos).normalized;
            if (curFore.sqrMagnitude > 1e-5f && desFore.sqrMagnitude > 1e-5f)
            {
                Quaternion ikElbowRot = Quaternion.FromToRotation(curFore, desFore) * elbow.rotation;
                elbow.rotation = Quaternion.Slerp(elbow.rotation, ikElbowRot, _twoHandIkWeight);
            }
        }

        private bool PushPointOutsideTorso(Vector3 localPos, float extraPad, float sideSign, out Vector3 pushedLocal)
        {
            pushedLocal = localPos;
            if (localPos.y < -0.36f * _torsoHeight || localPos.y > 0.44f * _torsoHeight)
                return false;

            float rx = _torsoHalfW + extraPad;
            float rz = _torsoHalfD + extraPad;
            if (rx <= 0.01f || rz <= 0.01f)
                return false;

            float nx = localPos.x / rx;
            float nz = localPos.z / rz;
            if (nx * nx + nz * nz >= 1f)
                return false;

            float dirX = Mathf.Abs(nx) > 0.12f ? nx : sideSign * 0.45f;
            float dirZ = nz > 0.05f ? nz : Mathf.Max(0.35f, 0.55f - Mathf.Abs(dirX) * 0.25f);
            float mag = Mathf.Sqrt(dirX * dirX + dirZ * dirZ);
            if (mag < 0.001f)
            {
                dirX = sideSign;
                dirZ = 0.5f;
                mag = Mathf.Sqrt(dirX * dirX + dirZ * dirZ);
            }

            pushedLocal = new Vector3((dirX / mag) * rx * 1.04f, localPos.y, (dirZ / mag) * rz * 1.04f);
            return true;
        }

        private void EnforceArmTorsoClearance(GladiatorWeaponType wType, bool isTwoHandedGrip)
        {
            if (visuals == null || visuals.Torso == null)
                return;

            Transform torso = visuals.Torso;

            // Step A: Keep right (and 1H left) elbow outside torso envelope
            EnforceElbowClearance(torso, visuals.RightArmPivot, visuals.RightElbowPivot, 0.085f * _limbThickness, 1f);
            if (!isTwoHandedGrip)
                EnforceElbowClearance(torso, visuals.LeftArmPivot, visuals.LeftElbowPivot, 0.085f * _limbThickness, -1f);

            // Step B: For 2H weapons, keep right hand and left-hand shaft grip point cleanly in front of chest
            if (isTwoHandedGrip && TryGetTwoHandGripLocalY(wType, out float gripY)
                && visuals.RightArmPivot != null && visuals.SwordPivot != null)
            {
                Vector3 gripWS = visuals.SwordPivot.TransformPoint(new Vector3(0f, gripY, 0f));
                Vector3 gripLS = torso.InverseTransformPoint(gripWS);
                Vector3 handWS = visuals.SwordPivot.position;
                Vector3 handLS = torso.InverseTransformPoint(handWS);

                bool pushed = false;
                Vector3 fromWS = gripWS;
                Vector3 toWS = gripWS;
                if (PushPointOutsideTorso(gripLS, 0.095f * _limbThickness, -0.55f, out Vector3 pushedGripLS))
                {
                    toWS = torso.TransformPoint(pushedGripLS);
                    pushed = true;
                }
                else if (PushPointOutsideTorso(handLS, 0.080f * _limbThickness, 1f, out Vector3 pushedHandLS))
                {
                    fromWS = handWS;
                    toWS = torso.TransformPoint(pushedHandLS);
                    pushed = true;
                }

                if (pushed)
                {
                    Vector3 cur = fromWS - visuals.RightArmPivot.position;
                    Vector3 des = toWS - visuals.RightArmPivot.position;
                    if (cur.sqrMagnitude > 0.002f && des.sqrMagnitude > 0.002f)
                        visuals.RightArmPivot.rotation = Quaternion.FromToRotation(cur.normalized, des.normalized) * visuals.RightArmPivot.rotation;
                }
            }
            else if (!isTwoHandedGrip)
            {
                // Step C: For 1H weapons, prevent resting/mocap forearm swings from tucking hands inside ribs
                EnforceElbowClearance(torso, visuals.RightElbowPivot, visuals.SwordPivot, 0.070f * _limbThickness, 1f);
                if (_blockBlend <= 0.05f)
                    EnforceElbowClearance(torso, visuals.LeftElbowPivot, visuals.ShieldPivot, 0.070f * _limbThickness, -1f);
            }
        }

        private void EnforceElbowClearance(Transform torso, Transform joint, Transform childPoint, float extraPad, float sideSign)
        {
            if (joint == null || childPoint == null)
                return;

            Vector3 childLS = torso.InverseTransformPoint(childPoint.position);
            if (!PushPointOutsideTorso(childLS, extraPad, sideSign, out Vector3 pushedLS))
                return;

            Vector3 jointWS = joint.position;
            Vector3 cur = childPoint.position - jointWS;
            Vector3 des = torso.TransformPoint(pushedLS) - jointWS;
            if (cur.sqrMagnitude > 0.001f && des.sqrMagnitude > 0.001f)
                joint.rotation = Quaternion.FromToRotation(cur.normalized, des.normalized) * joint.rotation;
        }

        private void UpdateHeadAndFace(float dt, float idleTime, bool isVictoryCheer, bool isAttackingPose, float recoilPitch, float fleshHitPulse)
        {
            Vector3 targetHeadEuler = Vector3.zero;

            if (isVictoryCheer)
            {
                targetHeadEuler = new Vector3(-20f, Mathf.Sin(Time.time * 2.6f) * 16f, Mathf.Cos(Time.time * 5.2f) * 6f);
            }
            else if (fleshHitPulse > 0.05f)
            {
                // Violent head whiplash snapping back/sideways away from the slash!
                float hp = Mathf.Clamp(fleshHitPulse, 0f, 1.45f);
                targetHeadEuler = new Vector3(-26f * hp, -36f * _impactSlashSide * hp, 20f * _impactSlashSide * hp);
            }
            else if (combat != null && combat.IsStaggered)
            {
                float st = Mathf.Sin(combat.StaggerNormalized * Mathf.PI);
                targetHeadEuler = new Vector3(-16f * st, Mathf.Sin(Time.time * 18f) * 26f * st, Mathf.Cos(Time.time * 15f) * 14f * st);
            }
            else if (ArenaGameLoop.Instance != null && ArenaGameLoop.Instance.State == RunState.Title)
            {
                // On the Title showcase, look happily toward the camera instead of craning toward background rivals!
                targetHeadEuler = new Vector3(Mathf.Sin(idleTime * 2.2f) * 2.5f, Mathf.Sin(idleTime * 1.15f) * 6f, 0f);
            }
            else
            {
                // Counter-rotate against torso yaw so gladiator's gaze stays sharply locked on their opponent!
                float desiredWorldLookYaw = 0f;
                float desiredLookPitch = 0f;
                Transform lookTarget = FindLookAtTarget();
                if (lookTarget != null)
                {
                    Vector3 toTarget = lookTarget.position - transform.position;
                    Vector3 localToTarget = transform.InverseTransformDirection(toTarget);
                    desiredWorldLookYaw = Mathf.Atan2(localToTarget.x, Mathf.Max(0.2f, localToTarget.z)) * Mathf.Rad2Deg;
                    desiredWorldLookYaw = Mathf.Clamp(desiredWorldLookYaw, -50f, 50f);
                    desiredLookPitch = Mathf.Clamp(-toTarget.y * 4f, -12f, 12f);
                }
                else
                {
                    desiredWorldLookYaw = Mathf.Sin(idleTime * 1.15f) * 10f;
                }

                float headYaw = Mathf.Clamp(desiredWorldLookYaw - _curTorsoEuler.y * 0.72f, -48f, 48f);
                float headPitch = desiredLookPitch - recoilPitch * 0.55f - _curTorsoEuler.x * 0.28f + (isAttackingPose ? 5f : Mathf.Sin(idleTime * 2.9f + 0.6f) * 2.5f);
                targetHeadEuler = new Vector3(Mathf.Clamp(headPitch, -28f, 24f), headYaw, -_curTorsoEuler.z * 0.55f);
            }

            float headStiff = fleshHitPulse > 0.05f ? 420f : 200f;
            float headDamp = fleshHitPulse > 0.05f ? 22f : 20f;
            _curHeadEuler = _springHead.StepAngle(targetHeadEuler, headStiff, headDamp, dt);
            if (visuals.Head != null)
                visuals.Head.localRotation = Quaternion.Euler(_curHeadEuler);

            // Eye Blinking, Pain Wince Squeeze & Shock Widening
            if (_shockExprTimer > 0f)
                _shockExprTimer = Mathf.Max(0f, _shockExprTimer - dt);
            if (_winceExprTimer > 0f)
                _winceExprTimer = Mathf.Max(0f, _winceExprTimer - dt);

            _blinkCooldown -= dt;
            if (_blinkCooldown <= 0f)
            {
                _blinkTimer = 0.10f;
                _blinkCooldown = UnityEngine.Random.Range(2.4f, 4.8f);
                BlinkCount++;
            }

            float eyeScaleY = 1f;
            float eyeScaleX = 1f;
            if (_winceExprTimer > 0f)
            {
                // Tight cartoon pain wince squeeze!
                eyeScaleY = 0.22f;
                eyeScaleX = 1.24f;
            }
            else if (_blinkTimer > 0f)
            {
                _blinkTimer = Mathf.Max(0f, _blinkTimer - dt);
                float b = Mathf.Sin((_blinkTimer / 0.10f) * Mathf.PI);
                eyeScaleY = Mathf.Lerp(1f, 0.12f, b);
                eyeScaleX = Mathf.Lerp(1f, 1.15f, b);
            }
            else if (_shockExprTimer > 0f)
            {
                eyeScaleY = 1.28f;
                eyeScaleX = 1.22f;
            }

            if (visuals.EyeLeft != null && _baseEyeLScale.sqrMagnitude > 0.00001f)
                visuals.EyeLeft.localScale = new Vector3(_baseEyeLScale.x * eyeScaleX, _baseEyeLScale.y * eyeScaleY, _baseEyeLScale.z);
            if (visuals.EyeRight != null && _baseEyeRScale.sqrMagnitude > 0.00001f)
                visuals.EyeRight.localScale = new Vector3(_baseEyeRScale.x * eyeScaleX, _baseEyeRScale.y * eyeScaleY, _baseEyeRScale.z);

            // Reactive Eyebrows: fierce V-furrow when attacking/raging, lifted shock when hit!
            bool fierce = isAttackingPose || (combat != null && (combat.IsRageActive || combat.IsBlocking));
            bool shocked = _shockExprTimer > 0f || (combat != null && combat.IsStaggered);
            float browYOffset = shocked ? 0.022f : (fierce ? -0.014f : 0f);
            float browTiltAdd = shocked ? 14f : (fierce ? -13f : 0f);

            if (visuals.BrowLeft != null)
            {
                visuals.BrowLeft.localPosition = _baseBrowLPos + new Vector3(0f, browYOffset, 0f);
                visuals.BrowLeft.localRotation = Quaternion.Euler(_baseBrowLEuler.x, _baseBrowLEuler.y, _baseBrowLEuler.z + browTiltAdd);
            }
            if (visuals.BrowRight != null)
            {
                visuals.BrowRight.localPosition = _baseBrowRPos + new Vector3(0f, browYOffset, 0f);
                visuals.BrowRight.localRotation = Quaternion.Euler(_baseBrowREuler.x, _baseBrowREuler.y, _baseBrowREuler.z - browTiltAdd);
            }
        }

        private void UpdateSecondaryClothAndPlume(float dt, float idleTime, float speedN, float deltaYaw, float specialSpinYaw, float sinGait)
        {
            float windWave = Mathf.Sin(idleTime * 3.4f) * 11.5f + Mathf.Cos(idleTime * 6.1f) * 4.8f;
            float spinBoost = specialSpinYaw > 1f ? 34f : 0f;
            float attackSurge = IsAttackingMotion ? 16f : 0f;

            // Helmet Plume / Headband Ribbons
            float targetPlumeYaw = Mathf.Clamp(-deltaYaw * 3.4f + Mathf.Sin(idleTime * 2.7f) * 10f, -34f, 34f);
            float targetPlumePitch = Mathf.Clamp(-speedN * 26f - spinBoost * 0.55f - attackSurge * 0.45f + Mathf.Cos(idleTime * 2.4f) * 6.5f, -38f, 16f);
            float plumeDamp = 1f - Mathf.Exp(-plumeLagRate * dt);
            _plumeYawOffset = Mathf.Lerp(_plumeYawOffset, targetPlumeYaw, plumeDamp);
            _plumePitchOffset = Mathf.Lerp(_plumePitchOffset, targetPlumePitch, plumeDamp);

            if (visuals.Plume != null && visuals.IsPlumeAttached)
                visuals.Plume.localRotation = Quaternion.Euler(_plumePitchOffset, _plumeYawOffset, 0f);

            // Flowing Half-Cape (Marcus, Bora Bear-Fur Cape, Sera & Vex!)
            float targetCapePitch = Mathf.Clamp(10f + speedN * 42f + spinBoost * 0.85f + (_dodgeAnimTimer > 0f ? 32f : 0f) + attackSurge + windWave, -4f, 62f);
            float targetCapeRoll = Mathf.Clamp(-deltaYaw * 2.2f - _curTorsoEuler.y * 0.34f + Mathf.Sin(idleTime * 2.7f) * 5.5f, -26f, 26f);
            float capeDamp = 1f - Mathf.Exp(-9.5f * dt);
            _capePitchOffset = Mathf.Lerp(_capePitchOffset, targetCapePitch, capeDamp);
            _capeRollOffset = Mathf.Lerp(_capeRollOffset, targetCapeRoll, capeDamp);

            if (visuals.CapePivot != null)
                visuals.CapePivot.localRotation = _baseCapeLocalRot * Quaternion.Euler(_capePitchOffset, 0f, _capeRollOffset);

            // Front Loincloth flap on strides & breeze!
            float targetLoinPitch = -Mathf.Abs(sinGait) * 28f * _gaitBlend - Mathf.Abs(windWave) * 0.65f;
            _loinClothPitchOffset = Mathf.Lerp(_loinClothPitchOffset, targetLoinPitch, 1f - Mathf.Exp(-14f * dt));
            if (visuals.LoinClothPivot != null)
                visuals.LoinClothPivot.localRotation = _baseLoinClothLocalRot * Quaternion.Euler(_loinClothPitchOffset, 0f, 0f);

            // Fluttering Scarf Tails (Lina, Koda, Kenji, Ronan)
            if (visuals.ScarfPivot != null)
            {
                float targetScarf = Mathf.Clamp(12f + speedN * 46f + spinBoost * 0.75f + attackSurge * 0.75f + (_selectEmoteTimer > 0f ? 28f : 0f) + windWave * 1.15f, -6f, 66f);
                _scarfPitchOffset = Mathf.Lerp(_scarfPitchOffset, targetScarf, 1f - Mathf.Exp(-11f * dt));
                float scarfRoll = Mathf.Clamp(-deltaYaw * 2.4f - _curTorsoEuler.y * 0.30f + Mathf.Cos(idleTime * 3.2f) * 5f, -26f, 26f);
                visuals.ScarfPivot.localRotation = _baseScarfLocalRot * Quaternion.Euler(_scarfPitchOffset, 0f, scarfRoll);
            }

            // Bouncy Twin Pigtails (Lina)
            if (visuals.TwinTailLeft != null || visuals.TwinTailRight != null)
            {
                float flapTarget = Mathf.Clamp(4f + Mathf.Abs(sinGait) * 26f * _gaitBlend + spinBoost * 0.85f + attackSurge * 0.6f + (_selectEmoteTimer > 0f ? 26f : 0f) + windWave * 0.9f, -4f, 54f);
                _twinTailFlapOffset = Mathf.Lerp(_twinTailFlapOffset, flapTarget, 1f - Mathf.Exp(-12.5f * dt));
                float yawDrag = Mathf.Clamp(-deltaYaw * 1.8f - _curTorsoEuler.y * 0.25f, -28f, 28f);
                if (visuals.TwinTailLeft != null)
                    visuals.TwinTailLeft.localRotation = _baseTwinTailLLocalRot * Quaternion.Euler(_twinTailFlapOffset * 0.55f, yawDrag, -_twinTailFlapOffset);
                if (visuals.TwinTailRight != null)
                    visuals.TwinTailRight.localRotation = _baseTwinTailRLocalRot * Quaternion.Euler(_twinTailFlapOffset * 0.55f, yawDrag, _twinTailFlapOffset);
            }

            // Heavy Beard Bounce on breathing, turns, heavy swings & footsteps (Bora & Bram)
            if (visuals.BeardPivot != null)
            {
                float targetBeard = Mathf.Clamp(Mathf.Sin(idleTime * 3.1f) * 4.5f + Mathf.Abs(sinGait) * 14f * _gaitBlend + (IsAttackingMotion ? 14f : 0f) + (_curCrouchY < -0.05f ? 12f : 0f), -8f, 24f);
                _beardBounceOffset = Mathf.Lerp(_beardBounceOffset, targetBeard, 1f - Mathf.Exp(-12f * dt));
                visuals.BeardPivot.localRotation = _baseBeardLocalRot * Quaternion.Euler(-_beardBounceOffset, Mathf.Clamp(-deltaYaw * 0.9f, -16f, 16f), 0f);
            }
        }

        private void CaptureFollowThrough(AttackPoseTargets pose)
        {
            _lastFollowThroughPose = pose;
            _hasFollowThroughPose = true;
        }

        private static AttackPoseTargets MakePose(
            Vector3 torso,
            Vector3 rightArm, float rightElbow, Vector3 swordWrist,
            Vector3 leftArm, float leftElbow,
            float lungeBias, float crouchDelta,
            float rootPitch = 0f, float rootRoll = 0f,
            float rightThrustZ = 0f, float leftThrustZ = 0f,
            Vector3 shieldWrist = default)
        {
            float leftHip;
            float rightHip;
            float leftKnee;
            float rightKnee;
            float hipYaw;

            if (lungeBias > 0.05f)
            {
                leftHip = -26f * lungeBias;
                rightHip = 20f * lungeBias;
                leftKnee = 24f + 24f * lungeBias;
                rightKnee = 14f;
                hipYaw = 14f * lungeBias;
            }
            else if (lungeBias < -0.05f)
            {
                float b = -lungeBias;
                rightHip = -26f * b;
                leftHip = 20f * b;
                rightKnee = 24f + 24f * b;
                leftKnee = 14f;
                hipYaw = -14f * b;
            }
            else
            {
                float sq = Mathf.Max(0f, -crouchDelta) * 280f;
                leftHip = -14f;
                rightHip = -14f;
                leftKnee = Mathf.Clamp(22f + sq, 8f, 76f);
                rightKnee = Mathf.Clamp(22f + sq, 8f, 76f);
                hipYaw = 0f;
            }

            return new AttackPoseTargets
            {
                Torso = torso,
                RightArm = rightArm,
                LeftArm = leftArm,
                RightElbow = rightElbow,
                LeftElbow = leftElbow,
                SwordWrist = swordWrist,
                ShieldWrist = shieldWrist,
                RightThrustZ = rightThrustZ,
                LeftThrustZ = leftThrustZ,
                LeftHipPitch = leftHip,
                RightHipPitch = rightHip,
                LeftKnee = leftKnee,
                RightKnee = rightKnee,
                HipYaw = hipYaw,
                CrouchDelta = crouchDelta,
                RootPitch = rootPitch,
                RootRoll = rootRoll
            };
        }

        private static AttackPoseTargets BlendAttackPose(AttackPoseTargets a, AttackPoseTargets b, float t, bool wristWhip)
        {
            float wristT = wristWhip ? Mathf.Clamp01(t * t * 1.15f) : t;
            // Use direct Vector3.Lerp during active swing (wristWhip) so wide authored sweeps never wrap backward over +-180deg;
            // keep LerpAngle on windup/recovery transitions from arbitrary idle/gait states.
            Vector3 torso = wristWhip ? Vector3.Lerp(a.Torso, b.Torso, t) : LerpEuler(a.Torso, b.Torso, t);
            Vector3 rArm = wristWhip ? Vector3.Lerp(a.RightArm, b.RightArm, t) : LerpEuler(a.RightArm, b.RightArm, t);
            Vector3 lArm = wristWhip ? Vector3.Lerp(a.LeftArm, b.LeftArm, t) : LerpEuler(a.LeftArm, b.LeftArm, t);
            Vector3 sWrist = new Vector3(
                Mathf.Lerp(a.SwordWrist.x, b.SwordWrist.x, wristT),
                Mathf.LerpAngle(a.SwordWrist.y, b.SwordWrist.y, t),
                Mathf.Lerp(a.SwordWrist.z, b.SwordWrist.z, t));
            Vector3 shWrist = new Vector3(
                Mathf.Lerp(a.ShieldWrist.x, b.ShieldWrist.x, wristT),
                Mathf.LerpAngle(a.ShieldWrist.y, b.ShieldWrist.y, t),
                Mathf.Lerp(a.ShieldWrist.z, b.ShieldWrist.z, t));

            return new AttackPoseTargets
            {
                Torso = torso,
                RightArm = rArm,
                LeftArm = lArm,
                RightElbow = Mathf.Lerp(a.RightElbow, b.RightElbow, t),
                LeftElbow = Mathf.Lerp(a.LeftElbow, b.LeftElbow, t),
                SwordWrist = sWrist,
                ShieldWrist = shWrist,
                RightThrustZ = Mathf.Lerp(a.RightThrustZ, b.RightThrustZ, t),
                LeftThrustZ = Mathf.Lerp(a.LeftThrustZ, b.LeftThrustZ, t),
                LeftHipPitch = Mathf.Lerp(a.LeftHipPitch, b.LeftHipPitch, t),
                RightHipPitch = Mathf.Lerp(a.RightHipPitch, b.RightHipPitch, t),
                LeftKnee = Mathf.Lerp(a.LeftKnee, b.LeftKnee, t),
                RightKnee = Mathf.Lerp(a.RightKnee, b.RightKnee, t),
                HipYaw = Mathf.Lerp(a.HipYaw, b.HipYaw, t),
                CrouchDelta = Mathf.Lerp(a.CrouchDelta, b.CrouchDelta, t),
                RootPitch = Mathf.Lerp(a.RootPitch, b.RootPitch, t),
                RootRoll = Mathf.Lerp(a.RootRoll, b.RootRoll, t)
            };
        }

        private static void ApplyAttackPoseTargets(
            AttackPoseTargets p,
            out Vector3 torso,
            out Vector3 rightArm,
            out Vector3 leftArm,
            out float rightElbow,
            out float leftElbow,
            out Vector3 swordWrist,
            out Vector3 shieldWrist,
            out float rightThrustZ,
            out float leftThrustZ,
            ref float leftHip,
            ref float rightHip,
            ref float leftKnee,
            ref float rightKnee,
            out float hipYawL,
            out float hipYawR,
            ref float crouchY,
            out float rootPitch,
            out float rootRoll)
        {
            torso = p.Torso;
            rightArm = p.RightArm;
            leftArm = p.LeftArm;
            rightElbow = p.RightElbow;
            leftElbow = p.LeftElbow;
            swordWrist = p.SwordWrist;
            shieldWrist = p.ShieldWrist;
            rightThrustZ = p.RightThrustZ;
            leftThrustZ = p.LeftThrustZ;
            leftHip = p.LeftHipPitch;
            rightHip = p.RightHipPitch;
            leftKnee = p.LeftKnee;
            rightKnee = p.RightKnee;
            hipYawL = p.HipYaw;
            hipYawR = p.HipYaw;
            crouchY += p.CrouchDelta;
            rootPitch = p.RootPitch;
            rootRoll = p.RootRoll;
        }

        private static void BuildWeaponSwingPair(GladiatorWeaponType wType, int variant, out AttackPoseTargets w, out AttackPoseTargets s)
        {
            // Exact physical blade-edge & striking-face alignment per weapon mesh (GladiatorRigBuilder + LowPolyMeshLibrary):
            // - SwordPivot base Euler = (68, 0, 0), applied as: base * Euler(wrist.x, 0, wrist.z) * Euler(0, wrist.y, 0).
            // - Total shaft pitch Phi = RightArm.x + RightElbow + 68 + SwordWrist.x (Phi=90 => horizontal forward chest-height!).
            // - Double-edge (+-X_local): SwordShield, DualBlades, GreatAxe, TridentSpear => wrist.y=0 horizontal, +90 vertical, +45 HR->LL / LL->HR.
            // - Hammer face (+-Z_local): WarHammer => wrist.y=0 vertical/uppercut, -90 horizontal, +45 HL->LR.
            // - Single curved outer edge (+Z_local ONLY): CurvedSabre => wrist.y=0 downward, -90 R->L, -45 HR->LL, +135 LL->HR rising!
            switch (wType)
            {
                case GladiatorWeaponType.SwordShield:
                    switch (variant)
                    {
                        case 1: // Shield-feint horizontal backhand slash (Left -> Right, world-level chest sweep, edge wrist.y=0)
                            w = MakePose(new Vector3(6f, -46f, 5f), new Vector3(-34f, -68f, 8f), -16f, new Vector3(54f, 0f, 0f),
                                         new Vector3(-36f, 54f, -14f), -52f, -0.65f, -0.05f, -2f, -4f);
                            s = MakePose(new Vector3(10f, 50f, -6f), new Vector3(-36f, 74f, -8f), -6f, new Vector3(44f, 0f, 0f),
                                         new Vector3(14f, -32f, 32f), -22f, -1.05f, -0.04f, 7f, 6f);
                            return;
                        case 2: // Coiled Roman gladius heart-thrust (straight forward stab, Phi=90!)
                            w = MakePose(new Vector3(4f, 44f, 0f), new Vector3(-20f, 22f, -6f), -78f, new Vector3(44f, 0f, 0f),
                                         new Vector3(-38f, 52f, -16f), -54f, 0.55f, -0.06f, -4f, 0f, -0.34f);
                            s = MakePose(new Vector3(16f, -34f, 0f), new Vector3(-18f, -6f, 4f), -5f, new Vector3(45f, 0f, 0f),
                                         new Vector3(16f, -28f, 34f), -20f, 1.25f, -0.08f, 14f, -3f, 0.54f);
                            return;
                        case 3: // Heavy: Buckler-vault vertical overhead gladius split (edge wrist.y=+90 vertical!)
                            w = MakePose(new Vector3(-14f, 18f, 0f), new Vector3(-112f, 14f, -8f), -32f, new Vector3(2f, 90f, 0f),
                                         new Vector3(-52f, 38f, 8f), -42f, 0.0f, -0.06f, -6f, 0f);
                            s = MakePose(new Vector3(22f, -24f, 4f), new Vector3(28f, -20f, 8f), -6f, new Vector3(56f, 90f, 0f),
                                         new Vector3(14f, -30f, 34f), -18f, 1.0f, -0.09f, 12f, 5f);
                            return;
                        default: // 0: Diagonal forehand slash (High-Right -> Low-Left, edge wrist.y=+45!)
                            w = MakePose(new Vector3(-6f, 42f, -4f), new Vector3(-86f, 48f, -10f), -34f, new Vector3(20f, 45f, 0f),
                                         new Vector3(-34f, 46f, -12f), -46f, 0.6f, -0.045f, -3f, 3f);
                            s = MakePose(new Vector3(14f, -48f, 6f), new Vector3(24f, -54f, 10f), -6f, new Vector3(56f, 45f, 0f),
                                         new Vector3(16f, -36f, 32f), -22f, 1.05f, -0.055f, 9f, -5f);
                            return;
                    }

                case GladiatorWeaponType.WarClub:
                    switch (variant)
                    {
                        case 1: // Brutal two-handed rising uppercut smash
                            w = MakePose(new Vector3(18f, 24f, -4f), new Vector3(32f, 18f, -8f), -16f, new Vector3(54f, 0f, 0f),
                                         new Vector3(22f, 34f, -10f), -28f, 0.5f, -0.10f, 8f, 4f);
                            s = MakePose(new Vector3(-14f, -24f, 4f), new Vector3(-96f, -18f, 8f), -10f, new Vector3(14f, 0f, 0f),
                                         new Vector3(-90f, 18f, -8f), -12f, 0.95f, 0.02f, -10f, -5f);
                            return;
                        case 2: // Heavy two-handed diagonal bone-crusher (High-Left -> Low-Right)
                            w = MakePose(new Vector3(-12f, -40f, 5f), new Vector3(-86f, -42f, 10f), -32f, new Vector3(18f, 0f, 0f),
                                         new Vector3(-74f, 26f, -8f), -42f, -0.65f, -0.045f, -4f, -5f);
                            s = MakePose(new Vector3(20f, 46f, -7f), new Vector3(26f, 48f, -10f), -6f, new Vector3(56f, 0f, 0f),
                                         new Vector3(16f, -16f, 18f), -14f, -1.05f, -0.09f, 12f, 6f);
                            return;
                        case 3: // Heavy: Two-handed vertical overhead execution slam
                            w = MakePose(new Vector3(-18f, 12f, 0f), new Vector3(-114f, 10f, -8f), -30f, new Vector3(4f, 0f, 0f),
                                         new Vector3(-108f, 22f, 6f), -32f, 0.0f, -0.05f, -9f, 0f);
                            s = MakePose(new Vector3(26f, -14f, 0f), new Vector3(32f, -14f, 8f), -6f, new Vector3(60f, 0f, 0f),
                                         new Vector3(24f, 18f, -10f), -10f, 0.0f, -0.12f, 15f, 0f);
                            return;
                        default: // 0: Crushing two-handed horizontal battering sweep (Right -> Left)
                            w = MakePose(new Vector3(10f, 54f, -6f), new Vector3(-36f, 72f, -8f), -14f, new Vector3(50f, 0f, 0f),
                                         new Vector3(-44f, 66f, -20f), -42f, 0.65f, -0.06f, 2f, 6f);
                            s = MakePose(new Vector3(14f, -56f, 7f), new Vector3(-42f, -74f, 8f), -6f, new Vector3(44f, 0f, 0f),
                                         new Vector3(-40f, -46f, 24f), -14f, 1.1f, -0.07f, 10f, -7f);
                            return;
                    }

                case GladiatorWeaponType.DualBlades:
                    switch (variant)
                    {
                        case 1: // Left agile horizontal reverse slash (Left -> Right, ShieldWrist.y=0, world-level chest sweep!)
                            w = MakePose(new Vector3(8f, -44f, 5f), new Vector3(16f, 28f, -24f), -26f, new Vector3(0f, 0f, 0f),
                                         new Vector3(-36f, -68f, 8f), -18f, -0.8f, -0.055f, 2f, -4f, 0f, 0f, new Vector3(58f, 0f, 0f));
                            s = MakePose(new Vector3(12f, 48f, -6f), new Vector3(26f, 36f, -36f), -16f, new Vector3(12f, 0f, 0f),
                                         new Vector3(-38f, 72f, -8f), -6f, -1.05f, -0.05f, 8f, 5f, 0f, 0f, new Vector3(48f, 0f, 0f));
                            return;
                        case 2: // Panther twin X-scissor horizontal dual-cut (both edges horizontal wrist.y=0, world-level!)
                            w = MakePose(new Vector3(10f, 0f, 0f), new Vector3(-40f, 70f, -8f), -18f, new Vector3(56f, 0f, 0f),
                                         new Vector3(-40f, -70f, 8f), -18f, 0.0f, -0.095f, 4f, 0f, 0f, 0f, new Vector3(60f, 0f, 0f));
                            s = MakePose(new Vector3(16f, 0f, 0f), new Vector3(-44f, -58f, 10f), -6f, new Vector3(46f, 0f, 0f),
                                         new Vector3(-44f, 58f, -10f), -6f, 0.0f, -0.05f, 12f, 0f, 0.14f, 0.14f, new Vector3(50f, 0f, 0f));
                            return;
                        case 3: // Heavy: Assassin overhead dual-fang vertical cleave (both blades wrist.y=+90 vertical!)
                            w = MakePose(new Vector3(-14f, 8f, 0f), new Vector3(-112f, 14f, -10f), -34f, new Vector3(4f, 90f, 0f),
                                         new Vector3(-112f, -14f, 10f), -34f, 0.0f, -0.05f, -7f, 0f, 0f, 0f, new Vector3(8f, 90f, 0f));
                            s = MakePose(new Vector3(22f, -8f, 0f), new Vector3(28f, -20f, 10f), -6f, new Vector3(56f, 90f, 0f),
                                         new Vector3(28f, 20f, -10f), -6f, 0.0f, -0.11f, 14f, 0f, 0f, 0f, new Vector3(60f, 90f, 0f));
                            return;
                        default: // 0: Nimble right diagonal cross-slash (High-Right -> Low-Left, edge wrist.y=+45!)
                            w = MakePose(new Vector3(6f, 44f, -4f), new Vector3(-86f, 50f, -10f), -36f, new Vector3(22f, 45f, 0f),
                                         new Vector3(-30f, -40f, 24f), -58f, 0.8f, -0.055f, 2f, 4f);
                            s = MakePose(new Vector3(12f, -48f, 6f), new Vector3(22f, -56f, 10f), -6f, new Vector3(56f, 45f, 0f),
                                         new Vector3(22f, -34f, 36f), -18f, 1.05f, -0.05f, 9f, -5f);
                            return;
                    }

                case GladiatorWeaponType.GreatAxe:
                    switch (variant)
                    {
                        case 1: // Two-handed diagonal rising uppercut cleave (Low-Left -> High-Right, edge wrist.y=+45!)
                            w = MakePose(new Vector3(16f, -44f, 8f), new Vector3(30f, -50f, 10f), -18f, new Vector3(52f, 45f, 0f),
                                         new Vector3(14f, 36f, -16f), -44f, -0.65f, -0.09f, 6f, -6f);
                            s = MakePose(new Vector3(-12f, 48f, -8f), new Vector3(-96f, 50f, -10f), -10f, new Vector3(18f, 45f, 0f),
                                         new Vector3(-84f, 26f, -8f), -12f, -1.0f, 0.02f, -9f, 6f);
                            return;
                        case 2: // Two-handed horizontal backhand sweep (Left -> Right, world-level chest sweep, blade edge wrist.y=0!)
                            w = MakePose(new Vector3(8f, -52f, 5f), new Vector3(-34f, -72f, 8f), -14f, new Vector3(52f, 0f, 0f),
                                         new Vector3(-40f, -44f, 24f), -44f, -0.65f, -0.055f, 2f, -6f);
                            s = MakePose(new Vector3(12f, 54f, -6f), new Vector3(-38f, 74f, -8f), -6f, new Vector3(44f, 0f, 0f),
                                         new Vector3(-46f, 62f, -18f), -18f, -1.1f, -0.05f, 9f, 7f);
                            return;
                        case 3: // Heavy 1: Two-handed colossal Right -> Left horizontal cleave (blade flat wrist.y=0, both hands locked!)
                            w = MakePose(new Vector3(8f, 68f, -7f), new Vector3(-42f, -34f, 4f), -20f, new Vector3(60f, 0f, 34f),
                                         new Vector3(-44f, 28f, 4f), -24f, 0.85f, -0.075f, -2f, 7f);
                            s = MakePose(new Vector3(14f, -68f, 8f), new Vector3(-40f, -46f, 6f), -20f, new Vector3(56f, 0f, 34f),
                                         new Vector3(-42f, -26f, 18f), -20f, 1.30f, -0.075f, 11f, -8f);
                            return;
                        case 4: // Heavy 2: Two-handed colossal Left -> Right horizontal reverse cleave (blade flat wrist.y=0, both hands locked!)
                            w = MakePose(new Vector3(8f, -68f, 7f), new Vector3(-40f, -46f, 6f), -20f, new Vector3(58f, 0f, 34f),
                                         new Vector3(-42f, -26f, 18f), -22f, -0.85f, -0.075f, -2f, -7f);
                            s = MakePose(new Vector3(14f, 68f, -8f), new Vector3(-42f, -34f, 4f), -20f, new Vector3(58f, 0f, 34f),
                                         new Vector3(-44f, 28f, 4f), -24f, -1.30f, -0.075f, 11f, 8f);
                            return;
                        case 5: // Heavy 3: Two-handed Top -> Bottom vertical overhead guillotine cleave (blade vertical wrist.y=+90, both hands locked!)
                            w = MakePose(new Vector3(-16f, 6f, 0f), new Vector3(-52f, -55f, -10f), -20f, new Vector3(-60f, 90f, 60f),
                                         new Vector3(-56f, 24f, -12f), -24f, 0.0f, -0.045f, -8f, 0f);
                            s = MakePose(new Vector3(28f, -8f, 0f), new Vector3(-12f, -55f, 5f), -14f, new Vector3(6f, 90f, 60f),
                                         new Vector3(-16f, 22f, 6f), -16f, 0.0f, -0.110f, 15f, 0f);
                            return;
                        default: // 0: Two-handed horizontal right-to-left cleave (world-level chest height, blade edge wrist.y=0!)
                            w = MakePose(new Vector3(6f, 52f, -5f), new Vector3(-34f, 72f, -8f), -14f, new Vector3(52f, 0f, 0f),
                                         new Vector3(-46f, 66f, -18f), -42f, 0.65f, -0.055f, 0f, 5f);
                            s = MakePose(new Vector3(12f, -54f, 6f), new Vector3(-38f, -74f, 8f), -6f, new Vector3(44f, 0f, 0f),
                                         new Vector3(-40f, -46f, 26f), -16f, 1.15f, -0.055f, 9f, -6f);
                            return;
                    }

                case GladiatorWeaponType.WarHammer:
                    switch (variant)
                    {
                        case 1: // Two-handed rising earth-lifter maul uppercut (iron hammer face wrist.y=0 straight up!)
                            w = MakePose(new Vector3(20f, 24f, -4f), new Vector3(34f, 18f, -8f), -16f, new Vector3(56f, 0f, 0f),
                                         new Vector3(24f, 34f, -10f), -28f, 0.5f, -0.11f, 8f, 4f);
                            s = MakePose(new Vector3(-16f, -24f, 4f), new Vector3(-98f, -18f, 8f), -10f, new Vector3(14f, 0f, 0f),
                                         new Vector3(-92f, 18f, -8f), -12f, 0.95f, 0.02f, -10f, -5f);
                            return;
                        case 2: // Two-handed diagonal battering crush (High-Left -> Low-Right, iron face wrist.y=+45!)
                            w = MakePose(new Vector3(-12f, -40f, 5f), new Vector3(-88f, -44f, 10f), -32f, new Vector3(18f, 45f, 0f),
                                         new Vector3(-76f, 26f, -8f), -42f, -0.65f, -0.045f, -4f, -5f);
                            s = MakePose(new Vector3(20f, 46f, -7f), new Vector3(26f, 48f, -10f), -6f, new Vector3(56f, 45f, 0f),
                                         new Vector3(16f, -16f, 18f), -14f, -1.05f, -0.09f, 12f, 6f);
                            return;
                        case 3: // Heavy: Titan two-handed vertical overhead earthsplitter (iron face wrist.y=0 straight down!)
                            w = MakePose(new Vector3(-18f, 12f, 0f), new Vector3(-114f, 10f, -8f), -30f, new Vector3(4f, 0f, 0f),
                                         new Vector3(-108f, 22f, 6f), -32f, 0.0f, -0.05f, -9f, 0f);
                            s = MakePose(new Vector3(26f, -14f, 0f), new Vector3(32f, -14f, 8f), -6f, new Vector3(60f, 0f, 0f),
                                         new Vector3(24f, 18f, -10f), -10f, 0.0f, -0.12f, 15f, 0f);
                            return;
                        default: // 0: Two-handed horizontal golf-swing side smash (world-level chest height, iron face wrist.y=-90!)
                            w = MakePose(new Vector3(10f, 54f, -6f), new Vector3(-36f, 72f, -8f), -14f, new Vector3(50f, -90f, 0f),
                                         new Vector3(-44f, 68f, -20f), -42f, 0.65f, -0.06f, 2f, 6f);
                            s = MakePose(new Vector3(14f, -56f, 7f), new Vector3(-42f, -74f, 8f), -6f, new Vector3(44f, -90f, 0f),
                                         new Vector3(-40f, -46f, 24f), -14f, 1.1f, -0.07f, 10f, -7f);
                            return;
                    }

                case GladiatorWeaponType.BattleStaff:
                    switch (variant)
                    {
                        case 1: // Overhead pommel vault & vertical top-orb smash
                            w = MakePose(new Vector3(-12f, -32f, 4f), new Vector3(-112f, -28f, 10f), -34f, new Vector3(6f, 0f, 0f),
                                         new Vector3(-64f, 24f, -14f), -44f, -0.65f, -0.04f, -3f, -4f);
                            s = MakePose(new Vector3(18f, 38f, -6f), new Vector3(28f, 36f, -10f), -6f, new Vector3(58f, 0f, 0f),
                                         new Vector3(-26f, -24f, 32f), -18f, -1.0f, -0.055f, 10f, 5f);
                            return;
                        case 2: // Two-handed palm-push horizontal staff jab (Phi=90 dead straight forward!)
                            w = MakePose(new Vector3(8f, 42f, 0f), new Vector3(-20f, 24f, -6f), -76f, new Vector3(46f, 0f, 0f),
                                         new Vector3(-38f, 42f, -14f), -64f, 0.6f, -0.06f, -3f, 0f, -0.34f, -0.20f);
                            s = MakePose(new Vector3(12f, -26f, 0f), new Vector3(-18f, -6f, 4f), -5f, new Vector3(45f, 0f, 0f),
                                         new Vector3(-44f, 24f, -10f), -14f, 1.15f, -0.04f, 10f, 0f, 0.52f, 0.26f);
                            return;
                        case 3: // Heavy: Acrobatic diagonal crescent staff smash (High-Right -> Low-Left)
                            w = MakePose(new Vector3(-14f, 48f, -6f), new Vector3(-92f, 44f, -10f), -34f, new Vector3(18f, 0f, 0f),
                                         new Vector3(-84f, -18f, 26f), -48f, 0.55f, -0.04f, -6f, 6f);
                            s = MakePose(new Vector3(20f, -52f, 7f), new Vector3(28f, -52f, 10f), -6f, new Vector3(58f, 0f, 0f),
                                         new Vector3(20f, 24f, -24f), -16f, 1.1f, -0.085f, 12f, -6f);
                            return;
                        default: // 0: Graceful horizontal bo-twirl sweep (Right -> Left, world-level chest height!)
                            w = MakePose(new Vector3(6f, 52f, -5f), new Vector3(-34f, 72f, -8f), -14f, new Vector3(52f, 0f, 0f),
                                         new Vector3(-44f, 54f, -16f), -48f, 0.65f, -0.045f, 0f, 5f);
                            s = MakePose(new Vector3(12f, -56f, 6f), new Vector3(-38f, -74f, 8f), -6f, new Vector3(44f, 0f, 0f),
                                         new Vector3(-36f, -44f, 26f), -18f, 1.05f, -0.045f, 8f, -6f);
                            return;
                    }

                case GladiatorWeaponType.SpikedMace:
                    switch (variant)
                    {
                        case 1: // Scrappy rising hook uppercut (Low -> Up)
                            w = MakePose(new Vector3(16f, 32f, -5f), new Vector3(32f, 24f, -10f), -18f, new Vector3(54f, 0f, 0f),
                                         new Vector3(-34f, 42f, -12f), -56f, 0.6f, -0.08f, 5f, 4f);
                            s = MakePose(new Vector3(-12f, -32f, 5f), new Vector3(-96f, -24f, 10f), -10f, new Vector3(16f, 0f, 0f),
                                         new Vector3(16f, -28f, 28f), -22f, 0.95f, 0.01f, -7f, -4f);
                            return;
                        case 2: // Wide horizontal backhand whip + buckler flare (Left -> Right, world-level chest sweep!)
                            w = MakePose(new Vector3(6f, -46f, 5f), new Vector3(-34f, -70f, 8f), -16f, new Vector3(54f, 0f, 0f),
                                         new Vector3(-38f, 48f, -14f), -54f, -0.7f, -0.05f, 2f, -5f);
                            s = MakePose(new Vector3(10f, 52f, -6f), new Vector3(-36f, 74f, -8f), -6f, new Vector3(44f, 0f, 0f),
                                         new Vector3(20f, -40f, 38f), -20f, -1.05f, -0.045f, 8f, 6f);
                            return;
                        case 3: // Heavy: Vaulting vertical overhead skull-crusher
                            w = MakePose(new Vector3(-14f, 18f, -3f), new Vector3(-112f, 14f, -8f), -32f, new Vector3(4f, 0f, 0f),
                                         new Vector3(-48f, 42f, -10f), -50f, 0.0f, -0.06f, -7f, 0f);
                            s = MakePose(new Vector3(24f, -22f, 4f), new Vector3(30f, -20f, 8f), -6f, new Vector3(58f, 0f, 0f),
                                         new Vector3(14f, -30f, 34f), -22f, 1.0f, -0.10f, 13f, 5f);
                            return;
                        default: // 0: Snappy diagonal bludgeon (High-Right -> Low-Left)
                            w = MakePose(new Vector3(-6f, 42f, -4f), new Vector3(-88f, 44f, -10f), -34f, new Vector3(20f, 0f, 0f),
                                         new Vector3(-34f, 42f, -10f), -50f, 0.65f, -0.05f, -3f, 4f);
                            s = MakePose(new Vector3(16f, -46f, 6f), new Vector3(26f, -48f, 10f), -6f, new Vector3(56f, 0f, 0f),
                                         new Vector3(18f, -34f, 30f), -22f, 1.05f, -0.06f, 10f, -5f);
                            return;
                    }

                case GladiatorWeaponType.Katana:
                    switch (variant)
                    {
                        case 1: // Kesagiri high-right to low-left diagonal two-handed cut (edge +Z leads at wrist.y=-45)
                            w = MakePose(new Vector3(-6f, 44f, -4f), new Vector3(-86f, 42f, -8f), -32f, new Vector3(18f, -45f, 0f),
                                         new Vector3(-64f, 48f, -12f), -44f, 0.7f, -0.045f, -3f, 4f);
                            s = MakePose(new Vector3(14f, -48f, 6f), new Vector3(20f, -44f, 8f), -8f, new Vector3(56f, -45f, 0f),
                                         new Vector3(14f, -20f, 16f), -20f, 1.1f, -0.055f, 10f, -5f);
                            return;
                        case 2: // Rising Gyaku-Kesa upward slash (Low-Left -> High-Right, edge +Z leads upward at wrist.y=+135)
                            w = MakePose(new Vector3(14f, -44f, 6f), new Vector3(26f, -46f, 8f), -18f, new Vector3(52f, 135f, 0f),
                                         new Vector3(12f, 28f, -14f), -42f, -0.7f, -0.06f, 4f, -5f);
                            s = MakePose(new Vector3(-10f, 48f, -6f), new Vector3(-92f, 44f, -8f), -10f, new Vector3(18f, 135f, 0f),
                                         new Vector3(-78f, 24f, -8f), -16f, -1.0f, 0.01f, -7f, 5f);
                            return;
                        case 3: // Heavy: Jodan overhead two-handed execution cleave (edge +Z leads downward at wrist.y=0)
                            w = MakePose(new Vector3(-16f, 12f, 0f), new Vector3(-112f, 10f, -8f), -30f, new Vector3(4f, 0f, 0f),
                                         new Vector3(-106f, 22f, 6f), -32f, 0.0f, -0.045f, -8f, 0f);
                            s = MakePose(new Vector3(24f, -14f, 0f), new Vector3(28f, -14f, 8f), -6f, new Vector3(58f, 0f, 0f),
                                         new Vector3(20f, 18f, -10f), -12f, 0.0f, -0.10f, 14f, 0f);
                            return;
                        default: // 0: Fast horizontal Ichimonji torso cut (Right -> Left, edge +Z leads at wrist.y=-90)
                            w = MakePose(new Vector3(6f, 50f, -5f), new Vector3(-34f, 66f, -8f), -14f, new Vector3(52f, -90f, 0f),
                                         new Vector3(-42f, 60f, -16f), -42f, 0.7f, -0.045f, 2f, 5f);
                            s = MakePose(new Vector3(12f, -52f, 6f), new Vector3(-36f, -66f, 8f), -8f, new Vector3(44f, -90f, 0f),
                                         new Vector3(-34f, -38f, 20f), -18f, 1.1f, -0.05f, 9f, -6f);
                            return;
                    }

                case GladiatorWeaponType.HookSickle:
                    switch (variant)
                    {
                        case 1: // Rending diagonal hook slash (High-Right -> Low-Left, hooked point +Z leads at wrist.y=-45)
                            w = MakePose(new Vector3(-6f, 44f, -4f), new Vector3(-86f, 46f, -10f), -32f, new Vector3(18f, -45f, 0f),
                                         new Vector3(-28f, 34f, -10f), -46f, 0.65f, -0.04f, -3f, 4f);
                            s = MakePose(new Vector3(14f, -48f, 6f), new Vector3(24f, -52f, 10f), -6f, new Vector3(56f, -45f, 0f),
                                         new Vector3(18f, -26f, 28f), -22f, 1.05f, -0.055f, 10f, -5f);
                            return;
                        case 2: // Rising sickle rip (Low-Left -> High-Right, edge +Z leads at wrist.y=+135)
                            w = MakePose(new Vector3(14f, -42f, 5f), new Vector3(28f, -46f, 10f), -18f, new Vector3(52f, 135f, 0f),
                                         new Vector3(-30f, 30f, -12f), -48f, -0.7f, -0.06f, 4f, -4f);
                            s = MakePose(new Vector3(-10f, 48f, -6f), new Vector3(-94f, 48f, -10f), -8f, new Vector3(18f, 135f, 0f),
                                         new Vector3(16f, -24f, 32f), -22f, -1.0f, -0.01f, -6f, 5f);
                            return;
                        case 3: // Heavy: Overhead hooking skull-rip (hooked point +Z leads straight down at wrist.y=0)
                            w = MakePose(new Vector3(-14f, 18f, -3f), new Vector3(-112f, 14f, -8f), -32f, new Vector3(4f, 0f, 0f),
                                         new Vector3(-36f, 36f, -10f), -48f, 0.55f, -0.045f, -6f, 4f);
                            s = MakePose(new Vector3(22f, -24f, 5f), new Vector3(30f, -22f, 8f), -6f, new Vector3(58f, 0f, 0f),
                                         new Vector3(20f, -32f, 36f), -20f, 1.15f, -0.09f, 13f, -6f);
                            return;
                        default: // 0: Snappy horizontal reaping hook (Right -> Left, edge +Z leads at wrist.y=-90)
                            w = MakePose(new Vector3(6f, 50f, -5f), new Vector3(-34f, 70f, -8f), -16f, new Vector3(54f, -90f, 0f),
                                         new Vector3(-28f, 30f, -10f), -42f, 0.7f, -0.05f, 2f, 5f);
                            s = MakePose(new Vector3(12f, -54f, 6f), new Vector3(-38f, -72f, 8f), -6f, new Vector3(44f, -90f, 0f),
                                         new Vector3(18f, -28f, 30f), -22f, 1.1f, -0.055f, 9f, -6f);
                            return;
                    }

                case GladiatorWeaponType.CurvedSabre:
                default:
                    switch (variant)
                    {
                        case 1: // High-Right -> Low-Left falcon diagonal slash (single curved edge +Z leads at wrist.y=-45!)
                            w = MakePose(new Vector3(-8f, 46f, -4f), new Vector3(-88f, 48f, -10f), -34f, new Vector3(18f, -45f, 0f),
                                         new Vector3(18f, -32f, 34f), -24f, 0.7f, -0.035f, -4f, 4f);
                            s = MakePose(new Vector3(14f, -52f, 6f), new Vector3(24f, -54f, 10f), -6f, new Vector3(56f, -45f, 0f),
                                         new Vector3(26f, -40f, 42f), -16f, 1.1f, -0.06f, 10f, -6f);
                            return;
                        case 2: // Low-Left -> High-Right rising crescent flick (single curved edge +Z leads upward at wrist.y=+135!)
                            w = MakePose(new Vector3(14f, -46f, 6f), new Vector3(30f, -50f, 10f), -18f, new Vector3(52f, 135f, 0f),
                                         new Vector3(16f, -24f, 28f), -28f, -0.75f, -0.065f, 4f, -5f);
                            s = MakePose(new Vector3(-10f, 54f, -7f), new Vector3(-96f, 54f, -10f), -8f, new Vector3(18f, 135f, 0f),
                                         new Vector3(24f, -38f, 44f), -16f, -1.05f, -0.01f, -6f, 6f);
                            return;
                        case 3: // Heavy: Overhead vertical diving falcon cleave (single curved edge +Z leads straight down at wrist.y=0!)
                            w = MakePose(new Vector3(-14f, 18f, -3f), new Vector3(-114f, 14f, -8f), -32f, new Vector3(4f, 0f, 0f),
                                         new Vector3(24f, -34f, 36f), -22f, 0.6f, -0.04f, -6f, 4f);
                            s = MakePose(new Vector3(22f, -24f, 5f), new Vector3(30f, -22f, 8f), -6f, new Vector3(58f, 0f, 0f),
                                         new Vector3(28f, -44f, 46f), -14f, 1.2f, -0.09f, 13f, -6f);
                            return;
                        default: // 0: Flowing duelist horizontal belly-cut draw (Right -> Left, world-level chest sweep, single curved edge +Z leads at wrist.y=-90!)
                            w = MakePose(new Vector3(6f, 54f, -5f), new Vector3(-36f, 74f, -8f), -16f, new Vector3(54f, -90f, 0f),
                                         new Vector3(18f, -30f, 34f), -24f, 0.7f, -0.045f, 2f, 5f);
                            s = MakePose(new Vector3(12f, -58f, 6f), new Vector3(-40f, -76f, 8f), -6f, new Vector3(44f, -90f, 0f),
                                         new Vector3(26f, -42f, 44f), -16f, 1.15f, -0.055f, 9f, -6f);
                            return;
                    }
            }
        }

        private void UpdateDeathAnimation(float dt)
        {
            _deathProgress = Mathf.Clamp01(_deathProgress + dt * 1.95f);

            // Fall away from the killing blow direction with 2-stage buckle -> sprawl -> subtle sand bounce!
            float fallYaw = Mathf.Atan2(_deathLocalDir.x, _deathLocalDir.z) * Mathf.Rad2Deg;
            float stage1 = Mathf.Clamp01(_deathProgress / 0.35f);
            float stage2 = Mathf.Clamp01((_deathProgress - 0.30f) / 0.58f);
            float bouncePhase = Mathf.Clamp01((_deathProgress - 0.85f) / 0.15f);
            float sandBounce = Mathf.Sin(bouncePhase * Mathf.PI) * 0.07f;

            // Keep the fallen warrior resting visibly ON TOP of the arena sand (never sunk underground!)
            float tiltAngle = Ease.OutCubic(stage2) * 78f + stage1 * 10f - sandBounce * 35f;
            float dropY = 0.19f * Ease.OutCubic(stage2) + sandBounce;
            Vector3 horizontalOffset = _deathLocalDir * (0.48f * Ease.OutCubic(_deathProgress));

            Quaternion dirRot = Quaternion.Euler(0f, fallYaw, 0f);
            visuals.VisualRoot.localPosition = _baseVisualLocalPos + new Vector3(horizontalOffset.x, dropY, horizontalOffset.z);
            visuals.VisualRoot.localRotation = dirRot * Quaternion.Euler(tiltAngle, 0f, 10f * Ease.OutCubic(stage2)) * Quaternion.Inverse(dirRot);
            visuals.VisualRoot.localScale = _baseVisualLocalScale;

            // Crumple knees & fling arms loosely as the fighter goes down!
            float limbAlpha = 1f - Mathf.Exp(-12f * dt);
            _curLeftKneePitch = Mathf.Lerp(_curLeftKneePitch, 56f * stage1 + 18f * stage2, limbAlpha);
            _curRightKneePitch = Mathf.Lerp(_curRightKneePitch, 44f * stage1 + 12f * stage2, limbAlpha);
            _curRightArmEuler = LerpEuler(_curRightArmEuler, new Vector3(-28f, 38f, -68f), limbAlpha);
            _curLeftArmEuler = LerpEuler(_curLeftArmEuler, new Vector3(-22f, -42f, 64f), limbAlpha);
            _curRightElbowPitch = Mathf.Lerp(_curRightElbowPitch, -14f, limbAlpha);
            _curLeftElbowPitch = Mathf.Lerp(_curLeftElbowPitch, -18f, limbAlpha);
            _curHeadEuler = LerpEuler(_curHeadEuler, new Vector3(-24f, 18f, 22f), limbAlpha);

            if (visuals.LeftKneePivot != null) visuals.LeftKneePivot.localRotation = Quaternion.Euler(_curLeftKneePitch, 0f, 0f);
            if (visuals.RightKneePivot != null) visuals.RightKneePivot.localRotation = Quaternion.Euler(_curRightKneePitch, 0f, 0f);
            if (visuals.RightArmPivot != null) visuals.RightArmPivot.localRotation = Quaternion.Euler(_curRightArmEuler);
            if (visuals.LeftArmPivot != null) visuals.LeftArmPivot.localRotation = Quaternion.Euler(_curLeftArmEuler);
            if (visuals.RightElbowPivot != null) visuals.RightElbowPivot.localRotation = Quaternion.Euler(_curRightElbowPitch, 0f, 0f);
            if (visuals.LeftElbowPivot != null) visuals.LeftElbowPivot.localRotation = Quaternion.Euler(_curLeftElbowPitch, 0f, 0f);
            if (visuals.Head != null) visuals.Head.localRotation = Quaternion.Euler(_curHeadEuler);

            if (!_deathLandingPuffFired && _deathProgress >= 0.84f)
            {
                _deathLandingPuffFired = true;
                ArenaVfx.Instance?.PlaySandPuff(transform.position + Vector3.up * 0.1f, 9);
            }
        }

        private Transform FindLookAtTarget()
        {
            if (_playerController != null && _playerController.LockedTarget != null && _playerController.LockedTarget.IsAlive)
                return _playerController.LockedTarget.transform;

            if (_enemyAI != null && _enemyAI.CurrentTarget != null && _enemyAI.CurrentTarget.IsAlive)
                return _enemyAI.CurrentTarget.transform;

            GladiatorCombat nearest = null;
            float bestSq = 11f * 11f;
            var all = GladiatorCombat.ActiveGladiators;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c == combat || !c.IsAlive) continue;
                float dSq = (c.transform.position - transform.position).sqrMagnitude;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    nearest = c;
                }
            }
            return nearest != null ? nearest.transform : null;
        }

        private static Vector3 LerpEuler(Vector3 a, Vector3 b, float t)
        {
            return new Vector3(
                Mathf.LerpAngle(a.x, b.x, t),
                Mathf.LerpAngle(a.y, b.y, t),
                Mathf.LerpAngle(a.z, b.z, t));
        }
    }
}
