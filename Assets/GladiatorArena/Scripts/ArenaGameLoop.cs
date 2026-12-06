using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GladiatorArena
{
    public enum RunState
    {
        Title,
        Playing,
        UpgradeChoice,
        Paused,
        Won,
        Lost
    }

    /// <summary>
    /// Single owner of the Gladiator Arena match state, enemy roster, per-target free-for-all
    /// attack coordination, and scene restart flow.
    /// </summary>
    public class ArenaGameLoop : MonoBehaviour
    {
        public static ArenaGameLoop Instance { get; private set; }

        private static bool s_AutoStartNextLoad;
        private static GladiatorCharacterId s_SelectedCharacter = GladiatorCharacterId.Marcus;
        private static GladiatorWeaponType s_SelectedPlayerWeapon = GladiatorWeaponType.SwordShield;

        public GladiatorCharacterId SelectedCharacter => s_SelectedCharacter;
        public GladiatorWeaponType SelectedPlayerWeapon => s_SelectedPlayerWeapon;
        public event Action<GladiatorCharacterId> PlayerCharacterChanged;
        public event Action<GladiatorWeaponType> PlayerWeaponChanged;

        public void StepCarousel(int delta)
        {
            int count = GladiatorRoster.All.Length;
            int nextIdx = (((int)s_SelectedCharacter + delta) % count + count) % count;
            SelectCharacter((GladiatorCharacterId)nextIdx);
        }

        public void SelectCharacter(GladiatorCharacterId id)
        {
            s_SelectedCharacter = id;
            GladiatorCharacterSpec spec = GladiatorRoster.Get(id);
            s_SelectedPlayerWeapon = spec.WeaponType;

            if (playerCombat != null)
            {
                playerCombat.ApplyCharacterSpec(spec, isPlayer: true);
                if (State == RunState.Title)
                {
                    playerCombat.GetComponent<GladiatorMotion>()?.TriggerSelectEmote();
                }
            }

            AssignSevenRivalNpcs(id, arrangeTitleShowcase: false);
            if (State == RunState.Title)
                ApplyTitleCarouselPositions();

            TotalEnemies = enemyCombats.Count;
            RemainingEnemies = CountAliveEnemies();
            EnemyCountChanged?.Invoke(RemainingEnemies, TotalEnemies);

            arenaAudio?.PlayUiClick();
            PlayerCharacterChanged?.Invoke(id);
            PlayerWeaponChanged?.Invoke(spec.WeaponType);
        }

        public void SelectPlayerWeapon(GladiatorWeaponType weapon)
        {
            for (int i = 0; i < GladiatorRoster.All.Length; i++)
            {
                if (GladiatorRoster.All[i].WeaponType == weapon)
                {
                    SelectCharacter(GladiatorRoster.All[i].Id);
                    return;
                }
            }
            s_SelectedPlayerWeapon = weapon;
            if (playerCombat != null)
                playerCombat.ApplyWeaponClass(weapon);
            arenaAudio?.PlayUiClick();
            PlayerWeaponChanged?.Invoke(weapon);
        }

        [Header("Scene References")]
        [SerializeField] private GladiatorCombat playerCombat;
        [SerializeField] private List<GladiatorCombat> enemyCombats = new List<GladiatorCombat>();
        [SerializeField] private ArenaAudio arenaAudio;
        [SerializeField] private ArenaVfx arenaVfx;
        [SerializeField] private ArenaFeel arenaFeel;

        [Header("Arena Settings")]
        [SerializeField] private float arenaRadius = 20.8f;
        [SerializeField] private int maxAttackersPerTarget = 2;
        [SerializeField] private int totalWaves = 3;

        // Maps each attacker AI to the target it currently holds an attack token against
        private readonly Dictionary<EnemyGladiatorAI, GladiatorCombat> _activeTokens = new Dictionary<EnemyGladiatorAI, GladiatorCombat>();
        private readonly List<EnemyGladiatorAI> _staleKeys = new List<EnemyGladiatorAI>();
        private readonly List<GameObject> _fallenCorpses = new List<GameObject>();
        private readonly List<ArenaUpgradeType> _appliedUpgrades = new List<ArenaUpgradeType>();
        private readonly ArenaUpgradeType[] _offeredUpgrades = new ArenaUpgradeType[3];

        // Pristine inactive enemy template cached at Start() before any combat damage/gear-pops occur!
        private Transform _waveTemplatesRoot;
        private GameObject _templateEnemyBase;
        private Transform _actorsParent;
        private Transform _northGate;
        private float _carouselAngleDeg;
        private float _carouselAngularVel;
        private bool _carouselInitialized;

        public RunState State { get; private set; } = RunState.Title;
        public float ArenaRadius => arenaRadius;
        public int CurrentWave { get; private set; } = 1;
        public int TotalWaves => totalWaves;
        public int TotalEnemies { get; private set; }
        public int RemainingEnemies { get; private set; }
        public int TotalEnemiesDefeated { get; private set; }
        public float ElapsedTime { get; private set; }
        public int HitsLanded { get; private set; }
        public int BlocksSucceeded { get; private set; }
        public GladiatorCombat PlayerCombat => playerCombat;
        public GladiatorCombat ActiveBoss { get; private set; }
        public IReadOnlyList<GladiatorCombat> EnemyCombats => enemyCombats;
        public IReadOnlyList<ArenaUpgradeType> AppliedUpgrades => _appliedUpgrades;
        public ArenaUpgradeType[] OfferedUpgrades => _offeredUpgrades;

        public event Action<RunState> StateChanged;
        public event Action<int, int> EnemyCountChanged;
        public event Action<int, int> WaveChanged;
        public event Action<ArenaUpgradeType[]> UpgradesOffered;

        public void ConfigureReferences(
            GladiatorCombat player,
            List<GladiatorCombat> enemies,
            ArenaAudio audio,
            ArenaVfx vfx,
            ArenaFeel feel)
        {
            playerCombat = player;
            enemyCombats = enemies ?? new List<GladiatorCombat>();
            arenaAudio = audio;
            arenaVfx = vfx;
            arenaFeel = feel;
        }

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            _activeTokens.Clear();

            // Ensure pooled world-space floating damage/parry popup manager exists
            if (DamagePopupManager.Instance == null && FindAnyObjectByType<DamagePopupManager>() == null)
            {
                var popGo = new GameObject("DamagePopupManager");
                popGo.transform.SetParent(transform.parent, false);
                popGo.AddComponent<DamagePopupManager>();
            }

            if (ArenaBloodSystem.Instance == null && FindAnyObjectByType<ArenaBloodSystem>() == null)
            {
                var bloodGo = new GameObject("ArenaBloodSystem");
                bloodGo.transform.SetParent(transform.parent, false);
                bloodGo.AddComponent<ArenaBloodSystem>();
            }

            if (ArenaHazardSystem.Instance == null && FindAnyObjectByType<ArenaHazardSystem>() == null)
            {
                var hazardGo = new GameObject("ArenaHazardSystem");
                hazardGo.transform.SetParent(transform.parent, false);
                hazardGo.AddComponent<ArenaHazardSystem>();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            UnsubscribeAll();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Start()
        {
            ResolveMissingReferences();
            CachePristineWaveTemplates();
            EnsureSevenNpcSlots();
            SubscribeCombatEvents();

            CurrentWave = 1;
            ActiveBoss = null;
            TotalEnemiesDefeated = 0;
            _appliedUpgrades.Clear();
            ElapsedTime = 0f;
            HitsLanded = 0;
            BlocksSucceeded = 0;

            bool shouldAutoStart = s_AutoStartNextLoad;
            s_AutoStartNextLoad = false;

            GladiatorCharacterSpec playerSpec = GladiatorRoster.Get(s_SelectedCharacter);
            s_SelectedPlayerWeapon = playerSpec.WeaponType;
            if (playerCombat != null)
            {
                playerCombat.ApplyCharacterSpec(playerSpec, isPlayer: true);
                if (!shouldAutoStart)
                    PositionActor(playerCombat.transform, new Vector3(0f, 0.02f, -6.2f), new Vector3(0f, 0f, -15f));
            }

            float stepDeg = 360f / Mathf.Max(1, GladiatorRoster.All.Length);
            AssignSevenRivalNpcs(s_SelectedCharacter, arrangeTitleShowcase: false);
            _carouselAngleDeg = -(int)s_SelectedCharacter * stepDeg;
            _carouselAngularVel = 0f;
            _carouselInitialized = true;
            if (!shouldAutoStart)
                ApplyTitleCarouselPositions();

            TotalEnemies = enemyCombats.Count;
            RemainingEnemies = CountAliveEnemies();

            WaveChanged?.Invoke(CurrentWave, TotalWaves);
            EnemyCountChanged?.Invoke(RemainingEnemies, TotalEnemies);
            PlayerCharacterChanged?.Invoke(s_SelectedCharacter);
            PlayerWeaponChanged?.Invoke(s_SelectedPlayerWeapon);

            if (shouldAutoStart)
            {
                ArrangeWaveOneCombatPositions();
                SetState(RunState.Playing);
            }
            else
            {
                SetState(RunState.Title);
            }
        }

        private void Update()
        {
            if (State == RunState.Playing)
            {
                ElapsedTime += Time.deltaTime;
            }
            else if (State == RunState.Title)
            {
                UpdateTitleCarousel(Time.deltaTime > 0f ? Time.deltaTime : Time.unscaledDeltaTime);
            }
        }

        private void UpdateTitleCarousel(float dt)
        {
            float stepDeg = 360f / Mathf.Max(1, GladiatorRoster.All.Length);
            float targetAngle = -(int)s_SelectedCharacter * stepDeg;
            if (!_carouselInitialized)
            {
                _carouselAngleDeg = targetAngle;
                _carouselInitialized = true;
            }
            else
            {
                _carouselAngleDeg = Mathf.SmoothDampAngle(_carouselAngleDeg, targetAngle, ref _carouselAngularVel, 0.22f, 540f, dt);
            }
            ApplyTitleCarouselPositions();
        }

        private void ApplyTitleCarouselPositions()
        {
            // Infinite 360° circular gladiator carousel: selected hero glides cleanly to front-center (0, 0.02, -6.1)
            // while all 7 rivals follow smoothly in unbroken circular order around the ring!
            Vector3 ringCenter = new Vector3(0f, 0.02f, 0.85f);
            const float radiusX = 7.45f;
            const float radiusZ = 6.95f;
            Vector3 lookCam = new Vector3(0f, 0f, -16f);

            if (playerCombat != null)
                PlaceCarouselActor(playerCombat, ringCenter, radiusX, radiusZ, lookCam);

            for (int i = 0; i < enemyCombats.Count; i++)
            {
                if (enemyCombats[i] != null)
                    PlaceCarouselActor(enemyCombats[i], ringCenter, radiusX, radiusZ, lookCam);
            }
        }

        private void PlaceCarouselActor(GladiatorCombat actor, Vector3 ringCenter, float rx, float rz, Vector3 lookCam)
        {
            float stepDeg = 360f / Mathf.Max(1, GladiatorRoster.All.Length);
            float slotDeg = (int)actor.CharacterId * stepDeg + _carouselAngleDeg;
            float rad = slotDeg * Mathf.Deg2Rad;
            // slotDeg == 0 => front-center (x = 0, z = center.z - rz = -6.10f)
            Vector3 pos = new Vector3(
                ringCenter.x + Mathf.Sin(rad) * rx,
                ringCenter.y,
                ringCenter.z - Mathf.Cos(rad) * rz);
            PositionActor(actor.transform, pos, lookCam);
        }

        private void ResolveMissingReferences()
        {
            if (arenaAudio == null) arenaAudio = FindAnyObjectByType<ArenaAudio>();
            if (arenaVfx == null) arenaVfx = FindAnyObjectByType<ArenaVfx>();
            if (arenaFeel == null) arenaFeel = FindAnyObjectByType<ArenaFeel>();

            if (playerCombat == null || enemyCombats == null || enemyCombats.Count == 0)
            {
                enemyCombats = new List<GladiatorCombat>();
                var all = FindObjectsByType<GladiatorCombat>();
                foreach (var c in all)
                {
                    if (c.Team == GladiatorTeam.Player)
                        playerCombat = c;
                    else
                        enemyCombats.Add(c);
                }
            }
        }

        private void SubscribeCombatEvents()
        {
            UnsubscribeAll();

            if (playerCombat != null)
            {
                playerCombat.Died += OnPlayerDied;
                playerCombat.Damaged += OnPlayerDamaged;
                playerCombat.AttackLanded += OnPlayerAttackLanded;
            }

            foreach (var enemy in enemyCombats)
            {
                if (enemy != null)
                    enemy.Died += OnEnemyDied;
            }
        }

        private void UnsubscribeAll()
        {
            if (playerCombat != null)
            {
                playerCombat.Died -= OnPlayerDied;
                playerCombat.Damaged -= OnPlayerDamaged;
                playerCombat.AttackLanded -= OnPlayerAttackLanded;
            }

            if (enemyCombats != null)
            {
                foreach (var enemy in enemyCombats)
                {
                    if (enemy != null)
                        enemy.Died -= OnEnemyDied;
                }
            }
        }

        private int CountAliveEnemies()
        {
            int count = 0;
            foreach (var e in enemyCombats)
            {
                if (e != null && e.IsAlive)
                    count++;
            }
            return count;
        }

        public void StartRun()
        {
            if (State != RunState.Title)
                return;

            ArenaBearTrap.ClearAllTraps();
            ArrangeWaveOneCombatPositions();
            arenaAudio?.PlayUiClick();
            SetState(RunState.Playing);
        }

        public void TogglePause()
        {
            if (State == RunState.Playing)
                Pause();
            else if (State == RunState.Paused)
                Resume();
        }

        public void Pause()
        {
            if (State != RunState.Playing)
                return;

            arenaAudio?.PlayUiClick();
            SetState(RunState.Paused);
        }

        public void Resume()
        {
            if (State != RunState.Paused)
                return;

            arenaAudio?.PlayUiClick();
            SetState(RunState.Playing);
        }

        public void Win()
        {
            if (State != RunState.Playing)
                return;

            SetState(RunState.Won);
            arenaAudio?.PlayVictoryFanfare();
            ArenaCrowd.Instance?.TriggerCheer(1.0f, bigCheer: true);
            arenaFeel?.TriggerMilestoneFlash();
            if (arenaVfx != null && playerCombat != null)
                arenaVfx.PlayVictoryConfetti(playerCombat.transform.position + Vector3.up * 2.2f);
        }

        public void Lose()
        {
            if (State != RunState.Playing)
                return;

            SetState(RunState.Lost);
            arenaAudio?.PlayDefeatSting();
            arenaFeel?.TriggerDamageFlash();
        }

        public void RestartToTitle()
        {
            arenaAudio?.PlayUiClick();
            s_AutoStartNextLoad = false;
            ReloadActiveScene();
        }

        public void RestartImmediate()
        {
            arenaAudio?.PlayUiClick();
            s_AutoStartNextLoad = true;
            ReloadActiveScene();
        }

        private void ReloadActiveScene()
        {
            Time.timeScale = 1f;
            _activeTokens.Clear();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public bool RequestAttackToken(EnemyGladiatorAI attacker, GladiatorCombat target)
        {
            if (attacker == null || target == null || !target.IsAlive || State != RunState.Playing)
                return false;

            PruneStaleTokens();

            if (_activeTokens.TryGetValue(attacker, out var existing) && existing == target)
                return true;

            int limit = (target.Team == GladiatorTeam.Player && RemainingEnemies >= 2)
                ? 1
                : maxAttackersPerTarget;

            int countOnTarget = 0;
            foreach (var kv in _activeTokens)
            {
                if (kv.Key != attacker && kv.Value == target)
                    countOnTarget++;
            }

            if (countOnTarget >= limit)
                return false;

            _activeTokens[attacker] = target;
            return true;
        }

        public void ReleaseAttackToken(EnemyGladiatorAI attacker)
        {
            if (attacker != null)
                _activeTokens.Remove(attacker);
        }

        private void PruneStaleTokens()
        {
            _staleKeys.Clear();
            foreach (var kv in _activeTokens)
            {
                if (kv.Key == null || !kv.Key.IsAlive || kv.Value == null || !kv.Value.IsAlive)
                    _staleKeys.Add(kv.Key);
            }
            for (int i = 0; i < _staleKeys.Count; i++)
                _activeTokens.Remove(_staleKeys[i]);
        }

        private void OnPlayerAttackLanded(GladiatorCombat target, bool wasBlocked)
        {
            if (!wasBlocked)
                HitsLanded++;
        }

        private void OnPlayerDamaged(float amount, bool wasBlocked, Vector3 hitPoint)
        {
            if (wasBlocked)
                BlocksSucceeded++;
            else
                arenaFeel?.TriggerDamageFlash();
        }

        private void OnPlayerDied(GladiatorCombat victim)
        {
            Lose();
        }

        private void CachePristineWaveTemplates()
        {
            var actorsGo = GameObject.Find("--- GLADIATORS ---");
            _actorsParent = actorsGo != null ? actorsGo.transform : null;

            var gateGo = GameObject.Find("NorthGate");
            _northGate = gateGo != null ? gateGo.transform : null;

            var rootGo = new GameObject("_WaveEnemyTemplates");
            rootGo.SetActive(false);
            _waveTemplatesRoot = rootGo.transform;

            for (int i = 0; i < enemyCombats.Count; i++)
            {
                if (enemyCombats[i] != null)
                {
                    _templateEnemyBase = CloneAsTemplate(enemyCombats[i].gameObject, "Template_GladiatorNPC");
                    break;
                }
            }
        }

        private void EnsureSevenNpcSlots()
        {
            enemyCombats.RemoveAll(e => e == null);
            if (_templateEnemyBase == null) return;

            int desiredRivals = Mathf.Max(1, GladiatorRoster.All.Length - 1);
            while (enemyCombats.Count < desiredRivals)
            {
                int idx = enemyCombats.Count + 1;
                var go = Instantiate(_templateEnemyBase, new Vector3(-6f + idx * 2f, 0.02f, 6f), Quaternion.identity, _actorsParent);
                go.name = $"EnemyGladiator_{idx}";
                go.SetActive(true);
                var comb = go.GetComponent<GladiatorCombat>();
                if (comb != null)
                    enemyCombats.Add(comb);
                else
                    Destroy(go);
            }

            while (enemyCombats.Count > desiredRivals)
            {
                int last = enemyCombats.Count - 1;
                var extra = enemyCombats[last];
                enemyCombats.RemoveAt(last);
                if (extra != null)
                    Destroy(extra.gameObject);
            }
        }

        private void AssignSevenRivalNpcs(GladiatorCharacterId excludedPlayer, bool arrangeTitleShowcase)
        {
            EnsureSevenNpcSlots();
            List<GladiatorCharacterSpec> rivals = GladiatorRoster.GetOtherSeven(excludedPlayer);

            for (int i = 0; i < rivals.Count && i < enemyCombats.Count; i++)
            {
                var enemy = enemyCombats[i];
                if (enemy == null) continue;

                GladiatorCharacterSpec spec = rivals[i];
                enemy.gameObject.name = $"Gladiator_NPC_{spec.DisplayName}";
                enemy.transform.localScale = Vector3.one;
                enemy.ApplyCharacterSpec(spec, isPlayer: false, waveStatMult: 1.0f, bossFlag: false);

                var ai = enemy.GetComponent<EnemyGladiatorAI>();
                ai?.ApplyCharacterAiTuning(spec);

                if (arrangeTitleShowcase)
                {
                    float t = rivals.Count > 1 ? (float)i / (rivals.Count - 1) : 0.5f;
                    float angDeg = Mathf.Lerp(-58f, 58f, t);
                    float angRad = angDeg * Mathf.Deg2Rad;
                    Vector3 showcasePos = new Vector3(Mathf.Sin(angRad) * 8.4f, 0.02f, 2.2f + Mathf.Cos(angRad) * 4.2f);
                    PositionActor(enemy.transform, showcasePos, new Vector3(0f, 0f, -15f));
                }
            }

            SubscribeCombatEvents();
        }

        private void ArrangeWaveOneCombatPositions()
        {
            if (playerCombat != null)
                PositionActor(playerCombat.transform, new Vector3(0f, 0.02f, -10.5f), Vector3.zero);

            int count = enemyCombats.Count;
            float ringRadius = Mathf.Max(10.5f, arenaRadius * 0.58f);
            for (int i = 0; i < count; i++)
            {
                var e = enemyCombats[i];
                if (e == null) continue;
                float t = count > 1 ? (float)i / (count - 1) : 0.5f;
                float angleDeg = Mathf.Lerp(-112f, 112f, t);
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(rad) * ringRadius, 0.02f, Mathf.Cos(rad) * ringRadius + 1.5f);
                PositionActor(e.transform, pos, Vector3.zero);
                e.Heal(e.MaxHealth);
            }
        }

        private static void PositionActor(Transform tr, Vector3 pos, Vector3 lookTarget)
        {
            if (tr == null) return;
            var cc = tr.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            tr.position = pos;
            Vector3 dir = lookTarget - pos;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                tr.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            if (cc != null) cc.enabled = true;
        }

        private GameObject CloneAsTemplate(GameObject src, string templateName)
        {
            var clone = Instantiate(src, _waveTemplatesRoot);
            clone.name = templateName;
            clone.SetActive(false);
            return clone;
        }

        private void BeginUpgradeChoice()
        {
            ArenaCrowd.Instance?.TriggerCheer(0.90f, bigCheer: true);
            arenaAudio?.PlayPickup(true);
            arenaFeel?.TriggerMilestoneFlash();

            // Roll 3 distinct random upgrades from the 6-upgrade pool
            var pool = new List<ArenaUpgradeType>
            {
                ArenaUpgradeType.VampiricStrikes,
                ArenaUpgradeType.LightningReflex,
                ArenaUpgradeType.ParryShockwave,
                ArenaUpgradeType.BleedMaster,
                ArenaUpgradeType.TitanMight,
                ArenaUpgradeType.StaminaFlow
            };

            for (int i = 0; i < 3; i++)
            {
                int idx = UnityEngine.Random.Range(0, pool.Count);
                _offeredUpgrades[i] = pool[idx];
                pool.RemoveAt(idx);
            }

            SetState(RunState.UpgradeChoice);
            UpgradesOffered?.Invoke(_offeredUpgrades);
        }

        public void SelectUpgrade(int slotIndex)
        {
            if (State != RunState.UpgradeChoice || slotIndex < 0 || slotIndex >= _offeredUpgrades.Length)
                return;

            ArenaUpgradeType chosen = _offeredUpgrades[slotIndex];
            _appliedUpgrades.Add(chosen);

            if (playerCombat != null)
            {
                playerCombat.ApplyUpgrade(chosen);
                playerCombat.Heal(25f);
                playerCombat.RestoreStamina(100f);
                playerCombat.ResetSpecialCooldown();
                DamagePopupManager.Instance?.SpawnPopup(
                    playerCombat.transform.position + Vector3.up * 2.2f,
                    $"+{GladiatorCombat.GetUpgradeTitle(chosen)}!",
                    ArenaPalette.GoldAccent,
                    1.28f,
                    1.05f);
            }

            arenaAudio?.PlayPickup(true);
            arenaAudio?.PlayWaveHorn();
            ArenaCrowd.Instance?.TriggerCheer(0.95f, bigCheer: true);

            CurrentWave++;
            SpawnWave(CurrentWave);
            SetState(RunState.Playing);
        }

        private void SpawnWave(int waveNumber)
        {
            // Preserve fallen gladiators on the arena sand across waves so the battlefield feels earned & epic!
            for (int i = enemyCombats.Count - 1; i >= 0; i--)
            {
                var old = enemyCombats[i];
                if (old != null)
                {
                    old.Died -= OnEnemyDied;
                    if (!old.IsAlive)
                    {
                        FreezeFallenCorpse(old);
                    }
                    else
                    {
                        Destroy(old.gameObject);
                    }
                }
            }
            enemyCombats.Clear();
            _activeTokens.Clear();
            ActiveBoss = null;

            ArenaBearTrap.ClearAllTraps();
            // Respawn smashable wooden barrels for fresh wave supplies!
            ArenaDestructibleBarrel.RespawnAllBarrels();

            Vector3 gatePos = _northGate != null ? _northGate.position : new Vector3(0f, 0f, arenaRadius + 0.6f);
            ArenaVfx.Instance?.PlaySandPuff(new Vector3(gatePos.x, 0.35f, gatePos.z - 2.4f), 26);

            List<GladiatorCharacterSpec> rivals = GladiatorRoster.GetOtherSeven(s_SelectedCharacter);
            float ringR = Mathf.Max(12f, arenaRadius * 0.66f);

            if (waveNumber == 2)
            {
                for (int i = 0; i < rivals.Count; i++)
                {
                    float t = rivals.Count > 1 ? (float)i / (rivals.Count - 1) : 0.5f;
                    float rad = Mathf.Lerp(-82f, 82f, t) * Mathf.Deg2Rad;
                    Vector3 spawnPos = new Vector3(Mathf.Sin(rad) * ringR, 0.02f, Mathf.Cos(rad) * ringR + 1.0f);
                    GladiatorCharacterSpec spec = rivals[i];
                    SpawnFromCharacterSpec(spec, $"Veteran_{spec.DisplayName}", $"Kıdemli {spec.DisplayName}", spawnPos, 180f, 1.18f, 1.0f, isBoss: false);
                }

                DamagePopupManager.Instance?.SpawnPopup(new Vector3(0f, 2.8f, 9.0f), $"DALGA 2 BAŞLIYOR! ({rivals.Count} KIDEMLİ)", ArenaPalette.GoldAccent, 1.45f, 1.35f);
            }
            else
            {
                // WAVE 3 — FINAL BOSS WAVE: Heavy rival returns as GIANT ARENA CHAMPION + ELITE RIVALS!
                int bossIdx = 0;
                float bestHp = -1f;
                for (int i = 0; i < rivals.Count; i++)
                {
                    if (rivals[i].MaxHealth > bestHp)
                    {
                        bestHp = rivals[i].MaxHealth;
                        bossIdx = i;
                    }
                }

                GladiatorCharacterSpec bossSpec = rivals[bossIdx];
                GladiatorCombat boss = SpawnFromCharacterSpec(
                    bossSpec,
                    $"Boss_{bossSpec.DisplayName}",
                    $"ŞAMPİYON {bossSpec.DisplayName.ToUpperInvariant()}",
                    new Vector3(0f, 0.02f, ringR + 1.2f),
                    180f,
                    1.35f,
                    1.32f,
                    isBoss: true);
                ActiveBoss = boss;

                int guardSlot = 0;
                int guardTotal = Mathf.Max(1, rivals.Count - 2);
                for (int i = 0; i < rivals.Count; i++)
                {
                    if (i == bossIdx) continue;
                    float t = (float)guardSlot / guardTotal;
                    float rad = Mathf.Lerp(-86f, 86f, t) * Mathf.Deg2Rad;
                    if (Mathf.Abs(rad) < 0.25f) rad += rad >= 0f ? 0.28f : -0.28f;
                    Vector3 guardPos = new Vector3(Mathf.Sin(rad) * (ringR - 1.2f), 0.02f, Mathf.Cos(rad) * (ringR - 1.2f));
                    GladiatorCharacterSpec spec = rivals[i];
                    SpawnFromCharacterSpec(spec, $"Elite_{spec.DisplayName}", $"Elit {spec.DisplayName}", guardPos, 180f, 1.26f, 1.04f, isBoss: false);
                    guardSlot++;
                }

                DamagePopupManager.Instance?.SpawnPopup(new Vector3(0f, 3.3f, 8.8f), $"FİNAL: ŞAMPİYON {bossSpec.DisplayName.ToUpperInvariant()}!", ArenaPalette.DangerBright, 1.55f, 1.55f);
            }

            TotalEnemies = enemyCombats.Count;
            RemainingEnemies = CountAliveEnemies();
            WaveChanged?.Invoke(CurrentWave, TotalWaves);
            EnemyCountChanged?.Invoke(RemainingEnemies, TotalEnemies);
        }

        private void FreezeFallenCorpse(GladiatorCombat fallen)
        {
            if (fallen == null) return;
            GameObject go = fallen.gameObject;
            go.name = $"Fallen_{fallen.DisplayName}";

            var ai = go.GetComponent<EnemyGladiatorAI>();
            if (ai != null) ai.enabled = false;

            var cc = go.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            var cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) cols[i].enabled = false;
            }

            var hb = go.GetComponentInChildren<EnemyHealthBar>(true);
            if (hb != null) hb.gameObject.SetActive(false);

            fallen.enabled = false;

            _fallenCorpses.Add(go);
            // Safety cap so even very long sessions stay crisp & fast
            while (_fallenCorpses.Count > 28)
            {
                var oldest = _fallenCorpses[0];
                _fallenCorpses.RemoveAt(0);
                if (oldest != null) Destroy(oldest);
            }
        }

        private GladiatorCombat SpawnFromCharacterSpec(
            GladiatorCharacterSpec spec,
            string objName,
            string displayTitle,
            Vector3 spawnPos,
            float yawDeg,
            float waveStatMult,
            float uniformScale,
            bool isBoss)
        {
            if (_templateEnemyBase == null) return null;

            GameObject go = Instantiate(_templateEnemyBase, spawnPos, Quaternion.Euler(0f, yawDeg, 0f), _actorsParent);
            go.name = objName;
            go.transform.localScale = Vector3.one * uniformScale;

            var cc = go.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
                go.transform.position = spawnPos;
                cc.enabled = true;
            }

            go.SetActive(true);

            var combat = go.GetComponent<GladiatorCombat>();
            if (combat != null)
            {
                combat.ApplyCharacterSpec(spec, isPlayer: false, waveStatMult: waveStatMult, bossFlag: isBoss, titleOverride: displayTitle);
                combat.Died += OnEnemyDied;
                enemyCombats.Add(combat);

                var ai = go.GetComponent<EnemyGladiatorAI>();
                ai?.ApplyCharacterAiTuning(spec);

                if (isBoss)
                {
                    var vis = go.GetComponent<GladiatorVisuals>();
                    vis?.SetRageVisual(true);
                }
            }

            ArenaVfx.Instance?.PlaySandPuff(spawnPos + Vector3.up * 0.15f, isBoss ? 14 : 6);
            return combat;
        }

        private void OnEnemyDied(GladiatorCombat victim)
        {
            var ai = victim != null ? victim.GetComponent<EnemyGladiatorAI>() : null;
            ReleaseAttackToken(ai);

            TotalEnemiesDefeated++;
            if (victim == ActiveBoss)
                ActiveBoss = null;

            RemainingEnemies = CountAliveEnemies();
            EnemyCountChanged?.Invoke(RemainingEnemies, TotalEnemies);
            arenaAudio?.PlayEnemyDefeat(victim != null ? victim.transform.position : Vector3.zero);

            if (RemainingEnemies <= 0 && State == RunState.Playing)
            {
                if (CurrentWave < TotalWaves)
                    BeginUpgradeChoice();
                else
                    Win();
            }
        }

        private void SetState(RunState next)
        {
            State = next;

            if (next == RunState.Paused || next == RunState.UpgradeChoice)
            {
                arenaFeel?.CancelHitStop();
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = 1f;
                if (next == RunState.Title)
                    ArenaBearTrap.ClearAllTraps();
            }

            arenaAudio?.SetPausedDuck(next == RunState.Paused || next == RunState.UpgradeChoice);
            ApplyCursorState(next);
            StateChanged?.Invoke(next);
        }

        private static void ApplyCursorState(RunState state)
        {
            if (state == RunState.Playing)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }
}
