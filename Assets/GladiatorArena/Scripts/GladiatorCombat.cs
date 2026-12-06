using System;
using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    public enum GladiatorTeam
    {
        Player,
        Enemy
    }

    public enum GladiatorWeaponType
    {
        SwordShield,
        WarClub,
        DualBlades,
        GreatAxe,
        WarHammer,
        BattleStaff,
        SpikedMace,
        CurvedSabre,
        Katana,
        HookSickle
    }

    public enum ArenaUpgradeType
    {
        VampiricStrikes,
        LightningReflex,
        ParryShockwave,
        BleedMaster,
        TitanMight,
        StaminaFlow
    }

    /// <summary>
    /// Free-for-all combat system supporting 4 weapon archetypes, Stamina pool with regen &
    /// parry refill, Heavy Guard-Break attacks that shatter shields, Rage buff, Healing,
    /// floating popups, sword trails, and Colosseum crowd cheer reactions.
    /// </summary>
    public class GladiatorCombat : MonoBehaviour
    {
        public static readonly List<GladiatorCombat> ActiveGladiators = new List<GladiatorCombat>();

        [Header("Identity")]
        [SerializeField] private GladiatorTeam team = GladiatorTeam.Enemy;
        [SerializeField] private GladiatorWeaponType weaponType = GladiatorWeaponType.SwordShield;
        [SerializeField] private string displayName = "Gladiator";
        [SerializeField] private bool isBoss;

        [Header("Stats")]
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaRegenRate = 26f;
        [SerializeField] private float attackDamage = 15f;
        [SerializeField] private float heavyDamageMultiplier = 1.55f;
        [SerializeField] private float attackRange = 2.5f;
        [SerializeField] private float attackArcDegrees = 115f;
        [SerializeField] private float windupDuration = 0.22f;
        [SerializeField] private float activeSwingDuration = 0.16f;
        [SerializeField] private float recoveryDuration = 0.24f;
        [SerializeField] private float attackCooldown = 0.16f;
        [SerializeField] private float blockDamageMultiplier = 0.25f;
        [SerializeField] private float parryWindowSeconds = 0.24f;

        [Header("References")]
        [SerializeField] private GladiatorVisuals visuals;
        [SerializeField] private GladiatorMotion motion;

        private enum AttackSubState { None, Windup, Active, Recovery }

        private AttackSubState _attackState = AttackSubState.None;
        private float _subStateTimer;
        private float _activeWindupDuration;
        private float _activeSwingDurationCurrent;
        private float _cooldownTimer;
        private float _specialCooldownTimer;
        private float _specialCooldownDuration = 6.5f;
        private float _staggerTimer;
        private float _staggerDuration;
        private float _blockStartTime;
        private float _staminaRegenDelay;
        private float _rageTimer;
        private float _bloodDripTimer;
        private float _comboResetTimer;
        private int _comboStep;
        private int _swingVariantCycle;
        private int _heavySwingAlternator;
        private bool _isHeavyAttack;
        private bool _isSpecialAttack;
        private float _whirlwindTickTimer;
        private int _whirlwindTicksFired;
        private bool _specialImpactFired;
        private Vector3 _prevDashPos;
        private readonly HashSet<GladiatorCombat> _hitTargetsThisSwing = new HashSet<GladiatorCombat>();
        private Vector3 _knockbackVelocity;
        private bool _dodgeInvulnerable;

        // Status DoTs (Burn from flaming braziers, Bleed from BleedMaster upgrade)
        private float _burnTimer;
        private float _burnTickTimer;
        private float _burnDps;
        private float _bleedTimer;
        private float _bleedTickTimer;
        private float _bleedDps;
        private float _rootTimer;

        // Roguelite wave upgrade modifiers
        private float _damageBonusMult = 1.0f;
        private float _specialCooldownMult = 1.0f;
        private float _bonusMoveSpeedMult = 1.0f;
        private float _dodgeCostMult = 1.0f;
        private float _vampiricHealPerHit;
        private float _parryShockwaveDamage;
        private float _bleedMasterDps;

        public GladiatorTeam Team => team;
        public GladiatorCharacterId CharacterId { get; private set; }
        public float HeightScale { get; private set; } = 1.0f;
        public GladiatorWeaponType WeaponType => weaponType;
        public string DisplayName => displayName;
        public bool IsBoss => isBoss;
        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public float HealthNormalized => maxHealth > 0f ? Mathf.Clamp01(CurrentHealth / maxHealth) : 0f;
        public float MaxStamina => maxStamina;
        public float CurrentStamina { get; private set; }
        public float StaminaNormalized => maxStamina > 0f ? Mathf.Clamp01(CurrentStamina / maxStamina) : 0f;
        public bool IsAlive => CurrentHealth > 0f;
        public bool IsBurning => _burnTimer > 0f;
        public bool IsBleedingDot => _bleedTimer > 0f;
        public bool IsBlocking { get; private set; }
        public bool IsAttacking => _attackState != AttackSubState.None;
        public bool IsWindingUp => _attackState == AttackSubState.Windup;
        public bool IsInActiveSwing => _attackState == AttackSubState.Active;
        public bool IsRecovering => _attackState == AttackSubState.Recovery;
        public bool IsHeavyAttack => _isHeavyAttack;
        public bool IsSpecialAttack => _isSpecialAttack && IsAttacking;
        public float SpecialCooldownRemaining => _specialCooldownTimer;
        public float SpecialCooldownDuration => Mathf.Max(0.5f, _specialCooldownDuration * _specialCooldownMult);
        public float SpecialReadyNormalized => SpecialCooldownDuration > 0.01f ? 1f - Mathf.Clamp01(_specialCooldownTimer / SpecialCooldownDuration) : 1f;
        public bool IsSpecialReady => _specialCooldownTimer <= 0.001f;
        public bool CanStartSpecial => IsAlive && !IsStaggered && _attackState == AttackSubState.None && _specialCooldownTimer <= 0f;
        public string SpecialAbilityName => isBoss ? "ŞAMPİYON DEPREMİ" : GetSpecialName(weaponType);
        public bool IsRageActive => _rageTimer > 0f;
        public float RageRemaining => _rageTimer;
        public bool IsStaggered => _staggerTimer > 0f;
        public bool IsRooted => _rootTimer > 0f;
        public float RootRemaining => _rootTimer;
        public float AttackRange => attackRange;
        public float WindupDuration => windupDuration;
        public float ActiveSwingDuration => activeSwingDuration;
        public float RecoveryDuration => recoveryDuration;
        public float AttackCooldown => attackCooldown;
        public float TotalLightAttackCycle => windupDuration + activeSwingDuration + recoveryDuration;
        public int ComboStep => _comboStep;
        public int CurrentSwingVariant { get; private set; }
        public int CurrentSlashSign { get; private set; } = 1;
        public Vector3 KnockbackVelocity => _knockbackVelocity;
        public GladiatorCombat LastAttacker { get; private set; }
        public float LastDamagedTime { get; private set; } = -99f;
        public float MoveSpeedBonus { get; private set; } = 1.0f;
        public float EffectiveMoveSpeedBonus => MoveSpeedBonus * _bonusMoveSpeedMult;
        public float DodgeCostMultiplier => _dodgeCostMult;

        public static string GetUpgradeTitle(ArenaUpgradeType upg)
        {
            return upg switch
            {
                ArenaUpgradeType.VampiricStrikes => "VAMPİR KILICI",
                ArenaUpgradeType.LightningReflex => "YILDIRIM REFLEKS",
                ArenaUpgradeType.ParryShockwave => "SAVUŞTURMA ŞOKU",
                ArenaUpgradeType.BleedMaster => "KANAMA USTASI",
                ArenaUpgradeType.TitanMight => "TİTAN GÜCÜ",
                ArenaUpgradeType.StaminaFlow => "DAYANIKLILIK AKIMI",
                _ => "GÜÇLENDİRME"
            };
        }

        public static string GetUpgradeDescription(ArenaUpgradeType upg)
        {
            return upg switch
            {
                ArenaUpgradeType.VampiricStrikes => "Her isabetli vuruş +6 Can yeniler.",
                ArenaUpgradeType.LightningReflex => "[R] Yeteneği %35 daha hızlı dolar ve hareket hızın +%15 artar.",
                ArenaUpgradeType.ParryShockwave => "Kusursuz blok etraftaki rakiplere 18 hasarlı şok dalgası patlatır.",
                ArenaUpgradeType.BleedMaster => "Ağır darbeler ve [R] yetenekleri 3 sn ekstra kanama uygular.",
                ArenaUpgradeType.TitanMight => "Tüm saldırı hasarın +%25 artar ve Maksimum Can +30 yükselir.",
                ArenaUpgradeType.StaminaFlow => "Dayanıklılık yenilenmesi +%50 hızlanır, kaçınma maliyeti yarıya düşer.",
                _ => ""
            };
        }

        public void ConfigureWaveUnit(string title, float hp, float damage, bool bossFlag)
        {
            displayName = title;
            maxHealth = hp;
            CurrentHealth = hp;
            attackDamage = damage;
            isBoss = bossFlag;
            if (isBoss)
            {
                _specialCooldownDuration = 8.5f;
                _specialCooldownTimer = 3.5f;
            }
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void ApplyUpgrade(ArenaUpgradeType upgrade)
        {
            switch (upgrade)
            {
                case ArenaUpgradeType.VampiricStrikes:
                    _vampiricHealPerHit += 6f;
                    break;
                case ArenaUpgradeType.LightningReflex:
                    _specialCooldownMult *= 0.65f;
                    _bonusMoveSpeedMult *= 1.15f;
                    break;
                case ArenaUpgradeType.ParryShockwave:
                    _parryShockwaveDamage += 18f;
                    break;
                case ArenaUpgradeType.BleedMaster:
                    _bleedMasterDps += 6f;
                    break;
                case ArenaUpgradeType.TitanMight:
                    _damageBonusMult += 0.25f;
                    maxHealth += 30f;
                    CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + 30f);
                    HealthChanged?.Invoke(CurrentHealth, maxHealth);
                    break;
                case ArenaUpgradeType.StaminaFlow:
                    staminaRegenRate *= 1.50f;
                    _dodgeCostMult *= 0.50f;
                    break;
            }
        }

        public static string GetSpecialName(GladiatorWeaponType weapon)
        {
            return weapon switch
            {
                GladiatorWeaponType.SwordShield => "KALKAN HÜCUMU",
                GladiatorWeaponType.WarClub => "KEMİK KIRAN",
                GladiatorWeaponType.DualBlades => "BIÇAK KASIRGASI",
                GladiatorWeaponType.GreatAxe => "DEPREM BALTASI",
                GladiatorWeaponType.WarHammer => "YER SARSINTISI",
                GladiatorWeaponType.BattleStaff => "FIRTINA ASASI",
                GladiatorWeaponType.SpikedMace => "YILDIZ DARBESİ",
                GladiatorWeaponType.CurvedSabre => "GÖLGE KESİĞİ",
                GladiatorWeaponType.Katana => "IAIDO KESİĞİ",
                GladiatorWeaponType.HookSickle => "DEMİR KAPAN",
                _ => "ÖZEL DARBE"
            };
        }

        public bool CanStartAttack
        {
            get
            {
                if (!IsAlive || IsStaggered) return false;
                if (_attackState == AttackSubState.None) return _cooldownTimer <= 0f;
                float comboCancelAt = (weaponType == GladiatorWeaponType.WarHammer || weaponType == GladiatorWeaponType.GreatAxe || weaponType == GladiatorWeaponType.WarClub) ? 0.58f : 0.45f;
                if (team == GladiatorTeam.Player && _attackState == AttackSubState.Recovery && _comboStep < 2 && !_isHeavyAttack && !_isSpecialAttack && AttackPhaseProgress >= comboCancelAt)
                    return true;
                return false;
            }
        }

        public float AttackPhaseProgress
        {
            get
            {
                float dur = _attackState switch
                {
                    AttackSubState.Windup => _activeWindupDuration > 0.001f ? _activeWindupDuration : windupDuration,
                    AttackSubState.Active => _activeSwingDurationCurrent > 0.001f ? _activeSwingDurationCurrent : activeSwingDuration,
                    AttackSubState.Recovery => recoveryDuration,
                    _ => 1f
                };
                return dur > 0.001f ? Mathf.Clamp01(1f - (_subStateTimer / dur)) : 1f;
            }
        }

        public float StaggerNormalized => _staggerDuration > 0.001f ? Mathf.Clamp01(_staggerTimer / _staggerDuration) : 0f;

        public event Action<float, float> HealthChanged;
        public event Action<float, float> StaminaChanged;
        public event Action<float, bool, Vector3> Damaged;
        public event Action AttackStarted;
        public event Action<GladiatorCombat, bool> AttackLanded;
        public event Action<GladiatorCombat> Died;

        public void ConfigureStats(
            GladiatorTeam gladiatorTeam,
            string title,
            float hp,
            float damage,
            float range,
            float windup,
            float cooldown,
            GladiatorVisuals vis,
            GladiatorWeaponType weapon = GladiatorWeaponType.SwordShield)
        {
            team = gladiatorTeam;
            displayName = title;
            maxHealth = hp;
            attackDamage = damage;
            attackRange = range;
            windupDuration = windup;
            attackCooldown = cooldown;
            visuals = vis;
            weaponType = weapon;
            ApplyWeaponDerivedModifiers(weapon);
        }

        /// <summary>
        /// Live weapon class swap (used on Title screen weapon selector for the Player).
        /// </summary>
        public void ApplyWeaponClass(GladiatorWeaponType weapon)
        {
            weaponType = weapon;
            bool isPlayer = team == GladiatorTeam.Player;

            switch (weapon)
            {
                case GladiatorWeaponType.SwordShield:
                    attackDamage = isPlayer ? 22f : 14f;
                    attackRange = 2.55f;
                    attackArcDegrees = 115f;
                    windupDuration = isPlayer ? 0.15f : 0.45f;
                    activeSwingDuration = 0.16f;
                    recoveryDuration = isPlayer ? 0.22f : 0.28f;
                    attackCooldown = isPlayer ? 0.16f : 0.34f;
                    blockDamageMultiplier = 0.22f;
                    MoveSpeedBonus = 1.0f;
                    break;

                case GladiatorWeaponType.WarClub:
                    attackDamage = isPlayer ? 31f : 18f;
                    attackRange = 2.90f;
                    attackArcDegrees = 134f;
                    windupDuration = isPlayer ? 0.28f : 0.68f;
                    activeSwingDuration = 0.235f;
                    recoveryDuration = isPlayer ? 0.35f : 0.44f;
                    attackCooldown = isPlayer ? 0.28f : 0.56f;
                    blockDamageMultiplier = 0.32f;
                    MoveSpeedBonus = 0.89f;
                    break;

                case GladiatorWeaponType.DualBlades:
                    attackDamage = isPlayer ? 18f : 12f;
                    attackRange = 2.35f;
                    attackArcDegrees = 115f;
                    windupDuration = isPlayer ? 0.08f : 0.30f;
                    activeSwingDuration = 0.11f;
                    recoveryDuration = isPlayer ? 0.13f : 0.19f;
                    attackCooldown = isPlayer ? 0.08f : 0.22f;
                    blockDamageMultiplier = 0.45f;
                    MoveSpeedBonus = 1.14f;
                    break;

                case GladiatorWeaponType.GreatAxe:
                    attackDamage = isPlayer ? 30f : 18f;
                    attackRange = 2.85f;
                    attackArcDegrees = 135f;
                    windupDuration = isPlayer ? 0.26f : 0.65f;
                    activeSwingDuration = 0.225f;
                    recoveryDuration = isPlayer ? 0.33f : 0.41f;
                    attackCooldown = isPlayer ? 0.26f : 0.54f;
                    blockDamageMultiplier = 0.34f;
                    MoveSpeedBonus = 0.92f;
                    break;
            }

            const float tempoScale = 1.18f;
            windupDuration *= tempoScale;
            recoveryDuration *= tempoScale;
            attackCooldown *= tempoScale;

            ApplyWeaponDerivedModifiers(weapon);
            visuals?.SetWeaponVisual(weapon);
        }

        /// <summary>
        /// Applies full stats, proportions, and stylized visual rig for any of the 8 roster characters.
        /// </summary>
        public void ApplyCharacterSpec(GladiatorCharacterSpec spec, bool isPlayer, float waveStatMult = 1f, bool bossFlag = false, string titleOverride = null)
        {
            team = isPlayer ? GladiatorTeam.Player : GladiatorTeam.Enemy;
            CharacterId = spec.Id;
            HeightScale = Mathf.Max(0.75f, spec.HeightScale);
            displayName = string.IsNullOrEmpty(titleOverride) ? spec.DisplayName : titleOverride;
            weaponType = spec.WeaponType;
            isBoss = bossFlag;

            float hpScale = isPlayer ? 1.0f : (bossFlag ? 1.0f : 0.78f * waveStatMult);
            maxHealth = bossFlag ? 230f : Mathf.Round(spec.MaxHealth * hpScale);
            CurrentHealth = maxHealth;
            CurrentStamina = maxStamina;

            float dmgScale = isPlayer ? 1.0f : (bossFlag ? 1.0f : 0.68f * waveStatMult);
            attackDamage = bossFlag ? 24f : Mathf.Round(spec.AttackDamage * dmgScale);
            attackRange = spec.AttackRange;
            attackArcDegrees = spec.AttackArcDegrees;
            const float tempoScale = 1.18f;
            windupDuration = (isPlayer ? spec.WindupDuration : Mathf.Max(0.24f, spec.WindupDuration * 2.5f)) * tempoScale;
            activeSwingDuration = spec.ActiveSwingDuration > 0.01f ? spec.ActiveSwingDuration : 0.16f;
            recoveryDuration = (isPlayer ? spec.RecoveryDuration : Mathf.Max(0.18f, spec.RecoveryDuration * 1.25f)) * tempoScale;
            attackCooldown = (isPlayer ? spec.AttackCooldown : Mathf.Max(0.18f, spec.AttackCooldown * 2.1f)) * tempoScale;
            blockDamageMultiplier = spec.BlockDamageMultiplier;
            MoveSpeedBonus = spec.MoveSpeedMultiplier;

            ApplyWeaponDerivedModifiers(weaponType);
            if (bossFlag)
            {
                _specialCooldownDuration = 8.5f;
                _specialCooldownTimer = 3.5f;
            }
            else
            {
                _specialCooldownTimer = 0f;
            }

            _attackState = AttackSubState.None;
            _isHeavyAttack = false;
            _isSpecialAttack = false;
            IsBlocking = false;
            _staggerTimer = 0f;
            _rootTimer = 0f;
            _knockbackVelocity = Vector3.zero;
            _comboStep = 0;

            GladiatorRigBuilder.ApplyCharacterVisuals(gameObject, spec, isPlayer);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        private void ApplyWeaponDerivedModifiers(GladiatorWeaponType weapon)
        {
            switch (weapon)
            {
                case GladiatorWeaponType.WarClub:
                    attackArcDegrees = 134f;
                    activeSwingDuration = 0.235f;
                    blockDamageMultiplier = 0.32f;
                    MoveSpeedBonus = 0.89f;
                    _specialCooldownDuration = 7.6f;
                    break;
                case GladiatorWeaponType.DualBlades:
                    attackArcDegrees = 118f;
                    activeSwingDuration = 0.11f;
                    blockDamageMultiplier = 0.44f;
                    MoveSpeedBonus = 1.18f;
                    _specialCooldownDuration = 6.5f;
                    break;
                case GladiatorWeaponType.GreatAxe:
                    attackArcDegrees = 135f;
                    activeSwingDuration = 0.225f;
                    blockDamageMultiplier = 0.34f;
                    MoveSpeedBonus = 0.93f;
                    _specialCooldownDuration = 7.5f;
                    break;
                case GladiatorWeaponType.WarHammer:
                    attackArcDegrees = 136f;
                    activeSwingDuration = 0.25f;
                    blockDamageMultiplier = 0.30f;
                    MoveSpeedBonus = 0.86f;
                    _specialCooldownDuration = 7.8f;
                    break;
                case GladiatorWeaponType.BattleStaff:
                    attackArcDegrees = 128f;
                    activeSwingDuration = 0.145f;
                    blockDamageMultiplier = 0.38f;
                    MoveSpeedBonus = 1.12f;
                    _specialCooldownDuration = 6.5f;
                    break;
                case GladiatorWeaponType.SpikedMace:
                    attackArcDegrees = 120f;
                    activeSwingDuration = 0.19f;
                    blockDamageMultiplier = 0.32f;
                    MoveSpeedBonus = 1.10f;
                    _specialCooldownDuration = 6.2f;
                    break;
                case GladiatorWeaponType.CurvedSabre:
                    attackArcDegrees = 124f;
                    activeSwingDuration = 0.13f;
                    blockDamageMultiplier = 0.36f;
                    MoveSpeedBonus = 1.13f;
                    _specialCooldownDuration = 6.0f;
                    break;
                case GladiatorWeaponType.Katana:
                    attackArcDegrees = 128f;
                    activeSwingDuration = 0.12f;
                    blockDamageMultiplier = 0.34f;
                    MoveSpeedBonus = 1.15f;
                    _specialCooldownDuration = 5.8f;
                    break;
                case GladiatorWeaponType.HookSickle:
                    attackArcDegrees = 122f;
                    activeSwingDuration = 0.155f;
                    blockDamageMultiplier = 0.38f;
                    MoveSpeedBonus = 1.06f;
                    _specialCooldownDuration = 5.5f;
                    break;
                default:
                    attackArcDegrees = 118f;
                    activeSwingDuration = 0.16f;
                    blockDamageMultiplier = 0.22f;
                    MoveSpeedBonus = 1.0f;
                    _specialCooldownDuration = 6.5f;
                    break;
            }
        }

        private void Awake()
        {
            if (visuals == null) visuals = GetComponent<GladiatorVisuals>();
            if (motion == null) motion = GetComponent<GladiatorMotion>();
            CurrentHealth = maxHealth;
            CurrentStamina = maxStamina;
            _swingVariantCycle = Mathf.Abs(GetHashCode()) % 3;
            ApplyWeaponDerivedModifiers(weaponType);
        }

        private void OnEnable()
        {
            if (!ActiveGladiators.Contains(this))
                ActiveGladiators.Add(this);
        }

        private void OnDisable()
        {
            ActiveGladiators.Remove(this);
            visuals?.SetSlashTrailActive(false);
        }

        private void Start()
        {
            CurrentHealth = maxHealth;
            CurrentStamina = maxStamina;
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            StaminaChanged?.Invoke(CurrentStamina, maxStamina);
            visuals?.SetWeaponVisual(weaponType);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, 1f - Mathf.Exp(-10.5f * dt));
            if (_knockbackVelocity.sqrMagnitude < 0.01f)
                _knockbackVelocity = Vector3.zero;

            if (!IsAlive)
            {
                visuals?.SetWindupTelegraph(0f);
                visuals?.SetSlashTrailActive(false);
                visuals?.SetRageVisual(false);
                return;
            }

            if (_rageTimer > 0f)
            {
                _rageTimer = Mathf.Max(0f, _rageTimer - dt);
                if (_rageTimer <= 0f)
                    visuals?.SetRageVisual(false);
            }

            if (_cooldownTimer > 0f)
                _cooldownTimer = Mathf.Max(0f, _cooldownTimer - dt);

            if (_specialCooldownTimer > 0f)
                _specialCooldownTimer = Mathf.Max(0f, _specialCooldownTimer - dt);

            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= dt;
                if (_comboResetTimer <= 0f)
                    _comboStep = 0;
            }

            UpdateStaminaRegen(dt);
            UpdateWoundedBleeding(dt);
            UpdateStatusEffects(dt);

            if (_rootTimer > 0f)
                _rootTimer = Mathf.Max(0f, _rootTimer - dt);

            if (_staggerTimer > 0f)
            {
                _staggerTimer = Mathf.Max(0f, _staggerTimer - dt);
                visuals?.SetWindupTelegraph(0f);
                visuals?.SetSlashTrailActive(false);
                return;
            }

            UpdateAttackState(dt);
        }

        private void UpdateStaminaRegen(float dt)
        {
            if (_staminaRegenDelay > 0f)
            {
                _staminaRegenDelay = Mathf.Max(0f, _staminaRegenDelay - dt);
                return;
            }

            if (CurrentStamina >= maxStamina) return;

            float rate = IsBlocking ? staminaRegenRate * 0.35f : staminaRegenRate;
            if (IsRageActive) rate *= 1.65f;

            CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + rate * dt);
            StaminaChanged?.Invoke(CurrentStamina, maxStamina);
        }

        private void UpdateWoundedBleeding(float dt)
        {
            if (HealthNormalized >= 0.55f) return;
            if (ArenaGameLoop.Instance != null && ArenaGameLoop.Instance.State != RunState.Playing) return;

            _bloodDripTimer -= dt;
            if (_bloodDripTimer <= 0f)
            {
                float severity = Mathf.Lerp(1.35f, 0.52f, 1f - (HealthNormalized / 0.55f));
                _bloodDripTimer = UnityEngine.Random.Range(severity * 0.75f, severity * 1.25f);
                ArenaVfx.Instance?.PlayBloodDrip(transform.position + Vector3.up * 0.95f);
                if (UnityEngine.Random.value < 0.55f)
                    ArenaBloodSystem.Instance?.SpawnDripDrop(transform.position);
            }
        }

        public void ApplyBurn(float duration, float dps)
        {
            if (!IsAlive) return;
            _burnTimer = Mathf.Max(_burnTimer, duration);
            _burnDps = Mathf.Max(_burnDps, dps);
            if (_burnTickTimer <= 0f) _burnTickTimer = 0.45f;
        }

        public void ApplyBleed(float duration, float dps)
        {
            if (!IsAlive) return;
            _bleedTimer = Mathf.Max(_bleedTimer, duration);
            _bleedDps = Mathf.Max(_bleedDps, dps);
            if (_bleedTickTimer <= 0f) _bleedTickTimer = 0.55f;
        }

        public void ApplyRoot(float duration)
        {
            if (!IsAlive || duration <= 0f) return;
            float effectiveDur = isBoss ? duration * 0.65f : duration;
            _rootTimer = Mathf.Max(_rootTimer, effectiveDur);
        }

        private void UpdateStatusEffects(float dt)
        {
            if (ArenaGameLoop.Instance != null && ArenaGameLoop.Instance.State != RunState.Playing) return;

            if (_burnTimer > 0f)
            {
                _burnTimer = Mathf.Max(0f, _burnTimer - dt);
                _burnTickTimer -= dt;
                if (_burnTickTimer <= 0f)
                {
                    _burnTickTimer = 0.50f;
                    float tickDmg = Mathf.Max(1f, Mathf.Round(_burnDps * 0.50f));
                    Vector3 pos = transform.position + Vector3.up * 1.1f;
                    ArenaVfx.Instance?.PlayFireBurst(pos, 10);
                    ApplyEnvironmentDamage(tickDmg, pos, Vector3.zero, $"YANMA -{Mathf.RoundToInt(tickDmg)}", ArenaPalette.RageAccent, applyBlood: false, staggerDuration: 0f);
                    if (!IsAlive) return;
                }
            }

            if (_bleedTimer > 0f)
            {
                _bleedTimer = Mathf.Max(0f, _bleedTimer - dt);
                _bleedTickTimer -= dt;
                if (_bleedTickTimer <= 0f)
                {
                    _bleedTickTimer = 0.60f;
                    float tickDmg = Mathf.Max(1f, Mathf.Round(_bleedDps * 0.60f));
                    Vector3 pos = transform.position + Vector3.up * 1.0f;
                    ArenaVfx.Instance?.PlayBloodDrip(pos);
                    ArenaBloodSystem.Instance?.SpawnDripDrop(transform.position);
                    ApplyEnvironmentDamage(tickDmg, pos, Vector3.zero, $"KANAMA -{Mathf.RoundToInt(tickDmg)}", ArenaPalette.BloodBright, applyBlood: false, staggerDuration: 0f);
                }
            }
        }

        public void ApplyEnvironmentDamage(float damage, Vector3 hitPoint, Vector3 knockbackVel, string popupLabel, Color popupColor, bool applyBlood, float staggerDuration)
        {
            if (!IsAlive || _dodgeInvulnerable) return;

            float dmg = Mathf.Max(1f, Mathf.Round(damage));
            CurrentHealth = Mathf.Max(0f, CurrentHealth - dmg);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            Damaged?.Invoke(dmg, false, hitPoint);

            bool isKillShot = CurrentHealth <= 0f;
            Vector3 pushDir = knockbackVel.sqrMagnitude > 0.01f ? knockbackVel.normalized : -transform.forward;
            if (knockbackVel.sqrMagnitude > 0.01f)
                ApplyExternalKnockback(knockbackVel);

            if (staggerDuration > 0.01f || isKillShot)
            {
                visuals?.TriggerHitFlash(true);
                motion?.TriggerImpactPunch(pushDir, false, true);
            }

            if (applyBlood)
            {
                ArenaVfx.Instance?.PlayBloodSpray(hitPoint, pushDir, heavy: true);
                ArenaBloodSystem.Instance?.SpawnHitSplatter(transform.position, pushDir, heavy: true);
            }

            if (!string.IsNullOrEmpty(popupLabel))
                DamagePopupManager.Instance?.SpawnPopup(hitPoint + Vector3.up * 0.25f, popupLabel, popupColor, isKillShot ? 1.15f : 0.92f, 0.78f);

            if (staggerDuration > 0.01f && !isKillShot && !isBoss)
                ApplyStagger(staggerDuration);

            if (staggerDuration >= 0.45f || isKillShot)
                TryTriggerGearPop(pushDir, isBigHit: true, isKillShot: isKillShot, involvesPlayer: true);

            if (isKillShot)
            {
                _attackState = AttackSubState.None;
                _isHeavyAttack = false;
                _isSpecialAttack = false;
                IsBlocking = false;
                _rootTimer = 0f;
                visuals?.SetWindupTelegraph(0f);
                visuals?.SetSlashTrailActive(false);
                motion?.TriggerDeathCollapse(pushDir);
                ArenaBloodSystem.Instance?.SpawnDeathPool(transform.position);
                ArenaCrowd.Instance?.TriggerCheer(0.95f, bigCheer: true);
                Died?.Invoke(this);
            }
        }

        public bool TryConsumeStamina(float amount)
        {
            if (team != GladiatorTeam.Player)
            {
                if (amount > 0f)
                {
                    CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
                    _staminaRegenDelay = Mathf.Max(_staminaRegenDelay, 0.70f);
                    if (CurrentStamina <= 2f)
                        IsBlocking = false;
                    StaminaChanged?.Invoke(CurrentStamina, maxStamina);
                }
                return true;
            }

            if (CurrentStamina < amount * 0.5f && CurrentStamina < 8f)
                return false;

            CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
            _staminaRegenDelay = 0.60f;
            StaminaChanged?.Invoke(CurrentStamina, maxStamina);
            return true;
        }

        public bool TryDrainContinuousStamina(float amount, float regenDelay = 0.35f)
        {
            if (team != GladiatorTeam.Player)
                return true;
            if (amount <= 0f)
                return CurrentStamina > 0.01f;
            if (CurrentStamina <= 0.01f)
                return false;

            CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
            _staminaRegenDelay = Mathf.Max(_staminaRegenDelay, regenDelay);
            StaminaChanged?.Invoke(CurrentStamina, maxStamina);
            return CurrentStamina > 0.01f;
        }

        public void RestoreStamina(float amount)
        {
            CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + amount);
            StaminaChanged?.Invoke(CurrentStamina, maxStamina);
        }

        public void DrainStamina(float amount, float regenDelay = 1.25f)
        {
            if (!IsAlive || amount <= 0f) return;
            CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
            _staminaRegenDelay = Mathf.Max(_staminaRegenDelay, regenDelay);
            if (CurrentStamina <= 2f)
                IsBlocking = false;
            StaminaChanged?.Invoke(CurrentStamina, maxStamina);
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void ApplyRageBuff(float duration)
        {
            if (!IsAlive) return;
            _rageTimer = Mathf.Max(_rageTimer, duration);
            visuals?.SetRageVisual(true);
            RestoreStamina(40f);
        }

        public void SetBlocking(bool blocking)
        {
            if (!IsAlive || IsAttacking || IsStaggered)
            {
                IsBlocking = false;
                return;
            }

            if (blocking && CurrentStamina <= 2f)
            {
                IsBlocking = false;
                return;
            }

            if (blocking && !IsBlocking)
                _blockStartTime = Time.time;

            IsBlocking = blocking;
        }

        public void SetDodgeInvulnerable(bool invulnerable)
        {
            _dodgeInvulnerable = invulnerable;
        }

        public bool TryStartAttack()
        {
            return BeginAttack(heavy: false);
        }

        public bool TryStartHeavyAttack()
        {
            return BeginAttack(heavy: true);
        }

        public bool TryStartSpecialAttack()
        {
            if (!CanStartSpecial)
                return false;

            float stamCost = weaponType switch
            {
                GladiatorWeaponType.DualBlades => 24f,
                GladiatorWeaponType.GreatAxe => 26f,
                _ => 22f
            };
            if (!TryConsumeStamina(stamCost))
                return false;

            _comboStep = 0;
            _comboResetTimer = 0f;
            _isHeavyAttack = true;
            _isSpecialAttack = true;
            IsBlocking = false;
            _specialCooldownTimer = SpecialCooldownDuration;
            _whirlwindTickTimer = 0f;
            _whirlwindTicksFired = 0;
            _specialImpactFired = false;
            _prevDashPos = transform.position;

            switch (weaponType)
            {
                case GladiatorWeaponType.SwordShield:
                    _activeWindupDuration = 0.12f;
                    _activeSwingDurationCurrent = 0.34f;
                    break;
                case GladiatorWeaponType.WarClub:
                    _activeWindupDuration = 0.37f;
                    _activeSwingDurationCurrent = 0.19f;
                    break;
                case GladiatorWeaponType.DualBlades:
                    _activeWindupDuration = 0.09f;
                    _activeSwingDurationCurrent = 0.56f;
                    break;
                case GladiatorWeaponType.GreatAxe:
                    _activeWindupDuration = 0.36f;
                    _activeSwingDurationCurrent = 0.18f;
                    break;
                case GladiatorWeaponType.WarHammer:
                    _activeWindupDuration = 0.38f;
                    _activeSwingDurationCurrent = 0.20f;
                    break;
                case GladiatorWeaponType.BattleStaff:
                    _activeWindupDuration = 0.10f;
                    _activeSwingDurationCurrent = 0.54f;
                    break;
                case GladiatorWeaponType.SpikedMace:
                    _activeWindupDuration = 0.14f;
                    _activeSwingDurationCurrent = 0.28f;
                    break;
                case GladiatorWeaponType.CurvedSabre:
                    _activeWindupDuration = 0.10f;
                    _activeSwingDurationCurrent = 0.26f;
                    break;
                case GladiatorWeaponType.Katana:
                    _activeWindupDuration = 0.10f;
                    _activeSwingDurationCurrent = 0.24f;
                    break;
                case GladiatorWeaponType.HookSickle:
                    _activeWindupDuration = 0.12f;
                    _activeSwingDurationCurrent = 0.18f;
                    break;
                default:
                    _activeWindupDuration = 0.14f;
                    _activeSwingDurationCurrent = 0.28f;
                    break;
            }

            _attackState = AttackSubState.Windup;
            _subStateTimer = _activeWindupDuration;
            _hitTargetsThisSwing.Clear();
            AttackStarted?.Invoke();

            ArenaAudio.Instance?.PlaySpecialCast(transform.position);
            ArenaVfx.Instance?.PlaySandPuff(transform.position + Vector3.up * 0.1f, 8);
            DamagePopupManager.Instance?.SpawnPopup(
                transform.position + Vector3.up * 2.15f,
                $"{SpecialAbilityName}!",
                ArenaPalette.GoldAccent,
                1.22f,
                0.85f);

            return true;
        }

        public void ResetSpecialCooldown()
        {
            _specialCooldownTimer = 0f;
        }

        public void ApplyExternalKnockback(Vector3 knockbackVelocity)
        {
            knockbackVelocity.y = 0f;
            if (knockbackVelocity.sqrMagnitude > _knockbackVelocity.sqrMagnitude)
                _knockbackVelocity = knockbackVelocity;
        }

        public static float GetHeavyAttackStaminaCost(GladiatorWeaponType weapon)
        {
            return weapon switch
            {
                GladiatorWeaponType.WarHammer => 40f,
                GladiatorWeaponType.WarClub => 40f,
                GladiatorWeaponType.GreatAxe => 36f,
                GladiatorWeaponType.SpikedMace => 31f,
                GladiatorWeaponType.SwordShield => 27f,
                GladiatorWeaponType.HookSickle => 27f,
                GladiatorWeaponType.BattleStaff => 24f,
                GladiatorWeaponType.CurvedSabre => 24f,
                GladiatorWeaponType.Katana => 24f,
                GladiatorWeaponType.DualBlades => 22f,
                _ => 28f
            };
        }

        private bool BeginAttack(bool heavy)
        {
            if (!CanStartAttack)
                return false;

            float stamCost = heavy ? GetHeavyAttackStaminaCost(weaponType) : 14f;
            if (!TryConsumeStamina(stamCost))
                return false;

            _isSpecialAttack = false;
            _activeSwingDurationCurrent = heavy ? activeSwingDuration * 1.15f : activeSwingDuration;

            if (heavy)
            {
                _comboStep = 0;
                _isHeavyAttack = true;
                _comboResetTimer = 0f;
                if (weaponType == GladiatorWeaponType.GreatAxe)
                {
                    int heavyStep = _heavySwingAlternator % 3;
                    _heavySwingAlternator++;
                    CurrentSwingVariant = 3 + heavyStep; // 3: R->L, 4: L->R, 5: Top->Bottom
                    CurrentSlashSign = heavyStep == 1 ? -1 : 1;
                }
                else
                {
                    bool reverseHeavy = (_heavySwingAlternator % 2) == 1;
                    _heavySwingAlternator++;
                    CurrentSwingVariant = 3;
                    CurrentSlashSign = reverseHeavy ? -1 : 1;
                }
            }
            else
            {
                _isHeavyAttack = false;
                _swingVariantCycle = (_swingVariantCycle + 1) % 3;
                if (_comboResetTimer > 0f)
                    _comboStep = (_comboStep + 1) % 3;
                else
                    _comboStep = 0;

                CurrentSwingVariant = _swingVariantCycle;
                CurrentSlashSign = CurrentSwingVariant == 1 ? -1 : 1;
                _comboResetTimer = 1.35f;
            }

            IsBlocking = false;
            _attackState = AttackSubState.Windup;
            _activeWindupDuration = heavy
                ? Mathf.Max(0.24f, windupDuration * 1.65f)
                : ((_comboStep > 0 && team == GladiatorTeam.Player) ? windupDuration * 0.80f : windupDuration);

            _subStateTimer = _activeWindupDuration;
            _hitTargetsThisSwing.Clear();
            AttackStarted?.Invoke();

            if (team == GladiatorTeam.Player)
                ArenaAudio.Instance?.PlaySwordSwing(transform.position, heavy || _comboStep == 1);

            return true;
        }

        public void ApplyStagger(float duration)
        {
            if (!IsAlive) return;
            _attackState = AttackSubState.None;
            _isHeavyAttack = false;
            _isSpecialAttack = false;
            IsBlocking = false;
            _staggerDuration = Mathf.Max(0.15f, duration);
            _staggerTimer = _staggerDuration;
            visuals?.SetWindupTelegraph(0f);
            visuals?.SetSlashTrailActive(false);
        }

        public void ApplyDamage(float rawDamage, GladiatorCombat attacker, Vector3 hitPoint, bool heavyAttack = false)
        {
            if (!IsAlive || _dodgeInvulnerable)
                return;

            if (attacker != null && attacker != this)
            {
                LastAttacker = attacker;
                LastDamagedTime = Time.time;
            }

            bool blocked = false;
            bool perfectParry = false;
            bool guardBroken = false;

            if (IsBlocking && attacker != null)
            {
                Vector3 toAttacker = attacker.transform.position - transform.position;
                toAttacker.y = 0f;
                if (toAttacker.sqrMagnitude > 0.0001f)
                {
                    float angle = Vector3.Angle(transform.forward, toAttacker.normalized);
                    if (angle <= 74f)
                    {
                        perfectParry = (Time.time - _blockStartTime) <= parryWindowSeconds;
                        // Player's [R] Special abilities shatter enemy shields even during enemy startup block!
                        if (attacker.IsSpecialAttack && team == GladiatorTeam.Enemy)
                            perfectParry = false;
                        if (heavyAttack && !perfectParry)
                        {
                            // Heavy attack SHATTERS normal guard!
                            guardBroken = true;
                            IsBlocking = false;
                        }
                        else
                        {
                            blocked = true;
                            if (!perfectParry)
                            {
                                CurrentStamina = Mathf.Max(0f, CurrentStamina - 16f);
                                _staminaRegenDelay = 0.65f;
                                StaminaChanged?.Invoke(CurrentStamina, maxStamina);
                                if (CurrentStamina <= 0.1f)
                                {
                                    guardBroken = true;
                                    blocked = false;
                                    IsBlocking = false;
                                }
                            }
                        }
                    }
                }
            }

            float finalDamage = blocked
                ? (perfectParry ? 0f : Mathf.Max(1f, Mathf.Round(rawDamage * blockDamageMultiplier)))
                : (guardBroken ? Mathf.Round(rawDamage * 0.70f) : rawDamage);

            CurrentHealth = Mathf.Max(0f, CurrentHealth - finalDamage);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            Damaged?.Invoke(finalDamage, blocked, hitPoint);

            bool involvesPlayer = (team == GladiatorTeam.Player) || (attacker != null && attacker.Team == GladiatorTeam.Player);
            bool isKillShot = CurrentHealth <= 0f;
            bool isHeavyHit = heavyAttack || guardBroken || isKillShot;

            Vector3 hitDir = Vector3.back;
            if (attacker != null)
            {
                Vector3 pushDir = transform.position - attacker.transform.position;
                pushDir.y = 0f;
                if (pushDir.sqrMagnitude > 0.001f)
                {
                    hitDir = pushDir.normalized;
                    bool softMultiSpecial = attacker.IsSpecialAttack && !isHeavyHit;
                    float kbForce = blocked ? 2.6f : (isHeavyHit ? 8.2f : (softMultiSpecial ? 1.6f : 5.8f));
                    _knockbackVelocity = hitDir * kbForce;
                }
            }

            int slashSide = attacker != null ? attacker.CurrentSlashSign : 1;
            motion?.TriggerImpactPunch(hitDir, blocked, isHeavyHit, slashSide);

            if (guardBroken)
            {
                visuals?.TriggerHitFlash(true);
                ArenaVfx.Instance?.PlayGuardBreakBurst(hitPoint);
                ArenaVfx.Instance?.PlayBloodSpray(hitPoint, hitDir, heavy: true);
                ArenaBloodSystem.Instance?.SpawnHitSplatter(transform.position, hitDir, heavy: true);
                ArenaAudio.Instance?.PlayGuardBreak(hitPoint);
                ArenaFeel.Instance?.TriggerCombatImpact(hitPoint, wasBlocked: false, heavy: true, involvesPlayer: involvesPlayer, perfectParry: false);
                if (involvesPlayer)
                    ArenaCrowd.Instance?.TriggerCheer(0.75f, bigCheer: false);

                DamagePopupManager.Instance?.SpawnPopup(
                    hitPoint,
                    $"KALKAN KIRILDI! -{Mathf.RoundToInt(finalDamage)}",
                    ArenaPalette.RageAccent,
                    involvesPlayer ? 1.24f : 0.85f,
                    0.90f);

                if (!isKillShot)
                    ApplyStagger(1.25f);
            }
            else if (blocked)
            {
                visuals?.TriggerBlockFlash(perfectParry);
                ArenaVfx.Instance?.PlayBlockSparks(hitPoint, perfectParry ? 24 : 16);
                ArenaAudio.Instance?.PlayShieldBlock(hitPoint, perfectParry);
                ArenaFeel.Instance?.TriggerCombatImpact(hitPoint, wasBlocked: true, heavy: false, involvesPlayer: involvesPlayer, perfectParry: perfectParry);

                if (perfectParry)
                {
                    RestoreStamina(35f);
                    if (involvesPlayer)
                        ArenaCrowd.Instance?.TriggerCheer(0.72f, bigCheer: false);
                    if (_parryShockwaveDamage > 0.1f)
                        TriggerParryShockwave();
                }

                if (DamagePopupManager.Instance != null)
                {
                    string lbl = perfectParry ? "SAVUŞTURMA!" : "BLOK";
                    Color col = perfectParry ? ArenaPalette.GoldAccent : ArenaPalette.BlockTint;
                    float sc = involvesPlayer ? (perfectParry ? 1.18f : 0.92f) : 0.72f;
                    DamagePopupManager.Instance.SpawnPopup(hitPoint, lbl, col, sc);
                }

                // Only a Perfect Parry briefly staggers the attacker — normal enemy blocks never stun-lock the player!
                if (attacker != null && perfectParry && !(attacker.IsSpecialAttack && team == GladiatorTeam.Enemy))
                {
                    float parryStaminaDrain = heavyAttack ? 65f : 55f;
                    attacker.DrainStamina(parryStaminaDrain, regenDelay: 1.55f);
                    attacker.ApplyStagger(0.48f);
                }
            }
            else
            {
                visuals?.TriggerHitFlash(isHeavyHit);
                ArenaVfx.Instance?.PlayFleshImpact(hitPoint, hitDir, isHeavyHit);
                ArenaBloodSystem.Instance?.SpawnHitSplatter(transform.position, hitDir, isHeavyHit);
                ArenaVfx.Instance?.PlaySandPuff(transform.position + Vector3.up * 0.1f, isHeavyHit ? 7 : 4);

                if (team == GladiatorTeam.Player)
                    ArenaAudio.Instance?.PlayPlayerHurt();
                else
                    ArenaAudio.Instance?.PlaySwordHit(hitPoint, isHeavyHit, isBoss);

                ArenaFeel.Instance?.TriggerCombatImpact(hitPoint, wasBlocked: false, heavy: isHeavyHit, involvesPlayer: involvesPlayer, perfectParry: false);

                if (DamagePopupManager.Instance != null)
                {
                    int dmgInt = Mathf.RoundToInt(finalDamage);
                    string lbl = isHeavyHit && !isKillShot ? $"-{dmgInt}!" : $"-{dmgInt}";
                    Color col = team == GladiatorTeam.Player
                        ? ArenaPalette.DangerBright
                        : (involvesPlayer ? ArenaPalette.GoldAccent : ArenaPalette.TextLight);
                    float sc = involvesPlayer ? (isHeavyHit ? 1.24f : 1.02f) : 0.76f;
                    DamagePopupManager.Instance.SpawnPopup(hitPoint, lbl, col, sc);
                }

                if (!isKillShot && team == GladiatorTeam.Enemy && (!isBoss || (attacker != null && attacker.IsSpecialAttack)))
                    ApplyStagger(isBoss ? 0.35f : (isHeavyHit ? 0.40f : 0.26f));
            }

            if (!blocked || guardBroken)
            {
                TryTriggerGearPop(hitDir, isHeavyHit || guardBroken, isKillShot, involvesPlayer);

                // Player roguelite upgrade procs on hit!
                if (attacker != null && attacker.Team == GladiatorTeam.Player)
                {
                    if (attacker._vampiricHealPerHit > 0.1f && attacker.IsAlive)
                        attacker.Heal(attacker._vampiricHealPerHit);
                    if (attacker._bleedMasterDps > 0.1f && (heavyAttack || attacker.IsSpecialAttack) && IsAlive)
                        ApplyBleed(3.0f, attacker._bleedMasterDps);
                }
            }

            attacker?.NotifyAttackLanded(this, blocked);

            if (isKillShot)
            {
                _attackState = AttackSubState.None;
                _isHeavyAttack = false;
                _isSpecialAttack = false;
                IsBlocking = false;
                _rootTimer = 0f;
                visuals?.SetWindupTelegraph(0f);
                visuals?.SetSlashTrailActive(false);
                motion?.TriggerDeathCollapse(hitDir);
                ArenaBloodSystem.Instance?.SpawnDeathPool(transform.position);
                ArenaCrowd.Instance?.TriggerCheer(0.95f, bigCheer: true);
                Died?.Invoke(this);
            }
        }

        private void TryTriggerGearPop(Vector3 hitDir, bool isBigHit, bool isKillShot, bool involvesPlayer)
        {
            if (visuals == null) return;

            bool poppedPauldron = false;
            if (visuals.HasPauldronAttached && (isBigHit || HealthNormalized < 0.62f || isKillShot))
            {
                if (visuals.TryPopPauldron(hitDir, out string pauldronLabel, out Vector3 popPos))
                {
                    poppedPauldron = true;
                    ArenaVfx.Instance?.PlayGearPopBurst(popPos);
                    ArenaAudio.Instance?.PlayGearClank(popPos, 0.95f);
                    if (involvesPlayer)
                    {
                        DamagePopupManager.Instance?.SpawnPopup(
                            popPos + Vector3.up * 0.35f,
                            pauldronLabel,
                            ArenaPalette.GoldAccent,
                            0.95f,
                            0.78f);
                    }
                }
            }

            // Avoid popping both pauldron and helmet on the exact same non-lethal swing so progression reads clearly!
            if (poppedPauldron && !isKillShot)
                return;

            if (visuals.HasHelmetAttached && ((isBigHit && HealthNormalized < 0.55f) || HealthNormalized < 0.36f || isKillShot))
            {
                if (visuals.TryPopHelmet(hitDir, out string helmetLabel, out Vector3 popPos))
                {
                    motion?.TriggerShockExpression(0.85f);
                    ArenaVfx.Instance?.PlayGearPopBurst(popPos);
                    ArenaAudio.Instance?.PlayGearClank(popPos, 1.0f);
                    if (involvesPlayer)
                    {
                        ArenaCrowd.Instance?.TriggerCheer(0.68f, bigCheer: false);
                        DamagePopupManager.Instance?.SpawnPopup(
                            popPos + Vector3.up * 0.42f,
                            helmetLabel,
                            ArenaPalette.GoldAccent,
                            1.14f,
                            0.88f);
                    }
                }
            }
        }

        private void TriggerParryShockwave()
        {
            Vector3 center = transform.position;
            ArenaVfx.Instance?.PlayShockwaveRing(center, 28);
            ArenaAudio.Instance?.PlayGroundSlam(center);
            DamagePopupManager.Instance?.SpawnPopup(center + Vector3.up * 2.0f, "SAVUŞTURMA ŞOKU!", ArenaPalette.GoldAccent, 1.18f, 0.82f);

            for (int i = 0; i < ActiveGladiators.Count; i++)
            {
                GladiatorCombat c = ActiveGladiators[i];
                if (c == null || c == this || !c.IsAlive || c.Team == team) continue;
                Vector3 diff = c.transform.position - center;
                diff.y = 0f;
                if (diff.magnitude <= 4.2f)
                {
                    Vector3 dir = diff.sqrMagnitude > 0.01f ? diff.normalized : transform.forward;
                    c.ApplyEnvironmentDamage(_parryShockwaveDamage, c.transform.position + Vector3.up * 1.1f, dir * 9.5f, $"-{Mathf.RoundToInt(_parryShockwaveDamage)} ŞOK!", ArenaPalette.GoldAccent, applyBlood: false, staggerDuration: 0.75f);
                }
            }
        }

        private void NotifyAttackLanded(GladiatorCombat victim, bool wasBlocked)
        {
            AttackLanded?.Invoke(victim, wasBlocked);
        }

        private void UpdateAttackState(float dt)
        {
            if (_attackState == AttackSubState.None)
            {
                visuals?.SetWindupTelegraph(0f);
                visuals?.SetSlashTrailActive(false);
                return;
            }

            _subStateTimer -= dt;

            if (_attackState == AttackSubState.Windup)
            {
                if (team == GladiatorTeam.Enemy || _isHeavyAttack || _isSpecialAttack)
                    visuals?.SetWindupTelegraph(AttackPhaseProgress);

                if (_subStateTimer <= 0f)
                {
                    _attackState = AttackSubState.Active;
                    _subStateTimer = _activeSwingDurationCurrent > 0.001f ? _activeSwingDurationCurrent : activeSwingDuration;
                    visuals?.SetWindupTelegraph(0f);
                    visuals?.SetSlashTrailActive(true, _isHeavyAttack || _comboStep == 1, _isSpecialAttack);

                    if (_isSpecialAttack)
                    {
                        _prevDashPos = transform.position;
                        if (weaponType == GladiatorWeaponType.SwordShield
                            || weaponType == GladiatorWeaponType.SpikedMace || weaponType == GladiatorWeaponType.CurvedSabre
                            || weaponType == GladiatorWeaponType.Katana)
                        {
                            ArenaAudio.Instance?.PlaySwordSwing(transform.position, true);
                            ArenaVfx.Instance?.PlaySandPuff(transform.position + Vector3.up * 0.1f, 10);
                        }
                    }
                    else if (team == GladiatorTeam.Enemy)
                    {
                        ArenaAudio.Instance?.PlaySwordSwing(transform.position, _isHeavyAttack || _comboStep == 1);
                    }
                }
            }
            else if (_attackState == AttackSubState.Active)
            {
                if (_isSpecialAttack)
                    EvaluateSpecialHits(dt);
                else
                    EvaluateMeleeHits();

                if (_subStateTimer <= 0f)
                {
                    _attackState = AttackSubState.Recovery;
                    _subStateTimer = _isSpecialAttack ? recoveryDuration * 1.10f : (_isHeavyAttack ? recoveryDuration * 1.25f : recoveryDuration);
                    visuals?.SetSlashTrailActive(false);
                }
            }
            else if (_attackState == AttackSubState.Recovery)
            {
                if (_subStateTimer <= 0f)
                {
                    bool wasHeavy = _isHeavyAttack || _isSpecialAttack;
                    _attackState = AttackSubState.None;
                    _isHeavyAttack = false;
                    _isSpecialAttack = false;
                    _activeSwingDurationCurrent = activeSwingDuration;
                    _cooldownTimer = (team == GladiatorTeam.Player && !wasHeavy && _comboStep == 0) ? (attackCooldown * 0.25f) : attackCooldown;
                }
            }
        }

        private void EvaluateSpecialHits(float dt)
        {
            Vector3 origin = transform.position;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            float rageMult = (IsRageActive ? 1.45f : 1.0f) * _damageBonusMult;
            TrySmashNearbyBarrels(origin, forward, weaponType == GladiatorWeaponType.GreatAxe ? 4.6f : 3.6f, 180f);

            switch (weaponType)
            {
                case GladiatorWeaponType.SwordShield:
                {
                    // KALKAN HÜCUMU: Forward swept shield bash charge — anti-tunneling segment check!
                    float dmg = Mathf.Round(26f * rageMult);
                    Vector3 segEnd = origin + forward * 1.90f;
                    for (int i = 0; i < ActiveGladiators.Count; i++)
                    {
                        GladiatorCombat candidate = ActiveGladiators[i];
                        if (candidate == null || candidate == this || !candidate.IsAlive || _hitTargetsThisSwing.Contains(candidate))
                            continue;

                        float distSeg = DistanceToSegmentXZ(candidate.transform.position, _prevDashPos, segEnd);
                        if (distSeg <= 1.55f)
                        {
                            _hitTargetsThisSwing.Add(candidate);
                            Vector3 hitPoint = candidate.transform.position + Vector3.up * 1.15f;
                            Vector3 toTarget = candidate.transform.position - _prevDashPos;
                            toTarget.y = 0f;
                            Vector3 pushDir = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : forward;
                            candidate.ApplyDamage(dmg, this, hitPoint, heavyAttack: true);
                            if (candidate.IsAlive)
                            {
                                candidate.ApplyExternalKnockback(pushDir * 13.8f);
                                candidate.ApplyStagger(1.35f);
                            }

                            if (!_specialImpactFired)
                            {
                                _specialImpactFired = true;
                                ArenaAudio.Instance?.PlayGroundSlam(hitPoint);
                                ArenaVfx.Instance?.PlayShockwaveRing(hitPoint, 24);
                            }
                        }
                    }
                    _prevDashPos = origin;
                    break;
                }

                case GladiatorWeaponType.GreatAxe:
                case GladiatorWeaponType.WarHammer:
                case GladiatorWeaponType.WarClub:
                {
                    // DEPREM BALTASI / YER SARSINTISI / KEMİK KIRAN: Explosive leaping 360° ground-slam shockwave!
                    if (!_specialImpactFired)
                    {
                        _specialImpactFired = true;
                        bool isHammer = weaponType == GladiatorWeaponType.WarHammer;
                        bool isClub = weaponType == GladiatorWeaponType.WarClub;
                        Vector3 slamCenter = origin + forward * (isHammer ? 1.30f : (isClub ? 1.25f : 1.15f));
                        ArenaAudio.Instance?.PlayGroundSlam(slamCenter);
                        ArenaVfx.Instance?.PlayShockwaveRing(slamCenter, isHammer ? 46 : (isClub ? 44 : 42));
                        ArenaFeel.Instance?.TriggerCombatImpact(slamCenter, wasBlocked: false, heavy: true, involvesPlayer: team == GladiatorTeam.Player, perfectParry: false);

                        float dmg = Mathf.Round((isHammer ? 38f : (isClub ? 39f : 40f)) * rageMult);
                        float slamRadius = isHammer ? 4.80f : (isClub ? 4.65f : 4.45f);
                        for (int i = 0; i < ActiveGladiators.Count; i++)
                        {
                            GladiatorCombat candidate = ActiveGladiators[i];
                            if (candidate == null || candidate == this || !candidate.IsAlive)
                                continue;

                            Vector3 toTarget = candidate.transform.position - slamCenter;
                            toTarget.y = 0f;
                            float dist = toTarget.magnitude;
                            if (dist <= slamRadius)
                            {
                                _hitTargetsThisSwing.Add(candidate);
                                Vector3 pushDir = dist > 0.01f ? (toTarget / dist) : forward;
                                Vector3 hitPoint = candidate.transform.position + Vector3.up * 1.10f;
                                candidate.ApplyDamage(dmg, this, hitPoint, heavyAttack: true);
                                if (candidate.IsAlive)
                                {
                                    candidate.ApplyExternalKnockback(pushDir * (isHammer ? 11.5f : (isClub ? 12.2f : 12.6f)));
                                    candidate.ApplyStagger(isClub ? 1.45f : 1.35f);
                                }
                            }
                        }
                    }
                    break;
                }

                case GladiatorWeaponType.DualBlades:
                {
                    // BIÇAK KASIRGASI: Rapid 4-tick 360° whirlwind flurry with bleed & final knockback!
                    _whirlwindTickTimer -= dt;
                    if (_whirlwindTickTimer <= 0f && _whirlwindTicksFired < 4)
                    {
                        _whirlwindTicksFired++;
                        _whirlwindTickTimer = 0.135f;
                        _hitTargetsThisSwing.Clear();
                        bool isFinalTick = _whirlwindTicksFired == 4;
                        float dmg = Mathf.Round((isFinalTick ? 15f : 11f) * rageMult);

                        ArenaAudio.Instance?.PlaySwordSwing(origin, isFinalTick);
                        ArenaVfx.Instance?.PlayWhirlwindBurst(origin);

                        for (int i = 0; i < ActiveGladiators.Count; i++)
                        {
                            GladiatorCombat candidate = ActiveGladiators[i];
                            if (candidate == null || candidate == this || !candidate.IsAlive)
                                continue;

                            Vector3 toTarget = candidate.transform.position - origin;
                            toTarget.y = 0f;
                            if (toTarget.magnitude <= 3.55f)
                            {
                                _hitTargetsThisSwing.Add(candidate);
                                Vector3 hitPoint = Vector3.Lerp(origin, candidate.transform.position, 0.70f) + Vector3.up * 1.05f;
                                candidate.ApplyDamage(dmg, this, hitPoint, heavyAttack: isFinalTick);
                                if (candidate.IsAlive && toTarget.sqrMagnitude > 0.01f)
                                    candidate.ApplyExternalKnockback(toTarget.normalized * (isFinalTick ? 6.5f : 1.8f));
                                if (isFinalTick && candidate.IsAlive)
                                {
                                    candidate.ApplyStagger(0.65f);
                                    candidate.ApplyBleed(2.5f, 4f);
                                }
                            }
                        }
                    }
                    break;
                }

                case GladiatorWeaponType.BattleStaff:
                {
                    // FIRTINA ASASI: Flowing 360° 3-tick wide staff sweep!
                    _whirlwindTickTimer -= dt;
                    if (_whirlwindTickTimer <= 0f && _whirlwindTicksFired < 3)
                    {
                        _whirlwindTicksFired++;
                        _whirlwindTickTimer = 0.17f;
                        _hitTargetsThisSwing.Clear();
                        bool isFinalTick = _whirlwindTicksFired == 3;
                        float dmg = Mathf.Round((isFinalTick ? 17f : 14f) * rageMult);

                        ArenaAudio.Instance?.PlaySwordSwing(origin, true);
                        ArenaVfx.Instance?.PlayWhirlwindBurst(origin);

                        for (int i = 0; i < ActiveGladiators.Count; i++)
                        {
                            GladiatorCombat candidate = ActiveGladiators[i];
                            if (candidate == null || candidate == this || !candidate.IsAlive)
                                continue;

                            Vector3 toTarget = candidate.transform.position - origin;
                            toTarget.y = 0f;
                            if (toTarget.magnitude <= 3.95f)
                            {
                                _hitTargetsThisSwing.Add(candidate);
                                Vector3 hitPoint = Vector3.Lerp(origin, candidate.transform.position, 0.72f) + Vector3.up * 1.12f;
                                candidate.ApplyDamage(dmg, this, hitPoint, heavyAttack: isFinalTick);
                                if (candidate.IsAlive && toTarget.sqrMagnitude > 0.01f)
                                    candidate.ApplyExternalKnockback(toTarget.normalized * (isFinalTick ? 7.2f : 3.4f));
                            }
                        }
                    }
                    break;
                }

                case GladiatorWeaponType.SpikedMace:
                {
                    // YILDIZ DARBESİ: Forward bone-crushing mace slam — heavy stun & guard break!
                    float dmg = Mathf.Round(30f * rageMult);
                    Vector3 segEnd = origin + forward * 1.95f;
                    for (int i = 0; i < ActiveGladiators.Count; i++)
                    {
                        GladiatorCombat candidate = ActiveGladiators[i];
                        if (candidate == null || candidate == this || !candidate.IsAlive || _hitTargetsThisSwing.Contains(candidate))
                            continue;

                        float distSeg = DistanceToSegmentXZ(candidate.transform.position, _prevDashPos, segEnd);
                        if (distSeg <= 1.55f)
                        {
                            _hitTargetsThisSwing.Add(candidate);
                            Vector3 hitPoint = candidate.transform.position + Vector3.up * 1.15f;
                            Vector3 toTarget = candidate.transform.position - _prevDashPos;
                            toTarget.y = 0f;
                            Vector3 pushDir = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : forward;
                            candidate.ApplyDamage(dmg, this, hitPoint, heavyAttack: true);
                            if (candidate.IsAlive)
                            {
                                candidate.ApplyExternalKnockback(pushDir * 10.5f);
                                candidate.ApplyStagger(1.15f);
                            }

                            if (!_specialImpactFired)
                            {
                                _specialImpactFired = true;
                                ArenaAudio.Instance?.PlayGroundSlam(hitPoint);
                                ArenaVfx.Instance?.PlayShockwaveRing(hitPoint, 22);
                            }
                        }
                    }
                    _prevDashPos = origin;
                    break;
                }

                case GladiatorWeaponType.CurvedSabre:
                {
                    // GÖLGE KESİĞİ: High-speed desert dash-slash slicing everyone along the path!
                    float dmg = Mathf.Round(32f * rageMult);
                    Vector3 segEnd = origin + forward * 2.35f;
                    for (int i = 0; i < ActiveGladiators.Count; i++)
                    {
                        GladiatorCombat candidate = ActiveGladiators[i];
                        if (candidate == null || candidate == this || !candidate.IsAlive || _hitTargetsThisSwing.Contains(candidate))
                            continue;

                        float distSeg = DistanceToSegmentXZ(candidate.transform.position, _prevDashPos, segEnd);
                        if (distSeg <= 1.45f)
                        {
                            _hitTargetsThisSwing.Add(candidate);
                            Vector3 hitPoint = candidate.transform.position + Vector3.up * 1.15f;
                            Vector3 toTarget = candidate.transform.position - _prevDashPos;
                            toTarget.y = 0f;
                            Vector3 pushDir = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : forward;
                            candidate.ApplyDamage(dmg, this, hitPoint, heavyAttack: true);
                            if (candidate.IsAlive)
                                candidate.ApplyStagger(0.85f);
                        }
                    }
                    _prevDashPos = origin;
                    break;
                }

                case GladiatorWeaponType.Katana:
                {
                    // IAIDO KESİĞİ: Blazing forward two-handed katana dash-slash with arterial bleed!
                    float dmg = Mathf.Round(34f * rageMult);
                    Vector3 segEnd = origin + forward * 2.75f;
                    for (int i = 0; i < ActiveGladiators.Count; i++)
                    {
                        GladiatorCombat candidate = ActiveGladiators[i];
                        if (candidate == null || candidate == this || !candidate.IsAlive || _hitTargetsThisSwing.Contains(candidate))
                            continue;

                        float distSeg = DistanceToSegmentXZ(candidate.transform.position, _prevDashPos, segEnd);
                        if (distSeg <= 1.55f)
                        {
                            _hitTargetsThisSwing.Add(candidate);
                            Vector3 hitPoint = candidate.transform.position + Vector3.up * 1.15f;
                            Vector3 toTarget = candidate.transform.position - _prevDashPos;
                            toTarget.y = 0f;
                            Vector3 pushDir = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : forward;
                            candidate.ApplyDamage(dmg, this, hitPoint, heavyAttack: true);
                            ArenaVfx.Instance?.PlayBloodSpray(hitPoint, pushDir, heavy: true);
                            ArenaBloodSystem.Instance?.SpawnHitSplatter(candidate.transform.position, pushDir, heavy: true);
                            if (candidate.IsAlive)
                            {
                                candidate.ApplyBleed(3.0f, 5f);
                                candidate.ApplyStagger(0.85f);
                            }
                        }
                    }
                    _prevDashPos = origin;
                    break;
                }

                case GladiatorWeaponType.HookSickle:
                {
                    // DEMİR KAPAN: Deploys an armed toothed iron bear trap onto the arena sand!
                    if (!_specialImpactFired)
                    {
                        _specialImpactFired = true;
                        Vector3 dropPos = origin + forward * 1.15f;
                        float trapDmg = Mathf.Round(26f * rageMult);
                        ArenaBearTrap.SpawnTrap(this, dropPos, trapDmg, rootDuration: 2.6f, bleedDps: 4f);
                        ArenaAudio.Instance?.PlayGearClank(dropPos + Vector3.up * 0.25f, 0.95f);
                        ArenaVfx.Instance?.PlaySandPuff(dropPos + Vector3.up * 0.10f, 8);
                    }
                    break;
                }
            }
        }

        private static float DistanceToSegmentXZ(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 p2 = new Vector2(p.x, p.z);
            Vector2 a2 = new Vector2(a.x, a.z);
            Vector2 b2 = new Vector2(b.x, b.z);
            Vector2 ab = b2 - a2;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f)
                return Vector2.Distance(p2, a2);
            float t = Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / lenSq);
            return Vector2.Distance(p2, a2 + ab * t);
        }

        private void EvaluateMeleeHits()
        {
            Vector3 origin = transform.position;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            float halfArc = attackArcDegrees * 0.5f;
            bool isComboFinisher = team == GladiatorTeam.Player && !_isHeavyAttack && _comboStep == 2;
            float dmg = _isHeavyAttack
                ? Mathf.Round(attackDamage * heavyDamageMultiplier)
                : (isComboFinisher ? Mathf.Round(attackDamage * 1.22f) : attackDamage);

            if (IsRageActive)
                dmg = Mathf.Round(dmg * 1.45f);
            dmg = Mathf.Round(dmg * _damageBonusMult);

            float effectiveRange = _isHeavyAttack ? attackRange + 0.35f : attackRange;
            TrySmashNearbyBarrels(origin, forward, effectiveRange + 0.45f, halfArc + 20f);

            for (int i = 0; i < ActiveGladiators.Count; i++)
            {
                GladiatorCombat candidate = ActiveGladiators[i];
                if (candidate == null || candidate == this || !candidate.IsAlive)
                    continue;
                if (_hitTargetsThisSwing.Contains(candidate))
                    continue;

                Vector3 toTarget = candidate.transform.position - origin;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                if (dist > effectiveRange)
                    continue;

                float angle = dist > 0.01f ? Vector3.Angle(forward, toTarget / dist) : 0f;
                if (angle <= halfArc)
                {
                    _hitTargetsThisSwing.Add(candidate);
                    Vector3 hitPoint = Vector3.Lerp(origin, candidate.transform.position, 0.65f) + Vector3.up * 1.18f;
                    candidate.ApplyDamage(dmg, this, hitPoint, _isHeavyAttack || isComboFinisher);

                    if (team == GladiatorTeam.Enemy)
                        break;
                }
            }
        }

        private void TrySmashNearbyBarrels(Vector3 origin, Vector3 forward, float range, float halfArcDeg)
        {
            var barrels = ArenaDestructibleBarrel.AllBarrels;
            for (int i = 0; i < barrels.Count; i++)
            {
                var barrel = barrels[i];
                if (barrel == null || !barrel.IsIntact) continue;
                Vector3 toBarrel = barrel.transform.position - origin;
                toBarrel.y = 0f;
                float dist = toBarrel.magnitude;
                if (dist > range + barrel.HitRadius) continue;
                float angle = dist > 0.01f ? Vector3.Angle(forward, toBarrel / dist) : 0f;
                if (angle <= halfArcDeg)
                    barrel.TrySmash(dist > 0.01f ? toBarrel / dist : forward, team == GladiatorTeam.Player);
            }
        }
    }
}
