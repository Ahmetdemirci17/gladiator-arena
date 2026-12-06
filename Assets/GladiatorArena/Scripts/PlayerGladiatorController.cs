using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GladiatorArena
{
    /// <summary>
    /// Third-person player gladiator controller built exclusively on Unity's New Input System.
    /// Supports camera-relative movement, Tab/MiddleClick Target Lock-On with strafe facing,
    /// Light combo attack (LMB / J), Heavy Guard-Break attack (Q / E / hold LMB), Shield Block (RMB / K),
    /// Stamina-cost Dodge (Space), and Pause (Esc / P).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerGladiatorController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 3.25f;
        [SerializeField] private float moveSpeed = 5.65f;
        [SerializeField] private float blockSpeedMultiplier = 0.72f;
        [SerializeField] private float turnSpeed = 13f;
        [SerializeField] private float dodgeSpeed = 10.6f;
        [SerializeField] private float dodgeDuration = 0.26f;
        [SerializeField] private float dodgeCooldown = 1.15f;
        [SerializeField] private float dodgeStaminaCost = 22f;
        [SerializeField] private float sprintStaminaDrainPerSec = 9.5f;
        [SerializeField] private float sprintResumeStaminaThreshold = 14f;
        [SerializeField] private float attackLungeSpeed = 3.8f;

        [Header("Look & Feel")]
        [SerializeField] private float mouseSensitivity = 0.18f;
        [SerializeField] private float attackBufferDuration = 0.26f;
        [SerializeField] private float holdForHeavyThreshold = 0.24f;
        [SerializeField] private float maxLockOnDistance = 26f;

        [Header("References")]
        [SerializeField] private ThirdPersonCameraRig cameraRig;
        [SerializeField] private GladiatorCombat combat;
        [SerializeField] private GladiatorMotion motion;
        [SerializeField] private LockOnIndicator lockOnIndicator;

        private CharacterController _controller;
        private GladiatorCombat _lockedTarget;
        private float _dodgeTimer;
        private float _dodgeCooldownTimer;
        private float _attackBufferTimer;
        private float _specialBufferTimer;
        private bool _bufferedHeavy;
        private bool _lmbHeld;
        private float _lmbHoldTimer;
        private bool _lmbFiredHeavy;
        private Vector3 _dodgeDirection;
        private float _verticalVelocity;
        private float _footstepPuffTimer;
        private bool _sprintExhausted;

        // Clean programmatic input hook for automated playmode verification
        private bool _useSimulatedInput;
        private Vector2 _simMove;
        private bool _simAttackQueued;
        private bool _simHeavyQueued;
        private bool _simSpecialQueued;
        private bool _simBlockHeld;
        private bool _simSprintHeld;

        public GladiatorCombat LockedTarget => _lockedTarget;
        public bool IsSprinting { get; private set; }
        public event Action<GladiatorCombat> LockOnChanged;

        public void Configure(ThirdPersonCameraRig rig, GladiatorCombat comb, GladiatorMotion mot, LockOnIndicator indicator = null)
        {
            cameraRig = rig;
            combat = comb;
            motion = mot;
            if (indicator != null) lockOnIndicator = indicator;
        }

        public void SetSimulatedInput(Vector2 move, bool triggerAttack, bool holdBlock, bool triggerHeavy = false, bool triggerSpecial = false, bool holdSprint = false)
        {
            _useSimulatedInput = true;
            _simMove = Vector2.ClampMagnitude(move, 1f);
            if (triggerAttack) _simAttackQueued = true;
            if (triggerHeavy) _simHeavyQueued = true;
            if (triggerSpecial) _simSpecialQueued = true;
            _simBlockHeld = holdBlock;
            _simSprintHeld = holdSprint;
        }

        public void ClearSimulatedInput()
        {
            _useSimulatedInput = false;
            _simMove = Vector2.zero;
            _simAttackQueued = false;
            _simHeavyQueued = false;
            _simSpecialQueued = false;
            _simBlockHeld = false;
            _simSprintHeld = false;
        }

        public GladiatorCombat ToggleLockOn()
        {
            if (_lockedTarget != null)
            {
                SetLockedTarget(null);
                return null;
            }

            GladiatorCombat best = FindBestLockOnTarget(exclude: null);
            SetLockedTarget(best);
            return best;
        }

        public GladiatorCombat CycleLockOnTarget()
        {
            GladiatorCombat next = FindBestLockOnTarget(exclude: _lockedTarget);
            if (next != null) SetLockedTarget(next);
            return _lockedTarget;
        }

        public void SetLockedTarget(GladiatorCombat target)
        {
            if (target != null && (!target.IsAlive || target == combat))
                target = null;

            if (_lockedTarget == target) return;
            _lockedTarget = target;

            if (lockOnIndicator != null) lockOnIndicator.SetTarget(_lockedTarget);
            if (cameraRig != null) cameraRig.SetLockOnTarget(_lockedTarget != null ? _lockedTarget.transform : null);
            LockOnChanged?.Invoke(_lockedTarget);
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (combat == null) combat = GetComponent<GladiatorCombat>();
            if (motion == null) motion = GetComponent<GladiatorMotion>();
            if (cameraRig == null) cameraRig = FindAnyObjectByType<ThirdPersonCameraRig>();
            if (lockOnIndicator == null) lockOnIndicator = FindAnyObjectByType<LockOnIndicator>();
        }

        private void Update()
        {
            var loop = ArenaGameLoop.Instance;
            if (loop == null)
                return;

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame))
            {
                if (loop.State == RunState.Playing || loop.State == RunState.Paused)
                {
                    loop.TogglePause();
                    return;
                }
            }

            if (loop.State == RunState.Title)
            {
                if (keyboard != null)
                {
                    if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                    {
                        loop.StartRun();
                        return;
                    }

                    if (keyboard.digit1Key.wasPressedThisFrame) loop.SelectCharacter(GladiatorCharacterId.Marcus);
                    else if (keyboard.digit2Key.wasPressedThisFrame) loop.SelectCharacter(GladiatorCharacterId.Bora);
                    else if (keyboard.digit3Key.wasPressedThisFrame) loop.SelectCharacter(GladiatorCharacterId.Lina);
                    else if (keyboard.digit4Key.wasPressedThisFrame) loop.SelectCharacter(GladiatorCharacterId.Torg);
                    else if (keyboard.digit5Key.wasPressedThisFrame) loop.SelectCharacter(GladiatorCharacterId.Bram);
                    else if (keyboard.digit6Key.wasPressedThisFrame) loop.SelectCharacter(GladiatorCharacterId.Sera);
                    else if (keyboard.digit7Key.wasPressedThisFrame) loop.SelectCharacter(GladiatorCharacterId.Koda);
                    else if (keyboard.digit8Key.wasPressedThisFrame) loop.SelectCharacter(GladiatorCharacterId.Vex);
                    else if (keyboard.digit9Key.wasPressedThisFrame) loop.SelectCharacter(GladiatorCharacterId.Kenji);
                    else if (keyboard.digit0Key.wasPressedThisFrame) loop.SelectCharacter(GladiatorCharacterId.Ronan);
                    else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
                        loop.StepCarousel(+1);
                    else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
                        loop.StepCarousel(-1);
                }
                return;
            }

            if (loop.State == RunState.UpgradeChoice)
            {
                if (keyboard != null)
                {
                    if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                        loop.SelectUpgrade(0);
                    else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                        loop.SelectUpgrade(1);
                    else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                        loop.SelectUpgrade(2);
                }
                return;
            }

            if (loop.State != RunState.Playing || combat == null || !combat.IsAlive)
            {
                combat?.SetBlocking(false);
                IsSprinting = false;
                _sprintExhausted = false;
                _attackBufferTimer = 0f;
                _specialBufferTimer = 0f;
                if (_lockedTarget != null) SetLockedTarget(null);
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Validate existing Lock-On target (auto-switch if current dies!)
            if (_lockedTarget != null && (!_lockedTarget.IsAlive || Vector3.Distance(transform.position, _lockedTarget.transform.position) > maxLockOnDistance + 4f))
            {
                SetLockedTarget(FindBestLockOnTarget(exclude: _lockedTarget));
            }

            // Lock-On toggle (Tab / F / Middle Mouse)
            bool lockPressed = (keyboard != null && (keyboard.tabKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame))
                            || (mouse != null && mouse.middleButton.wasPressedThisFrame);
            if (lockPressed)
            {
                ToggleLockOn();
                ArenaAudio.Instance?.PlayUiClick();
            }

            // Mouse look (subtle override even when locked on, full free look when unlocked)
            if (mouse != null && cameraRig != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                float mult = _lockedTarget != null ? 0.35f : 1.0f;
                cameraRig.AddLookDelta(delta.x * mouseSensitivity * mult, delta.y * mouseSensitivity * mult);
            }
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (_dodgeCooldownTimer > 0f)
                _dodgeCooldownTimer = Mathf.Max(0f, _dodgeCooldownTimer - dt);

            if (_attackBufferTimer > 0f)
                _attackBufferTimer = Mathf.Max(0f, _attackBufferTimer - dt);

            if (_specialBufferTimer > 0f)
                _specialBufferTimer = Mathf.Max(0f, _specialBufferTimer - dt);

            Vector2 moveInput = ReadMoveInput(keyboard);
            ReadAttackInputs(keyboard, mouse, dt, out bool lightTriggered, out bool heavyTriggered);
            bool specialTriggered = ReadSpecialInput(keyboard);
            bool blockHeld = ReadBlockInput(keyboard, mouse);
            bool sprintHeld = ReadSprintInput(keyboard);
            bool dodgePressed = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;

            if (specialTriggered)
                _specialBufferTimer = attackBufferDuration;

            if (heavyTriggered)
            {
                _attackBufferTimer = attackBufferDuration;
                _bufferedHeavy = true;
            }
            else if (lightTriggered)
            {
                _attackBufferTimer = attackBufferDuration;
                _bufferedHeavy = false;
            }

            float camYaw = cameraRig != null ? cameraRig.Yaw : transform.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, camYaw, 0f);
            Vector3 camForward = yawRot * Vector3.forward;
            Vector3 camRight = yawRot * Vector3.right;
            Vector3 desiredMoveDir = (camForward * moveInput.y + camRight * moveInput.x);
            if (desiredMoveDir.sqrMagnitude > 1f)
                desiredMoveDir.Normalize();

            // Dodge with stamina cost (blocked while rooted in a bear trap!)
            if (dodgePressed && _dodgeTimer <= 0f && _dodgeCooldownTimer <= 0f && !combat.IsStaggered && !combat.IsRooted)
            {
                if (combat.TryConsumeStamina(dodgeStaminaCost * combat.DodgeCostMultiplier))
                {
                    _dodgeTimer = dodgeDuration;
                    _dodgeCooldownTimer = dodgeCooldown;
                    _attackBufferTimer = 0f;
                    _dodgeDirection = desiredMoveDir.sqrMagnitude > 0.04f ? desiredMoveDir.normalized : transform.forward;
                    combat.SetBlocking(false);
                    combat.SetDodgeInvulnerable(true);
                    motion?.TriggerDodge(_dodgeDirection);
                    ArenaAudio.Instance?.PlayDodge(transform.position);
                    ArenaVfx.Instance?.PlaySandPuff(transform.position + Vector3.up * 0.1f, 6);
                }
            }

            if (_dodgeTimer > 0f)
            {
                IsSprinting = false;
                _dodgeTimer -= dt;
                MoveCharacter(_dodgeDirection * dodgeSpeed, dt);
                FaceDirection(_dodgeDirection, dt * 1.4f);

                if (_dodgeTimer <= 0f)
                    combat.SetDodgeInvulnerable(false);
                return;
            }

            // Weapon-Specific Special Ability ([R] Key, buffered for crisp responsiveness!)
            if (_specialBufferTimer > 0f && combat.TryStartSpecialAttack())
            {
                _specialBufferTimer = 0f;
                _attackBufferTimer = 0f;
                _bufferedHeavy = false;
                Vector3 baseAim = _lockedTarget != null
                    ? FlattenDir(_lockedTarget.transform.position - transform.position, camForward)
                    : (desiredMoveDir.sqrMagnitude > 0.25f ? desiredMoveDir.normalized : camForward);
                Vector3 aimDir = _lockedTarget != null ? baseAim : ApplySoftTargetAssist(baseAim, maxDist: 6.5f, maxAngle: 42f);
                transform.rotation = Quaternion.LookRotation(aimDir, Vector3.up);
            }

            // Buffered Light or Heavy Guard-Break Attack
            if (_attackBufferTimer > 0f)
            {
                bool started = _bufferedHeavy ? combat.TryStartHeavyAttack() : combat.TryStartAttack();
                if (started)
                {
                    _attackBufferTimer = 0f;
                    _bufferedHeavy = false;
                    Vector3 baseAim = _lockedTarget != null
                        ? FlattenDir(_lockedTarget.transform.position - transform.position, camForward)
                        : (desiredMoveDir.sqrMagnitude > 0.25f ? desiredMoveDir.normalized : camForward);
                    Vector3 aimDir = _lockedTarget != null ? baseAim : ApplySoftTargetAssist(baseAim);
                    transform.rotation = Quaternion.LookRotation(aimDir, Vector3.up);
                }
            }

            combat.SetBlocking(blockHeld && !combat.IsAttacking);

            if (_sprintExhausted && combat.CurrentStamina >= sprintResumeStaminaThreshold)
                _sprintExhausted = false;

            bool wantsSprint = sprintHeld && !combat.IsBlocking && !combat.IsAttacking && !combat.IsStaggered && desiredMoveDir.sqrMagnitude > 0.05f;
            if (wantsSprint && !_sprintExhausted && combat.CurrentStamina > 0.5f)
            {
                bool hasStaminaLeft = combat.TryDrainContinuousStamina(sprintStaminaDrainPerSec * dt, regenDelay: 0.35f);
                IsSprinting = true;
                if (!hasStaminaLeft)
                {
                    _sprintExhausted = true;
                    IsSprinting = false;
                }
            }
            else
            {
                IsSprinting = false;
            }
            float baseSpeed = IsSprinting ? moveSpeed : walkSpeed;
            float classSpeed = baseSpeed * combat.EffectiveMoveSpeedBonus;
            float walkClassSpeed = walkSpeed * combat.EffectiveMoveSpeedBonus;
            Vector3 planarVel = Vector3.zero;
            if (combat.IsStaggered)
            {
                planarVel = Vector3.zero;
            }
            else if (combat.IsSpecialAttack)
            {
                var sw = combat.WeaponType;
                if (combat.IsWindingUp)
                {
                    planarVel = (sw == GladiatorWeaponType.GreatAxe || sw == GladiatorWeaponType.WarHammer || sw == GladiatorWeaponType.WarClub)
                        ? transform.forward * 7.2f
                        : desiredMoveDir * (classSpeed * 0.25f);
                }
                else if (combat.IsInActiveSwing)
                {
                    if (sw == GladiatorWeaponType.SwordShield)
                        planarVel = transform.forward * 15.2f;
                    else if (sw == GladiatorWeaponType.SpikedMace)
                        planarVel = transform.forward * 13.5f;
                    else if (sw == GladiatorWeaponType.CurvedSabre)
                        planarVel = transform.forward * 21.0f;
                    else if (sw == GladiatorWeaponType.Katana)
                        planarVel = transform.forward * 22.5f;
                    else if (sw == GladiatorWeaponType.HookSickle)
                        planarVel = Vector3.zero;
                    else if (sw == GladiatorWeaponType.DualBlades || sw == GladiatorWeaponType.BattleStaff)
                        planarVel = desiredMoveDir.sqrMagnitude > 0.05f
                            ? desiredMoveDir * (classSpeed * 0.80f)
                            : transform.forward * (classSpeed * 0.42f);
                    else
                        planarVel = transform.forward * 1.4f;
                }
                else
                {
                    planarVel = desiredMoveDir * (classSpeed * 0.25f);
                }
            }
            else if (combat.IsInActiveSwing)
            {
                float lunge = combat.IsHeavyAttack ? attackLungeSpeed * 1.25f : attackLungeSpeed;
                planarVel = transform.forward * lunge;
            }
            else if (combat.IsAttacking)
            {
                planarVel = desiredMoveDir * (classSpeed * 0.30f);
            }
            else
            {
                planarVel = combat.IsBlocking
                    ? desiredMoveDir * (walkClassSpeed * blockSpeedMultiplier)
                    : desiredMoveDir * classSpeed;
            }

            if (combat.IsRooted)
            {
                planarVel = Vector3.zero;
                IsSprinting = false;
                MoveCharacter(Vector3.zero, dt);
            }
            else
            {
                planarVel += combat.KnockbackVelocity;
                MoveCharacter(planarVel, dt);
            }

            // Character facing: always track Locked Target smoothly when locked on!
            if (_lockedTarget != null && !combat.IsAttacking)
            {
                Vector3 toLock = FlattenDir(_lockedTarget.transform.position - transform.position, camForward);
                FaceDirection(toLock, dt * 1.35f);
            }
            else if (combat.IsBlocking)
            {
                FaceDirection(camForward, dt * 1.2f);
            }
            else if (!combat.IsAttacking && desiredMoveDir.sqrMagnitude > 0.04f)
            {
                FaceDirection(desiredMoveDir, dt);
            }

            if (desiredMoveDir.sqrMagnitude > 0.25f && !combat.IsBlocking)
            {
                _footstepPuffTimer -= dt;
                if (_footstepPuffTimer <= 0f)
                {
                    _footstepPuffTimer = 0.34f;
                    ArenaVfx.Instance?.PlaySandPuff(transform.position + Vector3.up * 0.08f, 2);
                }
            }
        }

        private void ReadAttackInputs(Keyboard keyboard, Mouse mouse, float dt, out bool lightTriggered, out bool heavyTriggered)
        {
            lightTriggered = false;
            heavyTriggered = false;

            if (_useSimulatedInput)
            {
                if (_simHeavyQueued)
                {
                    heavyTriggered = true;
                    _simHeavyQueued = false;
                }
                else if (_simAttackQueued)
                {
                    lightTriggered = true;
                    _simAttackQueued = false;
                }
                return;
            }

            // Dedicated Heavy Guard-Break keys (Q / E)
            if (keyboard != null && (keyboard.qKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame))
                heavyTriggered = true;

            if (keyboard != null && keyboard.jKey.wasPressedThisFrame)
                lightTriggered = true;

            // Mouse LMB: quick tap = Light combo, hold >= 0.24s = Heavy Guard-Break!
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _lmbHeld = true;
                    _lmbHoldTimer = 0f;
                    _lmbFiredHeavy = false;
                }

                if (_lmbHeld && mouse.leftButton.isPressed)
                {
                    _lmbHoldTimer += dt;
                    if (!_lmbFiredHeavy && _lmbHoldTimer >= holdForHeavyThreshold)
                    {
                        _lmbFiredHeavy = true;
                        heavyTriggered = true;
                    }
                }

                if (_lmbHeld && mouse.leftButton.wasReleasedThisFrame)
                {
                    if (!_lmbFiredHeavy)
                        lightTriggered = true;
                    _lmbHeld = false;
                    _lmbHoldTimer = 0f;
                }
            }
        }

        private GladiatorCombat FindBestLockOnTarget(GladiatorCombat exclude)
        {
            Camera cam = Camera.main;
            Vector3 camForward = cam != null ? cam.transform.forward : transform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude < 0.001f) camForward = Vector3.forward;
            camForward.Normalize();

            GladiatorCombat best = null;
            float bestScore = float.MaxValue;

            var all = GladiatorCombat.ActiveGladiators;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c == combat || c == exclude || !c.IsAlive) continue;

                Vector3 diff = c.transform.position - transform.position;
                diff.y = 0f;
                float dist = diff.magnitude;
                if (dist > maxLockOnDistance || dist < 0.05f) continue;

                float angle = Vector3.Angle(camForward, diff / dist);
                float score = dist + angle * 0.08f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = c;
                }
            }
            return best;
        }

        private Vector3 ApplySoftTargetAssist(Vector3 baseAim, float maxDist = 3.5f, float maxAngle = 32f)
        {
            Vector3 bestDir = baseAim;
            float bestDist = maxDist;

            var all = GladiatorCombat.ActiveGladiators;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c == null || c == combat || !c.IsAlive) continue;

                Vector3 diff = c.transform.position - transform.position;
                diff.y = 0f;
                float dist = diff.magnitude;
                if (dist > bestDist || dist < 0.05f) continue;

                Vector3 dir = diff / dist;
                if (Vector3.Angle(baseAim, dir) <= maxAngle)
                {
                    bestDist = dist;
                    bestDir = dir;
                }
            }
            return bestDir;
        }

        private Vector2 ReadMoveInput(Keyboard keyboard)
        {
            if (_useSimulatedInput)
                return _simMove;

            if (keyboard == null) return Vector2.zero;
            float x = 0f;
            float y = 0f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;
            Vector2 v = new Vector2(x, y);
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        private bool ReadSpecialInput(Keyboard keyboard)
        {
            if (_useSimulatedInput)
            {
                if (_simSpecialQueued)
                {
                    _simSpecialQueued = false;
                    return true;
                }
                return false;
            }
            return keyboard != null && keyboard.rKey.wasPressedThisFrame;
        }

        private bool ReadSprintInput(Keyboard keyboard)
        {
            if (_useSimulatedInput)
                return _simSprintHeld;

            return keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        }

        private bool ReadBlockInput(Keyboard keyboard, Mouse mouse)
        {
            if (_useSimulatedInput)
                return _simBlockHeld;

            bool mouseBlock = mouse != null && mouse.rightButton.isPressed;
            bool keyBlock = keyboard != null && keyboard.kKey.isPressed;
            return mouseBlock || keyBlock;
        }

        private void MoveCharacter(Vector3 planarVel, float dt)
        {
            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;
            else
                _verticalVelocity += -18f * dt;

            Vector3 velocity = new Vector3(planarVel.x, _verticalVelocity, planarVel.z);
            _controller.Move(velocity * dt);

            float maxR = ArenaGameLoop.Instance != null ? ArenaGameLoop.Instance.ArenaRadius : 20.8f;
            Vector3 pos = transform.position;
            Vector2 xz = new Vector2(pos.x, pos.z);
            if (xz.magnitude > maxR)
            {
                xz = xz.normalized * maxR;
                _controller.enabled = false;
                transform.position = new Vector3(xz.x, pos.y, xz.y);
                _controller.enabled = true;
            }
        }

        private void FaceDirection(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-turnSpeed * dt));
        }

        private static Vector3 FlattenDir(Vector3 diff, Vector3 fallback)
        {
            diff.y = 0f;
            return diff.sqrMagnitude > 0.001f ? diff.normalized : fallback;
        }
    }
}
