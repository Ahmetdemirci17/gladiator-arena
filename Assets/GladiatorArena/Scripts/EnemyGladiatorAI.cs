using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Free-for-all arena gladiator AI with weapon-class tactical profiles (TridentSpear reach,
    /// DualBlades fast pressure, GreatAxe heavy guard-breakers), anti-dogpile target selection,
    /// immediate retaliation, and reactive shield blocking.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class EnemyGladiatorAI : MonoBehaviour
    {
        public static readonly List<EnemyGladiatorAI> ActiveAIs = new List<EnemyGladiatorAI>();

        public enum AiState
        {
            Idle,
            Approach,
            Circle,
            Attacking,
            Recover,
            Dead
        }

        [Header("Movement & Tactics")]
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float strafeSpeed = 2.6f;
        [SerializeField] private float preferredRange = 3.1f;
        [SerializeField] private float attackEngageRange = 2.25f;
        [SerializeField] private float separationRadius = 2.15f;
        [SerializeField] private float turnSpeed = 9.5f;
        [SerializeField] private float decisionMinDelay = 0.65f;
        [SerializeField] private float decisionMaxDelay = 1.45f;

        [Header("References")]
        [SerializeField] private GladiatorCombat combat;
        [SerializeField] private Transform playerTarget;

        private CharacterController _controller;
        private GladiatorCombat _currentTarget;
        private AiState _state = AiState.Idle;
        private float _stateTimer;
        private float _retargetTimer;
        private float _reactiveBlockTimer;
        private float _strafeSign = 1f;
        private float _verticalVelocity;
        private bool _holdsToken;

        public AiState CurrentState => _state;
        public GladiatorCombat CurrentTarget => _currentTarget;
        public bool IsAlive => combat != null && combat.IsAlive;

        public void ApplyCharacterAiTuning(GladiatorCharacterSpec spec)
        {
            moveSpeed = Mathf.Clamp(3.65f * spec.MoveSpeedMultiplier, 3.05f, 4.45f);
            strafeSpeed = Mathf.Clamp(2.15f * spec.MoveSpeedMultiplier, 1.75f, 2.70f);
            attackEngageRange = Mathf.Clamp(spec.AttackRange - 0.25f, 2.15f, 3.15f);
            preferredRange = attackEngageRange + 1.05f;
            switch (spec.WeaponType)
            {
                case GladiatorWeaponType.DualBlades:
                case GladiatorWeaponType.CurvedSabre:
                case GladiatorWeaponType.Katana:
                    decisionMinDelay = 0.55f;
                    decisionMaxDelay = 1.28f;
                    break;
                case GladiatorWeaponType.BattleStaff:
                case GladiatorWeaponType.HookSickle:
                case GladiatorWeaponType.SwordShield:
                    decisionMinDelay = 0.78f;
                    decisionMaxDelay = 1.50f;
                    break;
                case GladiatorWeaponType.SpikedMace:
                    decisionMinDelay = 0.88f;
                    decisionMaxDelay = 1.65f;
                    break;
                default:
                    decisionMinDelay = 1.05f;
                    decisionMaxDelay = 1.95f;
                    break;
            }
        }

        public void Configure(
            GladiatorCombat comb,
            Transform player,
            float speed,
            float engageDist,
            float minDecision,
            float maxDecision)
        {
            combat = comb;
            playerTarget = player;
            moveSpeed = speed;
            attackEngageRange = engageDist;
            preferredRange = engageDist + 0.95f;
            decisionMinDelay = minDecision;
            decisionMaxDelay = maxDecision;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (combat == null) combat = GetComponent<GladiatorCombat>();
            _strafeSign = (Mathf.Abs(GetHashCode()) % 2 == 0) ? 1f : -1f;
        }

        private void OnEnable()
        {
            if (!ActiveAIs.Contains(this))
                ActiveAIs.Add(this);
            if (combat != null)
                combat.Damaged += OnDamagedRetaliate;
        }

        private void OnDisable()
        {
            ActiveAIs.Remove(this);
            if (combat != null)
                combat.Damaged -= OnDamagedRetaliate;
            ReleaseToken();
            _currentTarget = null;
        }

        private void Start()
        {
            _stateTimer = Random.Range(0.35f, 1.0f);
            _retargetTimer = Random.Range(0.2f, 0.7f);
        }

        private void OnDamagedRetaliate(float amount, bool wasBlocked, Vector3 hitPoint)
        {
            if (combat == null || !combat.IsAlive) return;
            var attacker = combat.LastAttacker;
            if (attacker != null && attacker != combat && attacker.IsAlive)
            {
                if (_currentTarget != attacker)
                {
                    ReleaseToken();
                    _currentTarget = attacker;
                    _retargetTimer = Random.Range(1.8f, 2.8f);
                }
            }
        }

        private void Update()
        {
            if (combat == null || !combat.IsAlive)
            {
                if (_state != AiState.Dead)
                {
                    _state = AiState.Dead;
                    _currentTarget = null;
                    ReleaseToken();
                    if (_controller != null) _controller.enabled = false;
                }
                return;
            }

            var loop = ArenaGameLoop.Instance;
            if (loop == null || loop.State != RunState.Playing)
            {
                combat.SetBlocking(false);
                _state = AiState.Idle;
                ReleaseToken();
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _retargetTimer -= dt;
            if (_currentTarget == null || !_currentTarget.IsAlive || _retargetTimer <= 0f)
            {
                GladiatorCombat next = PickBestTarget();
                if (next != _currentTarget)
                {
                    ReleaseToken();
                    _currentTarget = next;
                }
                _retargetTimer = Random.Range(1.4f, 2.4f);
            }

            if (_currentTarget == null || !_currentTarget.IsAlive)
            {
                combat.SetBlocking(false);
                _state = AiState.Idle;
                return;
            }

            Vector3 toTarget = _currentTarget.transform.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            Vector3 dirToTarget = dist > 0.01f ? toTarget / dist : transform.forward;

            if (combat.IsStaggered)
            {
                combat.SetBlocking(false);
                ReleaseToken();
                ApplyMovement(combat.KnockbackVelocity, dt);
                return;
            }

            if (_state == AiState.Idle)
            {
                _state = AiState.Approach;
                _stateTimer = Random.Range(0.25f, 0.8f);
            }

            if (_reactiveBlockTimer > 0f)
                _reactiveBlockTimer = Mathf.Max(0f, _reactiveBlockTimer - dt);

            if (combat.CurrentStamina <= 2f)
                _reactiveBlockTimer = 0f;

            // Shield bearers (SwordShield, TridentSpear, SpikedMace) visibly raise their shield in reactive guard!
            bool hasShield = combat.WeaponType == GladiatorWeaponType.SwordShield
                          || combat.WeaponType == GladiatorWeaponType.SpikedMace;
            float blockChance = hasShield ? 0.38f : 0.10f;
            if (!combat.IsAttacking && combat.CurrentStamina >= 12f && _currentTarget.IsWindingUp && dist <= attackEngageRange + 1.0f && _reactiveBlockTimer <= 0f)
            {
                if (Random.value < blockChance)
                    _reactiveBlockTimer = hasShield ? 0.68f : 0.36f;
            }

            Vector3 desiredVel = Vector3.zero;
            Vector3 sepForce = ComputeSeparation();

            switch (_state)
            {
                case AiState.Approach:
                    combat.SetBlocking(_reactiveBlockTimer > 0f);
                    FaceDirection(dirToTarget, dt);

                    if (dist <= preferredRange)
                    {
                        _state = AiState.Circle;
                        _stateTimer = Random.Range(decisionMinDelay, decisionMaxDelay);
                        _strafeSign = Random.value > 0.5f ? 1f : -1f;
                    }
                    else
                    {
                        float spd = combat.IsBlocking ? moveSpeed * 0.55f : moveSpeed;
                        desiredVel = (dirToTarget * spd) + sepForce;
                    }
                    break;

                case AiState.Circle:
                    FaceDirection(dirToTarget, dt);
                    _stateTimer -= dt;

                    Vector3 tangent = Vector3.Cross(Vector3.up, dirToTarget) * _strafeSign;
                    float radialAdjust = 0f;
                    if (dist > preferredRange + 0.7f) radialAdjust = 0.65f;
                    else if (dist < attackEngageRange * 0.82f) radialAdjust = -0.60f;

                    desiredVel = (tangent * strafeSpeed) + (dirToTarget * (radialAdjust * moveSpeed)) + sepForce;

                    combat.SetBlocking(_reactiveBlockTimer > 0f);

                    if (dist > preferredRange + 2.6f)
                    {
                        combat.SetBlocking(false);
                        _state = AiState.Approach;
                    }
                    else if (_stateTimer <= 0f)
                    {
                        combat.SetBlocking(false);
                        if (loop.RequestAttackToken(this, _currentTarget))
                        {
                            _holdsToken = true;
                            _state = AiState.Attacking;
                            _stateTimer = 1.6f;
                        }
                        else
                        {
                            _strafeSign = -_strafeSign;
                            _stateTimer = Random.Range(decisionMinDelay * 0.6f, decisionMaxDelay * 0.9f);
                            _retargetTimer = Mathf.Min(_retargetTimer, 0.35f);
                        }
                    }
                    break;

                case AiState.Attacking:
                    combat.SetBlocking(false);
                    _stateTimer -= dt;

                    if (combat.IsAttacking)
                    {
                        if (combat.IsWindingUp)
                            FaceDirection(dirToTarget, dt * 0.65f);
                        else if (combat.IsInActiveSwing)
                        {
                            float dashSpd = (combat.WeaponType == GladiatorWeaponType.BattleStaff
                                          || combat.WeaponType == GladiatorWeaponType.CurvedSabre
                                          || combat.WeaponType == GladiatorWeaponType.Katana) ? 3.8f : 2.9f;
                            desiredVel = transform.forward * dashSpd;
                        }
                    }
                    else if (dist > attackEngageRange)
                    {
                        FaceDirection(dirToTarget, dt);
                        desiredVel = (dirToTarget * (moveSpeed * 1.14f)) + sepForce * 0.5f;
                        if (_stateTimer <= 0f)
                        {
                            ReleaseToken();
                            _state = AiState.Circle;
                            _stateTimer = Random.Range(decisionMinDelay, decisionMaxDelay);
                        }
                    }
                    else
                    {
                        FaceDirection(dirToTarget, dt * 1.5f);
                        // Boss periodically unleashes his dramatic leaping Shockwave Slam, and Trapper Ronan lays bear traps!
                        bool started;
                        if (combat.IsBoss && combat.CanStartSpecial && dist <= 4.4f)
                        {
                            started = combat.TryStartSpecialAttack();
                        }
                        else if (combat.WeaponType == GladiatorWeaponType.HookSickle && combat.CanStartSpecial && dist <= 5.2f && Random.value < 0.30f)
                        {
                            started = combat.TryStartSpecialAttack();
                        }
                        else
                        {
                            // GreatAxe / heavy foes occasionally unleash a guard-breaking Heavy strike!
                            bool heavyType = combat.WeaponType == GladiatorWeaponType.GreatAxe
                                          || combat.WeaponType == GladiatorWeaponType.WarHammer
                                          || combat.WeaponType == GladiatorWeaponType.WarClub
                                          || combat.WeaponType == GladiatorWeaponType.SpikedMace;
                            bool useHeavy = (heavyType && Random.value < 0.36f)
                                         || (_currentTarget.IsBlocking && Random.value < 0.25f);
                            started = useHeavy ? combat.TryStartHeavyAttack() : combat.TryStartAttack();
                        }

                        if (started)
                        {
                            _state = AiState.Recover;
                            _stateTimer = combat.IsBoss ? 0.65f : 0.55f;
                        }
                    }
                    break;

                case AiState.Recover:
                    FaceDirection(dirToTarget, dt * 0.7f);
                    if (!combat.IsAttacking)
                    {
                        ReleaseToken();
                        _stateTimer -= dt;
                        combat.SetBlocking(_reactiveBlockTimer > 0f);
                        desiredVel = (-dirToTarget * (strafeSpeed * 0.45f)) + sepForce;
                        if (_stateTimer <= 0f)
                        {
                            _state = dist > preferredRange + 1.2f ? AiState.Approach : AiState.Circle;
                            _stateTimer = Random.Range(decisionMinDelay, decisionMaxDelay);
                            _strafeSign = Random.value > 0.5f ? 1f : -1f;
                        }
                    }
                    else if (combat.IsInActiveSwing)
                    {
                        desiredVel = transform.forward * 2.4f;
                    }
                    break;
            }

            ApplyMovement(combat.IsRooted ? Vector3.zero : desiredVel + combat.KnockbackVelocity, dt);
        }

        private GladiatorCombat PickBestTarget()
        {
            var all = GladiatorCombat.ActiveGladiators;
            int aliveOtherAIs = 0;
            for (int i = 0; i < all.Count; i++)
            {
                var c = all[i];
                if (c != null && c != combat && c.IsAlive && c.Team == GladiatorTeam.Enemy)
                    aliveOtherAIs++;
            }

            GladiatorCombat best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < all.Count; i++)
            {
                GladiatorCombat candidate = all[i];
                if (candidate == null || candidate == combat || !candidate.IsAlive)
                    continue;

                float dist = Vector3.Distance(transform.position, candidate.transform.position);
                int otherTargeters = CountOtherAIsTargeting(candidate);

                float score = dist;

                if (candidate.Team == GladiatorTeam.Player)
                {
                    if (otherTargeters >= 1 && aliveOtherAIs > 0)
                        score += 11.5f * otherTargeters;
                }
                else
                {
                    score += 3.5f * otherTargeters;
                    score -= 1.2f;
                }

                if (candidate == combat.LastAttacker && (Time.time - combat.LastDamagedTime) < 4.0f)
                    score -= 6.0f;

                if (candidate == _currentTarget)
                    score -= 1.4f;

                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        private int CountOtherAIsTargeting(GladiatorCombat candidate)
        {
            int count = 0;
            for (int i = 0; i < ActiveAIs.Count; i++)
            {
                var other = ActiveAIs[i];
                if (other != null && other != this && other.IsAlive && other.CurrentTarget == candidate)
                    count++;
            }
            return count;
        }

        private Vector3 ComputeSeparation()
        {
            Vector3 push = Vector3.zero;
            var all = GladiatorCombat.ActiveGladiators;
            for (int i = 0; i < all.Count; i++)
            {
                var other = all[i];
                if (other == null || other == combat || !other.IsAlive) continue;

                Vector3 diff = transform.position - other.transform.position;
                diff.y = 0f;
                float d = diff.magnitude;
                float minSpace = other == _currentTarget ? 1.55f : separationRadius;
                if (d > 0.001f && d < minSpace)
                {
                    float weight = (minSpace - d) / minSpace;
                    push += (diff / d) * (weight * 3.6f);
                }
            }
            return push;
        }

        private void ApplyMovement(Vector3 planarVel, float dt)
        {
            if (_controller == null || !_controller.enabled) return;

            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;
            else
                _verticalVelocity += -18f * dt;

            _controller.Move(new Vector3(planarVel.x, _verticalVelocity, planarVel.z) * dt);

            float maxR = ArenaGameLoop.Instance != null ? ArenaGameLoop.Instance.ArenaRadius - 0.45f : 20.35f;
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

        private void ReleaseToken()
        {
            if (_holdsToken && ArenaGameLoop.Instance != null)
                ArenaGameLoop.Instance.ReleaseAttackToken(this);
            _holdsToken = false;
        }
    }
}
