using System.Collections;
using TMPro;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Palette-strict uGUI + TMP shell for Gladiator Arena:
    /// Title screen with live 4-class Weapon Selector, Gameplay HUD (animated Health + Stamina bars,
    /// Block/Rage badges, Lock-On target banner, rival count & timer), Pause menu with volume sliders,
    /// Victory/Defeat end screen, and 0.3s fade/flash overlays.
    /// </summary>
    public class ArenaUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject upgradePanel;
        [SerializeField] private GameObject endPanel;
        [SerializeField] private RectTransform endCardRect;

        [Header("Title Elements")]
        [SerializeField] private TextMeshProUGUI titlePromptText;
        [SerializeField] private UnityEngine.UI.Button startButton;
        [SerializeField] private UnityEngine.UI.Button[] weaponButtons;
        [SerializeField] private TextMeshProUGUI weaponDescLabel;

        [Header("HUD Elements")]
        [SerializeField] private UnityEngine.UI.Image playerHealthFill;
        [SerializeField] private TextMeshProUGUI playerHealthLabel;
        [SerializeField] private UnityEngine.UI.Image playerStaminaFill;
        [SerializeField] private TextMeshProUGUI enemiesLabel;
        [SerializeField] private TextMeshProUGUI timerLabel;
        [SerializeField] private GameObject blockBadge;
        [SerializeField] private GameObject rageBadge;
        [SerializeField] private TextMeshProUGUI rageBadgeText;
        [SerializeField] private GameObject lockOnCard;
        [SerializeField] private TextMeshProUGUI lockOnNameText;
        [SerializeField] private UnityEngine.UI.Image lockOnHpFill;
        [SerializeField] private GameObject specialCard;
        [SerializeField] private TextMeshProUGUI specialNameLabel;
        [SerializeField] private TextMeshProUGUI specialStatusLabel;
        [SerializeField] private UnityEngine.UI.Image specialCooldownFill;
        [SerializeField] private TextMeshProUGUI waveLabel;
        [SerializeField] private GameObject bossBarCard;
        [SerializeField] private TextMeshProUGUI bossNameLabel;
        [SerializeField] private UnityEngine.UI.Image bossHpFill;

        [Header("Upgrade Choice Elements")]
        [SerializeField] private UnityEngine.UI.Button[] upgradeButtons;
        [SerializeField] private TextMeshProUGUI[] upgradeTitleLabels;
        [SerializeField] private TextMeshProUGUI[] upgradeDescLabels;

        [Header("Pause Elements")]
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseRestartButton;
        [SerializeField] private UnityEngine.UI.Button pauseTitleButton;
        [SerializeField] private UnityEngine.UI.Slider musicSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxSlider;

        [Header("End Elements")]
        [SerializeField] private TextMeshProUGUI endTitleText;
        [SerializeField] private TextMeshProUGUI endStatsText;
        [SerializeField] private UnityEngine.UI.Button endRestartButton;
        [SerializeField] private UnityEngine.UI.Button endTitleButton;

        [Header("Overlays")]
        [SerializeField] private UnityEngine.UI.Image fadeOverlay;
        [SerializeField] private UnityEngine.UI.Image flashOverlay;

        private Coroutine _healthTween;
        private Coroutine _fadeTween;
        private Coroutine _flashTween;
        private Coroutine _endPopTween;
        private float _displayedHpFill = 1f;
        private float _displayedStaminaFill = 1f;
        private float _targetStaminaFill = 1f;
        private GladiatorCombat _playerCombat;
        private PlayerGladiatorController _playerController;
        private bool _hasShownInitialState;
        private UnityEngine.UI.Image _heroEmblemBg;
        private TextMeshProUGUI _heroEmblemInitials;
        private UnityEngine.UI.Button _carouselPrevBtn;
        private UnityEngine.UI.Button _carouselNextBtn;
        private bool _isDraggingCarousel;
        private float _carouselDragStartX;
        private float _carouselScrollCooldown;

        public UnityEngine.UI.Image PlayerHealthFill => playerHealthFill;
        public UnityEngine.UI.Image PlayerStaminaFill => playerStaminaFill;
        public GameObject TitlePanel => titlePanel;
        public GameObject HudPanel => hudPanel;
        public GameObject PausePanel => pausePanel;
        public GameObject EndPanel => endPanel;
        public GameObject LockOnCard => lockOnCard;
        public GameObject SpecialCard => specialCard;
        public TextMeshProUGUI SpecialNameLabel => specialNameLabel;
        public TextMeshProUGUI SpecialStatusLabel => specialStatusLabel;
        public UnityEngine.UI.Image SpecialCooldownFill => specialCooldownFill;
        public GameObject UpgradePanel => upgradePanel;
        public GameObject BossBarCard => bossBarCard;
        public TextMeshProUGUI WaveLabel => waveLabel;

        public void ConfigureSpecialHud(GameObject card, TextMeshProUGUI nameLbl, TextMeshProUGUI statusLbl, UnityEngine.UI.Image fillImg)
        {
            specialCard = card;
            specialNameLabel = nameLbl;
            specialStatusLabel = statusLbl;
            specialCooldownFill = fillImg;
        }

        public void ConfigureWaveAndUpgradeUi(
            TextMeshProUGUI waveTxt,
            GameObject bossCard,
            TextMeshProUGUI bossTxt,
            UnityEngine.UI.Image bossFill,
            GameObject upgPanel,
            UnityEngine.UI.Button[] upgBtns,
            TextMeshProUGUI[] upgTitles,
            TextMeshProUGUI[] upgDescs)
        {
            waveLabel = waveTxt;
            bossBarCard = bossCard;
            bossNameLabel = bossTxt;
            bossHpFill = bossFill;
            upgradePanel = upgPanel;
            upgradeButtons = upgBtns;
            upgradeTitleLabels = upgTitles;
            upgradeDescLabels = upgDescs;
        }

        public void ConfigureReferences(
            GameObject titleP,
            GameObject hudP,
            GameObject pauseP,
            GameObject endP,
            RectTransform endCard,
            TextMeshProUGUI promptTxt,
            UnityEngine.UI.Button startBtn,
            UnityEngine.UI.Button[] weaponBtns,
            TextMeshProUGUI weaponDesc,
            UnityEngine.UI.Image hpFill,
            TextMeshProUGUI hpLabel,
            UnityEngine.UI.Image stamFill,
            TextMeshProUGUI enemiesTxt,
            TextMeshProUGUI timerTxt,
            GameObject blockBdg,
            GameObject rageBdg,
            TextMeshProUGUI rageBdgTxt,
            GameObject lockCard,
            TextMeshProUGUI lockName,
            UnityEngine.UI.Image lockHp,
            UnityEngine.UI.Button resumeBtn,
            UnityEngine.UI.Button pauseRestartBtn,
            UnityEngine.UI.Button pauseTitleBtn,
            UnityEngine.UI.Slider musicSld,
            UnityEngine.UI.Slider sfxSld,
            TextMeshProUGUI endTitleTxt,
            TextMeshProUGUI endStatsTxt,
            UnityEngine.UI.Button endRestartBtn,
            UnityEngine.UI.Button endTitleBtn,
            UnityEngine.UI.Image fadeImg,
            UnityEngine.UI.Image flashImg)
        {
            titlePanel = titleP;
            hudPanel = hudP;
            pausePanel = pauseP;
            endPanel = endP;
            endCardRect = endCard;
            titlePromptText = promptTxt;
            startButton = startBtn;
            weaponButtons = weaponBtns;
            weaponDescLabel = weaponDesc;
            playerHealthFill = hpFill;
            playerHealthLabel = hpLabel;
            playerStaminaFill = stamFill;
            enemiesLabel = enemiesTxt;
            timerLabel = timerTxt;
            blockBadge = blockBdg;
            rageBadge = rageBdg;
            rageBadgeText = rageBdgTxt;
            lockOnCard = lockCard;
            lockOnNameText = lockName;
            lockOnHpFill = lockHp;
            resumeButton = resumeBtn;
            pauseRestartButton = pauseRestartBtn;
            pauseTitleButton = pauseTitleBtn;
            musicSlider = musicSld;
            sfxSlider = sfxSld;
            endTitleText = endTitleTxt;
            endStatsText = endStatsTxt;
            endRestartButton = endRestartBtn;
            endTitleButton = endTitleBtn;
            fadeOverlay = fadeImg;
            flashOverlay = flashImg;
        }

        private void Start()
        {
            ApplyHeroicFigmaTheme();
            EnsureBarSprites();
            WireButtonsAndSliders();

            var loop = ArenaGameLoop.Instance;
            if (loop != null)
            {
                loop.StateChanged += OnStateChanged;
                loop.EnemyCountChanged += OnEnemyCountChanged;
                loop.WaveChanged += OnWaveChanged;
                loop.UpgradesOffered += OnUpgradesOffered;
                loop.PlayerCharacterChanged += OnCharacterSelected;
                loop.PlayerWeaponChanged += OnWeaponSelected;
                _playerCombat = loop.PlayerCombat;
                if (_playerCombat != null)
                {
                    _playerController = _playerCombat.GetComponent<PlayerGladiatorController>();
                    _playerCombat.HealthChanged += OnPlayerHealthChanged;
                    _playerCombat.StaminaChanged += OnPlayerStaminaChanged;
                    UpdateHealthImmediate(_playerCombat.CurrentHealth, _playerCombat.MaxHealth);
                    _displayedStaminaFill = _playerCombat.StaminaNormalized;
                    _targetStaminaFill = _displayedStaminaFill;
                    if (playerStaminaFill != null) playerStaminaFill.fillAmount = _displayedStaminaFill;
                }

                OnWaveChanged(loop.CurrentWave, loop.TotalWaves);
                OnEnemyCountChanged(loop.RemainingEnemies, loop.TotalEnemies);
                OnCharacterSelected(loop.SelectedCharacter);
                ApplyPanelsForState(loop.State, animateTransition: false);
                _hasShownInitialState = true;
            }

            if (ArenaFeel.Instance != null)
                ArenaFeel.Instance.FlashRequested += OnFlashRequested;

            if (fadeOverlay != null)
            {
                fadeOverlay.raycastTarget = false;
                fadeOverlay.color = ArenaPalette.WithAlpha(ArenaPalette.ShadowDark, 0.85f);
                StartFadeTo(0f, 0.35f);
            }

            if (flashOverlay != null)
            {
                flashOverlay.raycastTarget = false;
                flashOverlay.color = ArenaPalette.ClearOf(ArenaPalette.GoldAccent);
            }
        }

        private void OnDestroy()
        {
            if (ArenaGameLoop.Instance != null)
            {
                ArenaGameLoop.Instance.StateChanged -= OnStateChanged;
                ArenaGameLoop.Instance.EnemyCountChanged -= OnEnemyCountChanged;
                ArenaGameLoop.Instance.WaveChanged -= OnWaveChanged;
                ArenaGameLoop.Instance.UpgradesOffered -= OnUpgradesOffered;
                ArenaGameLoop.Instance.PlayerCharacterChanged -= OnCharacterSelected;
                ArenaGameLoop.Instance.PlayerWeaponChanged -= OnWeaponSelected;
            }

            if (_playerCombat != null)
            {
                _playerCombat.HealthChanged -= OnPlayerHealthChanged;
                _playerCombat.StaminaChanged -= OnPlayerStaminaChanged;
            }

            if (ArenaFeel.Instance != null)
                ArenaFeel.Instance.FlashRequested -= OnFlashRequested;
        }

        private void Update()
        {
            var loop = ArenaGameLoop.Instance;
            if (loop == null) return;

            if (loop.State == RunState.Title)
            {
                if (titlePromptText != null)
                {
                    float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 3.4f);
                    titlePromptText.color = ArenaPalette.WithAlpha(ArenaPalette.TextLight, pulse);
                }
                HandleTitleCarouselPointerInput(loop);
            }
            else if (loop.State == RunState.Playing)
            {
                if (timerLabel != null)
                    timerLabel.text = FormatTime(loop.ElapsedTime);

                if (playerStaminaFill != null)
                {
                    _displayedStaminaFill = Mathf.MoveTowards(_displayedStaminaFill, _targetStaminaFill, Time.unscaledDeltaTime * 3.8f);
                    playerStaminaFill.fillAmount = _displayedStaminaFill;
                }

                if (_playerCombat != null)
                {
                    if (blockBadge != null)
                        blockBadge.SetActive(_playerCombat.IsBlocking);

                    if (rageBadge != null)
                    {
                        bool raging = _playerCombat.IsRageActive;
                        rageBadge.SetActive(raging);
                        if (raging && rageBadgeText != null)
                            rageBadgeText.text = $"ÖFKE +45%  {_playerCombat.RageRemaining:F1}s";
                    }
                }

                UpdateLockOnHud();
                UpdateSpecialHud();
                UpdateBossHud(loop);
            }
        }

        private void UpdateBossHud(ArenaGameLoop loop)
        {
            if (bossBarCard == null) return;
            var boss = loop != null ? loop.ActiveBoss : null;
            bool show = boss != null && boss.IsAlive;
            bossBarCard.SetActive(show);
            if (!show) return;

            if (bossNameLabel != null)
                bossNameLabel.text = $"{boss.DisplayName}   ({Mathf.CeilToInt(boss.CurrentHealth)} / {Mathf.CeilToInt(boss.MaxHealth)})";
            if (bossHpFill != null)
                bossHpFill.fillAmount = boss.HealthNormalized;
        }

        private void UpdateSpecialHud()
        {
            if (specialCard == null || _playerCombat == null) return;
            specialCard.SetActive(true);

            if (specialNameLabel != null)
                specialNameLabel.text = _playerCombat.SpecialAbilityName;

            bool ready = _playerCombat.IsSpecialReady;
            if (specialCooldownFill != null)
            {
                specialCooldownFill.fillAmount = _playerCombat.SpecialReadyNormalized;
                specialCooldownFill.color = ready ? ArenaPalette.GoldAccent : ArenaPalette.BlockTint;
            }

            if (specialStatusLabel != null)
            {
                specialStatusLabel.text = ready ? "HAZIR" : $"{_playerCombat.SpecialCooldownRemaining:F1}s";
                specialStatusLabel.color = ready ? ArenaPalette.StaminaFill : ArenaPalette.TextMuted;
            }
        }

        private void UpdateLockOnHud()
        {
            if (lockOnCard == null) return;
            var locked = _playerController != null ? _playerController.LockedTarget : null;
            bool show = locked != null && locked.IsAlive;
            lockOnCard.SetActive(show);
            if (!show) return;

            if (lockOnNameText != null)
                lockOnNameText.text = $"HEDEF: {locked.DisplayName.ToUpperInvariant()}  ({Mathf.CeilToInt(locked.CurrentHealth)} / {Mathf.CeilToInt(locked.MaxHealth)})";
            if (lockOnHpFill != null)
                lockOnHpFill.fillAmount = locked.HealthNormalized;
        }

        private void EnsureBarSprites()
        {
            SetupFilledImage(playerHealthFill);
            SetupFilledImage(playerStaminaFill);
            SetupFilledImage(lockOnHpFill);
            SetupFilledImage(specialCooldownFill);
            SetupFilledImage(bossHpFill);
        }

        private static void SetupFilledImage(UnityEngine.UI.Image img)
        {
            if (img == null) return;
            img.sprite = ArenaPalette.GetGlossyBarSprite();
            img.type = UnityEngine.UI.Image.Type.Filled;
            img.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            img.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
        }

        /// <summary>
        /// Applies the Figma-designed "Sunlit Roman Bronze & Obsidian" visual system across all uGUI HUD & Title panels:
        /// 9-sliced rounded obsidian glass cards, gilded bronze borders, drop shadows, glossy vital gauges,
        /// dynamic character emblem medallion, icon badges, and high-contrast typography.
        /// Preserves all existing serialized ArenaUI references in-place.
        /// </summary>
        public void ApplyHeroicFigmaTheme()
        {
            Sprite pillSprite = ArenaPalette.GetFullPillSprite();
            Sprite pillBorder = ArenaPalette.GetFullPillBorderSprite();
            Sprite softPanel = ArenaPalette.GetRoundedPanelSprite();
            Sprite softBorder = ArenaPalette.GetRoundedBorderSprite();
            Sprite circleSprite = ArenaPalette.GetCircleSprite();
            Sprite barSprite = ArenaPalette.GetGlossyBarSprite();

            Color glassBg = ArenaPalette.WithAlpha(ArenaPalette.PanelBg, 0.86f);
            Color glassRim = ArenaPalette.WithAlpha(ArenaPalette.GoldAccent, 0.56f);

            // 1. MODERN AIRY SOFT-PILL GAMEPLAY HUD (compact, light, eye-friendly, zero sharp corners!)
            if (hudPanel != null)
            {
                Transform hpCard = hudPanel.transform.Find("PlayerHealthCard");
                if (hpCard != null)
                {
                    StyleCardPanel(hpCard, pillSprite, pillBorder, glassBg, glassRim, "HpBorder", softShadowAlpha: 0.18f);
                    var rt = hpCard as RectTransform;
                    if (rt != null)
                    {
                        rt.anchoredPosition = new Vector2(32f, -24f);
                        rt.sizeDelta = new Vector2(326f, 64f);
                    }

                    // Circular Hero Avatar Orb (48x48 pure circle!)
                    Transform emblemTr = hpCard.Find("HeroEmblem");
                    if (emblemTr == null)
                    {
                        var emblemGo = new GameObject("HeroEmblem", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                        emblemGo.transform.SetParent(hpCard, false);
                        emblemTr = emblemGo.transform;
                    }
                    var eRt = emblemTr as RectTransform;
                    eRt.anchorMin = new Vector2(0f, 0.5f);
                    eRt.anchorMax = new Vector2(0f, 0.5f);
                    eRt.pivot = new Vector2(0f, 0.5f);
                    eRt.anchoredPosition = new Vector2(8f, 0f);
                    eRt.sizeDelta = new Vector2(48f, 48f);
                    _heroEmblemBg = emblemTr.GetComponent<UnityEngine.UI.Image>();
                    _heroEmblemBg.sprite = circleSprite;
                    _heroEmblemBg.type = UnityEngine.UI.Image.Type.Simple;
                    _heroEmblemBg.color = ArenaPalette.HealthFill;
                    _heroEmblemBg.raycastTarget = false;
                    EnsureBorderOverlay(emblemTr, pillBorder, glassRim);

                    Transform initTr = emblemTr.Find("Initials");
                    if (initTr == null)
                    {
                        var initGo = new GameObject("Initials", typeof(RectTransform), typeof(TextMeshProUGUI));
                        initGo.transform.SetParent(emblemTr, false);
                        initTr = initGo.transform;
                    }
                    var iRt = initTr as RectTransform;
                    iRt.anchorMin = Vector2.zero; iRt.anchorMax = Vector2.one;
                    iRt.offsetMin = Vector2.zero; iRt.offsetMax = Vector2.zero;
                    _heroEmblemInitials = initTr.GetComponent<TextMeshProUGUI>();
                    _heroEmblemInitials.alignment = TextAlignmentOptions.Center;
                    _heroEmblemInitials.fontSize = 16f;
                    _heroEmblemInitials.fontStyle = FontStyles.Bold;
                    _heroEmblemInitials.color = ArenaPalette.TextOnDark;
                    _heroEmblemInitials.raycastTarget = false;

                    // Compact Name + HP text right beside circular avatar
                    if (playerHealthLabel != null)
                    {
                        var lRt = playerHealthLabel.rectTransform;
                        lRt.anchorMin = new Vector2(0f, 1f); lRt.anchorMax = new Vector2(1f, 1f);
                        lRt.pivot = new Vector2(0.5f, 1f);
                        lRt.offsetMin = new Vector2(66f, -26f);
                        lRt.offsetMax = new Vector2(-18f, -6f);
                        playerHealthLabel.fontSize = 13f;
                        playerHealthLabel.fontStyle = FontStyles.Bold;
                        playerHealthLabel.alignment = TextAlignmentOptions.MidlineLeft;
                        playerHealthLabel.color = ArenaPalette.TextLight;
                    }

                    // Slim Full-Capsule Coral HP Bar (10px)
                    Transform hpTrack = hpCard.Find("HpTrack");
                    if (hpTrack != null)
                    {
                        var tRt = hpTrack as RectTransform;
                        tRt.anchorMin = new Vector2(0f, 1f); tRt.anchorMax = new Vector2(1f, 1f);
                        tRt.pivot = new Vector2(0.5f, 1f);
                        tRt.offsetMin = new Vector2(66f, -41f);
                        tRt.offsetMax = new Vector2(-20f, -30f);
                        var trackImg = hpTrack.GetComponent<UnityEngine.UI.Image>();
                        if (trackImg != null)
                        {
                            trackImg.sprite = pillSprite;
                            trackImg.type = UnityEngine.UI.Image.Type.Sliced;
                            trackImg.color = ArenaPalette.HealthTrack;
                        }
                        Transform oldBorder = hpTrack.Find("HeroicBorder");
                        if (oldBorder != null) oldBorder.gameObject.SetActive(false);
                    }
                    if (playerHealthFill != null)
                    {
                        playerHealthFill.sprite = barSprite;
                        playerHealthFill.color = ArenaPalette.HealthFill;
                    }

                    // Ultra-Slim Full-Capsule Stamina Bar (6px)
                    Transform stamTrack = hpCard.Find("StaminaTrack");
                    if (stamTrack != null)
                    {
                        var sRt = stamTrack as RectTransform;
                        sRt.anchorMin = new Vector2(0f, 0f); sRt.anchorMax = new Vector2(1f, 0f);
                        sRt.pivot = new Vector2(0.5f, 0f);
                        sRt.offsetMin = new Vector2(66f, 11f);
                        sRt.offsetMax = new Vector2(-20f, 17f);
                        var sImg = stamTrack.GetComponent<UnityEngine.UI.Image>();
                        if (sImg != null)
                        {
                            sImg.sprite = pillSprite;
                            sImg.type = UnityEngine.UI.Image.Type.Sliced;
                            sImg.color = ArenaPalette.StaminaTrack;
                        }
                        Transform oldBorder = stamTrack.Find("HeroicBorder");
                        if (oldBorder != null) oldBorder.gameObject.SetActive(false);
                    }
                    if (playerStaminaFill != null)
                    {
                        playerStaminaFill.sprite = barSprite;
                        playerStaminaFill.color = ArenaPalette.StaminaFill;
                    }

                    Transform oldBolt = hpCard.Find("StaminaBoltIcon");
                    if (oldBolt != null) oldBolt.gameObject.SetActive(false);
                }

                // Compact Circular [R] Special Ability Pill tucked right beside the Vital Capsule!
                if (specialCard != null)
                {
                    var scTr = specialCard.transform;
                    StyleCardPanel(scTr, pillSprite, pillBorder, glassBg, ArenaPalette.WithAlpha(ArenaPalette.StaminaFill, 0.80f), null, softShadowAlpha: 0.16f);
                    var rt = scTr as RectTransform;
                    if (rt != null)
                    {
                        rt.anchoredPosition = new Vector2(368f, -29f);
                        rt.sizeDelta = new Vector2(218f, 54f);
                    }
                    Transform keyBadge = scTr.Find("KeyBadge");
                    if (keyBadge != null)
                    {
                        var kRt = keyBadge as RectTransform;
                        if (kRt != null) { kRt.anchoredPosition = new Vector2(9f, 0f); kRt.sizeDelta = new Vector2(36f, 36f); }
                        var kbImg = keyBadge.GetComponent<UnityEngine.UI.Image>();
                        if (kbImg != null)
                        {
                            kbImg.sprite = circleSprite;
                            kbImg.type = UnityEngine.UI.Image.Type.Simple;
                            kbImg.color = ArenaPalette.StaminaFill;
                        }
                        var kbTxt = keyBadge.GetComponentInChildren<TextMeshProUGUI>(true);
                        if (kbTxt != null) { kbTxt.color = ArenaPalette.TextOnDark; kbTxt.fontSize = 16f; kbTxt.fontStyle = FontStyles.Bold; }
                    }
                    if (specialNameLabel != null)
                    {
                        var nRt = specialNameLabel.rectTransform;
                        nRt.offsetMin = new Vector2(54f, -26f);
                        nRt.offsetMax = new Vector2(-16f, -6f);
                        specialNameLabel.fontSize = 12f;
                        specialNameLabel.color = ArenaPalette.TextLight;
                        specialNameLabel.fontStyle = FontStyles.Bold;
                    }
                    if (specialStatusLabel != null)
                    {
                        var stRt = specialStatusLabel.rectTransform;
                        stRt.anchorMin = new Vector2(0f, 0f); stRt.anchorMax = new Vector2(1f, 0f);
                        stRt.pivot = new Vector2(0.5f, 0f);
                        stRt.offsetMin = new Vector2(54f, 15f);
                        stRt.offsetMax = new Vector2(-16f, 30f);
                        specialStatusLabel.alignment = TextAlignmentOptions.MidlineLeft;
                        specialStatusLabel.fontSize = 10.5f;
                        specialStatusLabel.fontStyle = FontStyles.Bold;
                    }
                    Transform cdBg = scTr.Find("CooldownBg");
                    if (cdBg != null)
                    {
                        var cRt = cdBg as RectTransform;
                        cRt.anchorMin = new Vector2(0f, 0f); cRt.anchorMax = new Vector2(1f, 0f);
                        cRt.pivot = new Vector2(0.5f, 0f);
                        cRt.offsetMin = new Vector2(54f, 8f);
                        cRt.offsetMax = new Vector2(-18f, 13f);
                        var cImg = cdBg.GetComponent<UnityEngine.UI.Image>();
                        if (cImg != null) { cImg.sprite = pillSprite; cImg.type = UnityEngine.UI.Image.Type.Sliced; cImg.color = ArenaPalette.StaminaTrack; }
                    }
                    if (specialCooldownFill != null) specialCooldownFill.sprite = barSprite;
                }

                // Floating Micro-Pills (Block & Rage) right under the Vital Capsule
                if (blockBadge != null)
                {
                    StyleCardPanel(blockBadge.transform, pillSprite, pillBorder, glassBg, ArenaPalette.WithAlpha(ArenaPalette.ModernSky, 0.82f), null, softShadowAlpha: 0.14f);
                    var bRt = blockBadge.transform as RectTransform;
                    if (bRt != null) { bRt.anchoredPosition = new Vector2(36f, -96f); bRt.sizeDelta = new Vector2(138f, 28f); }
                    var bTxt = blockBadge.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (bTxt != null) { bTxt.color = ArenaPalette.ModernSky; bTxt.fontStyle = FontStyles.Bold; bTxt.fontSize = 11.5f; }
                }
                if (rageBadge != null)
                {
                    StyleCardPanel(rageBadge.transform, pillSprite, pillBorder, glassBg, ArenaPalette.WithAlpha(ArenaPalette.EnemyHealthFill, 0.85f), null, softShadowAlpha: 0.14f);
                    var rRt = rageBadge.transform as RectTransform;
                    if (rRt != null) { rRt.anchoredPosition = new Vector2(182f, -96f); rRt.sizeDelta = new Vector2(174f, 28f); }
                    if (rageBadgeText != null) { rageBadgeText.color = ArenaPalette.EnemyHealthFill; rageBadgeText.fontStyle = FontStyles.Bold; rageBadgeText.fontSize = 11.5f; }
                }

                // Top-Center Slim Floating Target & Boss Pills
                if (lockOnCard != null)
                {
                    StyleCardPanel(lockOnCard.transform, pillSprite, pillBorder, glassBg, glassRim, "LockBorder", softShadowAlpha: 0.16f);
                    var lRt = lockOnCard.transform as RectTransform;
                    if (lRt != null) { lRt.anchoredPosition = new Vector2(0f, -26f); lRt.sizeDelta = new Vector2(320f, 48f); }
                    if (lockOnNameText != null) { lockOnNameText.color = ArenaPalette.TextLight; lockOnNameText.fontSize = 13f; lockOnNameText.fontStyle = FontStyles.Bold; }
                    if (lockOnHpFill != null) { lockOnHpFill.sprite = barSprite; lockOnHpFill.color = ArenaPalette.EnemyHealthFill; }
                }
                if (bossBarCard != null)
                {
                    StyleCardPanel(bossBarCard.transform, pillSprite, pillBorder, glassBg, ArenaPalette.WithAlpha(ArenaPalette.HealthFill, 0.72f), null, softShadowAlpha: 0.18f);
                    var bRt = bossBarCard.transform as RectTransform;
                    if (bRt != null) { bRt.anchoredPosition = new Vector2(0f, -26f); bRt.sizeDelta = new Vector2(370f, 54f); }
                    if (bossNameLabel != null) { bossNameLabel.color = ArenaPalette.HealthFill; bossNameLabel.fontSize = 14f; bossNameLabel.fontStyle = FontStyles.Bold; }
                    if (bossHpFill != null) { bossHpFill.sprite = barSprite; bossHpFill.color = ArenaPalette.HealthFill; }
                }

                // Top-Right Compact Match Pill + Wave Chip
                Transform goalCard = hudPanel.transform.Find("GoalCard");
                if (goalCard != null)
                {
                    StyleCardPanel(goalCard, pillSprite, pillBorder, glassBg, glassRim, "GoalBorder", softShadowAlpha: 0.16f);
                    var gRt = goalCard as RectTransform;
                    if (gRt != null) { gRt.anchoredPosition = new Vector2(-32f, -24f); gRt.sizeDelta = new Vector2(256f, 52f); }
                    Transform oldSwords = goalCard.Find("SwordsIcon");
                    if (oldSwords != null) oldSwords.gameObject.SetActive(false);
                    if (enemiesLabel != null)
                    {
                        var eRt = enemiesLabel.rectTransform;
                        eRt.anchorMin = new Vector2(0f, 0f); eRt.anchorMax = new Vector2(0.64f, 1f);
                        eRt.offsetMin = new Vector2(18f, 0f); eRt.offsetMax = Vector2.zero;
                        enemiesLabel.alignment = TextAlignmentOptions.MidlineLeft;
                        enemiesLabel.fontSize = 13.5f;
                        enemiesLabel.color = ArenaPalette.TextLight;
                        enemiesLabel.fontStyle = FontStyles.Bold;
                    }
                    if (timerLabel != null)
                    {
                        var tRt = timerLabel.rectTransform;
                        tRt.anchorMin = new Vector2(0.64f, 0f); tRt.anchorMax = new Vector2(1f, 1f);
                        tRt.offsetMin = Vector2.zero; tRt.offsetMax = new Vector2(-18f, 0f);
                        timerLabel.alignment = TextAlignmentOptions.MidlineRight;
                        timerLabel.fontSize = 13.5f;
                        timerLabel.color = ArenaPalette.TextMuted;
                        timerLabel.fontStyle = FontStyles.Bold;
                    }
                }

                Transform waveCard = hudPanel.transform.Find("WaveBadgeCard");
                if (waveCard != null)
                {
                    StyleCardPanel(waveCard, pillSprite, pillBorder, ArenaPalette.WithAlpha(ArenaPalette.PanelCardBg, 0.88f), ArenaPalette.WithAlpha(ArenaPalette.StaminaFill, 0.72f), null, softShadowAlpha: 0.14f);
                    var wRt = waveCard as RectTransform;
                    if (wRt != null) { wRt.anchoredPosition = new Vector2(-32f, -84f); wRt.sizeDelta = new Vector2(168f, 30f); }
                    if (waveLabel != null) { waveLabel.color = ArenaPalette.TextLight; waveLabel.fontSize = 12f; waveLabel.fontStyle = FontStyles.Bold; }
                }

                // Bottom-Center Whisper-Light Controls Pill
                Transform controlsBar = hudPanel.transform.Find("ControlsBar");
                if (controlsBar != null)
                {
                    StyleCardPanel(controlsBar, pillSprite, pillBorder, ArenaPalette.WithAlpha(ArenaPalette.PanelBg, 0.74f), glassRim, null, softShadowAlpha: 0.12f);
                    var cRt = controlsBar as RectTransform;
                    if (cRt != null) { cRt.anchoredPosition = new Vector2(0f, 18f); cRt.sizeDelta = new Vector2(960f, 32f); }
                    var cTxt = controlsBar.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (cTxt != null)
                    {
                        cTxt.text = "WASD Yürü  ·  Shift Koş  ·  Sol Tık Kombo  ·  Q Ağır Darbe  ·  R Özel Yetenek  ·  Sağ Tık Kalkan  ·  Tab Kilitle  ·  Space Kaçınma  ·  Esc Menü";
                        cTxt.color = ArenaPalette.TextLight;
                        cTxt.fontSize = 12f;
                        cTxt.fontStyle = FontStyles.Normal;
                    }
                }
            }

            // 2. AIRY MODERN SOFT-CURVED TITLE SCREEN & ROSTER DOCK
            if (titlePanel != null)
            {
                Transform titleScrim = titlePanel.transform.Find("TitleScrim");
                if (titleScrim != null)
                {
                    StyleCardPanel(titleScrim, pillSprite, pillBorder, glassBg, glassRim, "TitleScrimBorder", softShadowAlpha: 0.16f);
                    var tRt = titleScrim as RectTransform;
                    if (tRt != null) { tRt.anchoredPosition = new Vector2(0f, -22f); tRt.sizeDelta = new Vector2(480f, 84f); }
                    var texts = titleScrim.GetComponentsInChildren<TextMeshProUGUI>(true);
                    for (int i = 0; i < texts.Length; i++)
                    {
                        texts[i].color = i == 0 ? ArenaPalette.TextLight : ArenaPalette.TextMuted;
                        if (i == 1)
                            texts[i].text = $"{GladiatorRoster.All.Length} GLADYATÖR  ·  SERBEST ARENA";
                    }
                }

                Transform rosterDock = titlePanel.transform.Find("WeaponSelectBar");
                if (rosterDock != null)
                {
                    EnsureRosterButtonsMatchCatalog(rosterDock);
                    StyleCardPanel(rosterDock, softPanel, softBorder, glassBg, glassRim, "WeaponBarBorder", softShadowAlpha: 0.18f);
                    if (weaponDescLabel != null) { weaponDescLabel.color = ArenaPalette.TextMuted; weaponDescLabel.fontSize = 14f; }
                }

                if (weaponButtons != null)
                {
                    for (int i = 0; i < weaponButtons.Length; i++)
                    {
                        var btn = weaponButtons[i];
                        if (btn == null) continue;
                        StyleCardPanel(btn.transform, pillSprite, pillBorder, ArenaPalette.ButtonNormal, ArenaPalette.WithAlpha(ArenaPalette.PanelBorderDark, 0.75f), "BtnBorder", softShadowAlpha: 0.12f);
                        var img = btn.GetComponent<UnityEngine.UI.Image>();
                        if (img != null) img.color = ArenaPalette.PanelBorder;
                    }
                }

                if (startButton != null)
                {
                    StyleCardPanel(startButton.transform, pillSprite, pillBorder, ArenaPalette.CtaCrimson, glassRim, "BtnBorder", softShadowAlpha: 0.22f);
                    var img = startButton.GetComponent<UnityEngine.UI.Image>();
                    if (img != null) img.color = ArenaPalette.PanelBorder;
                    var cb = startButton.colors;
                    cb.normalColor = ArenaPalette.CtaCrimson;
                    cb.highlightedColor = ArenaPalette.CtaCrimsonHover;
                    cb.pressedColor = ArenaPalette.HealthFill;
                    cb.selectedColor = ArenaPalette.CtaCrimsonHover;
                    startButton.colors = cb;
                    var lbl = startButton.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (lbl != null) { lbl.color = ArenaPalette.TextOnDark; lbl.fontStyle = FontStyles.Bold; }
                }

                // Infinite Carousel Left / Right Circular Frosted-Glass Buttons flanking the hero showcase!
                _carouselPrevBtn = EnsureCarouselArrowButton(titlePanel.transform, "CarouselPrevBtn", "<", new Vector2(-420f, 36f), circleSprite, pillBorder, glassBg, glassRim, -1);
                _carouselNextBtn = EnsureCarouselArrowButton(titlePanel.transform, "CarouselNextBtn", ">", new Vector2( 420f, 36f), circleSprite, pillBorder, glassBg, glassRim, +1);

                if (titlePromptText != null)
                    titlePromptText.text = "KAYDIR  ·  < >  ·  1-0 İLE SEÇ   ·   BAŞLAMAK İÇİN SPACE VEYA BUTONA BAS";
            }

            // 3. Soft-Rounded Pause, End & Upgrade Cards
            if (pausePanel != null)
            {
                Transform pc = pausePanel.transform.Find("PauseCard");
                if (pc != null) StyleCardPanel(pc, softPanel, softBorder, ArenaPalette.WithAlpha(ArenaPalette.PanelBg, 0.94f), glassRim, "PauseBorder", softShadowAlpha: 0.22f);
            }
            if (endPanel != null && endCardRect != null)
            {
                StyleCardPanel(endCardRect, softPanel, softBorder, ArenaPalette.WithAlpha(ArenaPalette.PanelBg, 0.94f), glassRim, "EndBorder", softShadowAlpha: 0.22f);
            }
            if (upgradeButtons != null)
            {
                for (int i = 0; i < upgradeButtons.Length; i++)
                {
                    if (upgradeButtons[i] != null)
                        StyleCardPanel(upgradeButtons[i].transform, softPanel, softBorder, ArenaPalette.WithAlpha(ArenaPalette.PanelBg, 0.94f), glassRim, null, softShadowAlpha: 0.18f);
                }
            }
        }

        private void EnsureRosterButtonsMatchCatalog(Transform rosterDock)
        {
            int count = GladiatorRoster.All.Length;
            if (rosterDock == null || weaponButtons == null || weaponButtons.Length == 0 || count == 0)
                return;

            var dockRt = rosterDock as RectTransform;
            if (dockRt != null)
                dockRt.sizeDelta = new Vector2(1040f, 198f);

            if (weaponButtons.Length < count)
            {
                var template = weaponButtons[weaponButtons.Length - 1];
                if (template != null)
                {
                    var expanded = new UnityEngine.UI.Button[count];
                    for (int i = 0; i < weaponButtons.Length; i++)
                        expanded[i] = weaponButtons[i];

                    for (int i = weaponButtons.Length; i < count; i++)
                    {
                        var cloned = Instantiate(template, rosterDock, false);
                        cloned.name = $"WeaponBtn_{i}";
                        cloned.onClick.RemoveAllListeners();
                        expanded[i] = cloned;
                    }
                    weaponButtons = expanded;
                }
            }

            int cols = 5;
            for (int i = 0; i < weaponButtons.Length && i < count; i++)
            {
                var btn = weaponButtons[i];
                if (btn == null) continue;

                int row = i / cols;
                int col = i % cols;
                var rt = btn.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.sizeDelta = new Vector2(190f, 60f);
                    rt.anchoredPosition = new Vector2((col - 2) * 200f, row == 0 ? 148f : 78f);
                }

                GladiatorCharacterSpec spec = GladiatorRoster.All[i];
                Transform mainLblTr = btn.transform.Find("Label");
                if (mainLblTr != null)
                {
                    var mainLbl = mainLblTr.GetComponent<TextMeshProUGUI>();
                    if (mainLbl != null)
                    {
                        mainLbl.text = spec.DisplayName.ToUpperInvariant();
                        mainLbl.fontSize = 16.5f;
                    }
                }
                Transform subLblTr = btn.transform.Find("WeaponSubLabel");
                if (subLblTr != null)
                {
                    var subLbl = subLblTr.GetComponent<TextMeshProUGUI>();
                    if (subLbl != null)
                    {
                        subLbl.text = spec.WeaponLabel;
                        subLbl.fontSize = 11.5f;
                    }
                }
            }
        }

        private static void StyleCardPanel(Transform card, Sprite panelSprite, Sprite borderSprite, Color bgColor, Color borderColor, string legacyBorderName, float softShadowAlpha = 0.18f)
        {
            if (card == null) return;
            var img = card.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                img.sprite = panelSprite;
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.color = bgColor;
            }

            // Disable sharp boxy 4-strip legacy border if present so smooth capsule/rounded border shines cleanly
            if (!string.IsNullOrEmpty(legacyBorderName))
            {
                Transform legacy = card.Find(legacyBorderName);
                if (legacy != null) legacy.gameObject.SetActive(false);
            }

            EnsureBorderOverlay(card, borderSprite, borderColor);

            var sh = card.GetComponent<UnityEngine.UI.Shadow>();
            if (sh == null) sh = card.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            sh.effectColor = ArenaPalette.WithAlpha(ArenaPalette.ShadowDark, softShadowAlpha);
            sh.effectDistance = new Vector2(0f, -4f);
        }

        private static void EnsureBorderOverlay(Transform parent, Sprite borderSprite, Color borderColor)
        {
            Transform bTr = parent.Find("HeroicBorder");
            if (bTr == null)
            {
                var bGo = new GameObject("HeroicBorder", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                bGo.transform.SetParent(parent, false);
                bTr = bGo.transform;
            }
            var rt = bTr as RectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = bTr.GetComponent<UnityEngine.UI.Image>();
            img.sprite = borderSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = borderColor;
            img.raycastTarget = false;
            bTr.SetAsLastSibling();
        }

        private static void EnsureIconChild(Transform parent, string name, string iconKey, Color tint, Vector2 anchor, Vector2 anchoredPos, Vector2 size)
        {
            Transform tr = parent.Find(name);
            if (tr == null)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                go.transform.SetParent(parent, false);
                tr = go.transform;
            }
            var rt = tr as RectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = tr.GetComponent<UnityEngine.UI.Image>();
            img.sprite = ArenaPalette.GetUiIconSprite(iconKey);
            img.color = tint;
            img.raycastTarget = false;
        }

        private UnityEngine.UI.Button EnsureCarouselArrowButton(
            Transform parent,
            string btnName,
            string glyph,
            Vector2 anchoredPos,
            Sprite circleSprite,
            Sprite borderSprite,
            Color glassBg,
            Color glassRim,
            int stepDelta)
        {
            Transform tr = parent.Find(btnName);
            bool created = tr == null;
            if (created)
            {
                var go = new GameObject(btnName, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                go.transform.SetParent(parent, false);
                tr = go.transform;
            }
            var rt = tr as RectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(56f, 56f);

            var img = tr.GetComponent<UnityEngine.UI.Image>();
            img.sprite = circleSprite;
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.color = ArenaPalette.PanelBorder;

            var btn = tr.GetComponent<UnityEngine.UI.Button>();
            var cb = btn.colors;
            cb.normalColor = glassBg;
            cb.highlightedColor = ArenaPalette.ButtonHighlight;
            cb.pressedColor = ArenaPalette.ButtonPressed;
            cb.selectedColor = ArenaPalette.ButtonHighlight;
            btn.colors = cb;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => ArenaGameLoop.Instance?.StepCarousel(stepDelta));

            EnsureBorderOverlay(tr, borderSprite, glassRim);
            var sh = tr.GetComponent<UnityEngine.UI.Shadow>();
            if (sh == null) sh = tr.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            sh.effectColor = ArenaPalette.WithAlpha(ArenaPalette.ShadowDark, 0.18f);
            sh.effectDistance = new Vector2(0f, -4f);

            Transform lblTr = tr.Find("Glyph");
            if (lblTr == null)
            {
                var lGo = new GameObject("Glyph", typeof(RectTransform), typeof(TextMeshProUGUI));
                lGo.transform.SetParent(tr, false);
                lblTr = lGo.transform;
            }
            var lRt = lblTr as RectTransform;
            lRt.anchorMin = Vector2.zero; lRt.anchorMax = Vector2.one;
            lRt.offsetMin = Vector2.zero; lRt.offsetMax = Vector2.zero;
            var tmp = lblTr.GetComponent<TextMeshProUGUI>();
            tmp.text = glyph;
            tmp.fontSize = 26f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = ArenaPalette.GoldAccent;
            tmp.raycastTarget = false;

            return btn;
        }

        private void HandleTitleCarouselPointerInput(ArenaGameLoop loop)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return;

            if (_carouselScrollCooldown > 0f)
                _carouselScrollCooldown -= Time.unscaledDeltaTime;

            // Mouse wheel scroll spins the infinite carousel cleanly
            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.1f && _carouselScrollCooldown <= 0f)
            {
                loop.StepCarousel(scrollY > 0f ? -1 : 1);
                _carouselScrollCooldown = 0.18f;
            }

            // Horizontal click-and-drag on the open character stage (above the bottom roster dock!)
            Vector2 pos = mouse.position.ReadValue();
            float normY = Screen.height > 0 ? pos.y / Screen.height : 0.5f;
            if (mouse.leftButton.wasPressedThisFrame && normY > 0.30f && normY < 0.88f)
            {
                _isDraggingCarousel = true;
                _carouselDragStartX = pos.x;
            }
            else if (mouse.leftButton.isPressed && _isDraggingCarousel)
            {
                float dx = pos.x - _carouselDragStartX;
                if (Mathf.Abs(dx) >= 72f)
                {
                    loop.StepCarousel(dx < 0f ? 1 : -1);
                    _carouselDragStartX = pos.x;
                }
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                _isDraggingCarousel = false;
            }
        }

        private void WireButtonsAndSliders()
        {
            if (startButton != null)
                startButton.onClick.AddListener(() => ArenaGameLoop.Instance?.StartRun());

            if (weaponButtons != null)
            {
                for (int i = 0; i < weaponButtons.Length; i++)
                {
                    if (weaponButtons[i] == null) continue;
                    GladiatorCharacterId captured = (GladiatorCharacterId)i;
                    weaponButtons[i].onClick.AddListener(() => ArenaGameLoop.Instance?.SelectCharacter(captured));
                }
            }

            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => ArenaGameLoop.Instance?.Resume());

            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(() => ArenaGameLoop.Instance?.RestartImmediate());

            if (pauseTitleButton != null)
                pauseTitleButton.onClick.AddListener(() => ArenaGameLoop.Instance?.RestartToTitle());

            if (endRestartButton != null)
                endRestartButton.onClick.AddListener(() => ArenaGameLoop.Instance?.RestartImmediate());

            if (endTitleButton != null)
                endTitleButton.onClick.AddListener(() => ArenaGameLoop.Instance?.RestartToTitle());

            if (musicSlider != null && ArenaAudio.Instance != null)
            {
                musicSlider.SetValueWithoutNotify(ArenaAudio.Instance.MusicVolume);
                musicSlider.onValueChanged.AddListener(v => ArenaAudio.Instance?.SetMusicVolume(v));
            }

            if (sfxSlider != null && ArenaAudio.Instance != null)
            {
                sfxSlider.SetValueWithoutNotify(ArenaAudio.Instance.SfxVolume);
                sfxSlider.onValueChanged.AddListener(v => ArenaAudio.Instance?.SetSfxVolume(v));
            }

            if (upgradeButtons != null)
            {
                for (int i = 0; i < upgradeButtons.Length; i++)
                {
                    if (upgradeButtons[i] == null) continue;
                    int slot = i;
                    upgradeButtons[i].onClick.AddListener(() => ArenaGameLoop.Instance?.SelectUpgrade(slot));
                }
            }
        }

        private void OnCharacterSelected(GladiatorCharacterId selected)
        {
            if (weaponButtons != null)
            {
                for (int i = 0; i < weaponButtons.Length; i++)
                {
                    var btn = weaponButtons[i];
                    if (btn == null) continue;
                    bool isSel = (int)selected == i;
                    var cb = btn.colors;
                    cb.normalColor = isSel ? ArenaPalette.GoldAccent : ArenaPalette.ButtonNormal;
                    cb.selectedColor = isSel ? ArenaPalette.GoldAccent : ArenaPalette.ButtonHighlight;
                    btn.colors = cb;

                    var labels = btn.GetComponentsInChildren<TextMeshProUGUI>(true);
                    for (int l = 0; l < labels.Length; l++)
                        labels[l].color = isSel ? ArenaPalette.ShadowDark : ArenaPalette.TextLight;
                }
            }

            GladiatorCharacterSpec spec = GladiatorRoster.Get(selected);
            if (weaponDescLabel != null)
                weaponDescLabel.text = GladiatorRoster.GetDescriptionLine(spec);

            if (_heroEmblemBg != null)
                _heroEmblemBg.color = spec.PrimaryColor;
            if (_heroEmblemInitials != null && !string.IsNullOrEmpty(spec.DisplayName))
                _heroEmblemInitials.text = spec.DisplayName.Length >= 2
                    ? spec.DisplayName.Substring(0, 2).ToUpperInvariant()
                    : spec.DisplayName.ToUpperInvariant();

            if (_playerCombat != null)
                UpdateHealthImmediate(_playerCombat.CurrentHealth, _playerCombat.MaxHealth);
        }

        private void OnWeaponSelected(GladiatorWeaponType selected)
        {
            for (int i = 0; i < GladiatorRoster.All.Length; i++)
            {
                if (GladiatorRoster.All[i].WeaponType == selected)
                {
                    OnCharacterSelected(GladiatorRoster.All[i].Id);
                    return;
                }
            }
        }

        private void OnWaveChanged(int wave, int totalWaves)
        {
            if (waveLabel != null)
                waveLabel.text = wave >= totalWaves ? $"DALGA  {wave} / {totalWaves}  (BOSS)" : $"DALGA  {wave} / {totalWaves}";
        }

        private void OnUpgradesOffered(ArenaUpgradeType[] offered)
        {
            if (offered == null) return;
            for (int i = 0; i < offered.Length; i++)
            {
                if (upgradeTitleLabels != null && i < upgradeTitleLabels.Length && upgradeTitleLabels[i] != null)
                    upgradeTitleLabels[i].text = $"[{i + 1}]  {GladiatorCombat.GetUpgradeTitle(offered[i])}";
                if (upgradeDescLabels != null && i < upgradeDescLabels.Length && upgradeDescLabels[i] != null)
                    upgradeDescLabels[i].text = GladiatorCombat.GetUpgradeDescription(offered[i]);
            }
        }

        private void OnStateChanged(RunState state)
        {
            ApplyPanelsForState(state, animateTransition: _hasShownInitialState);
        }

        private void ApplyPanelsForState(RunState state, bool animateTransition)
        {
            if (titlePanel != null) titlePanel.SetActive(state == RunState.Title);
            if (hudPanel != null) hudPanel.SetActive(state == RunState.Playing || state == RunState.Paused || state == RunState.UpgradeChoice);
            if (pausePanel != null) pausePanel.SetActive(state == RunState.Paused);
            if (upgradePanel != null) upgradePanel.SetActive(state == RunState.UpgradeChoice);
            if (endPanel != null) endPanel.SetActive(state == RunState.Won || state == RunState.Lost);

            if (state != RunState.Playing)
            {
                if (blockBadge != null) blockBadge.SetActive(false);
                if (rageBadge != null) rageBadge.SetActive(false);
                if (lockOnCard != null) lockOnCard.SetActive(false);
                if (specialCard != null) specialCard.SetActive(false);
                if (bossBarCard != null) bossBarCard.SetActive(false);
            }

            if (state == RunState.Won || state == RunState.Lost)
            {
                PopulateEndScreen(state == RunState.Won);
                if (endCardRect != null)
                {
                    if (_endPopTween != null) StopCoroutine(_endPopTween);
                    _endPopTween = StartCoroutine(Ease.Tween(0.35f, s =>
                    {
                        endCardRect.localScale = Vector3.one * Mathf.Max(0.01f, s);
                    }, Ease.OutBack, unscaled: true));
                }
            }

            if (animateTransition && state != RunState.Paused)
            {
                if (fadeOverlay != null)
                {
                    fadeOverlay.color = ArenaPalette.WithAlpha(ArenaPalette.ShadowDark, 0.55f);
                    StartFadeTo(0f, 0.30f);
                }
            }
        }

        private void PopulateEndScreen(bool won)
        {
            var loop = ArenaGameLoop.Instance;
            if (endTitleText != null)
            {
                endTitleText.text = won ? "ZAFER!" : "YENİLGİ";
                endTitleText.color = won ? ArenaPalette.GoldAccent : ArenaPalette.DangerBright;
            }

            if (endStatsText != null && loop != null)
            {
                string upgSummary = loop.AppliedUpgrades.Count > 0
                    ? string.Join(", ", System.Linq.Enumerable.Select(loop.AppliedUpgrades, GladiatorCombat.GetUpgradeTitle))
                    : "Yok";
                endStatsText.text =
                    $"Süre: {FormatTime(loop.ElapsedTime)}   ·   Dalga: {loop.CurrentWave} / {loop.TotalWaves}\n" +
                    $"Yenilen Gladyatörler: {loop.TotalEnemiesDefeated}   ·   İsabet: {loop.HitsLanded}   ·   Blok: {loop.BlocksSucceeded}\n" +
                    $"Güçlendirmeler: {upgSummary}";
            }
        }

        private void OnEnemyCountChanged(int remaining, int total)
        {
            if (enemiesLabel != null)
                enemiesLabel.text = $"RAKİPLER  {remaining} / {total}";
        }

        private void OnPlayerStaminaChanged(float current, float max)
        {
            _targetStaminaFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void OnPlayerHealthChanged(float current, float max)
        {
            float target = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (playerHealthLabel != null)
                playerHealthLabel.text = FormatHeroHealthHeader(current, max);

            if (playerHealthFill == null) return;

            if (_healthTween != null) StopCoroutine(_healthTween);
            float startFill = _displayedHpFill;
            _healthTween = StartCoroutine(Ease.Tween(0.28f, t =>
            {
                _displayedHpFill = Mathf.Lerp(startFill, target, t);
                playerHealthFill.fillAmount = _displayedHpFill;
            }, Ease.OutCubic, unscaled: true));
        }

        private void UpdateHealthImmediate(float current, float max)
        {
            _displayedHpFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (playerHealthFill != null) playerHealthFill.fillAmount = _displayedHpFill;
            if (playerHealthLabel != null)
                playerHealthLabel.text = FormatHeroHealthHeader(current, max);
        }

        private string FormatHeroHealthHeader(float current, float max)
        {
            string heroName = _playerCombat != null && !string.IsNullOrEmpty(_playerCombat.DisplayName)
                ? _playerCombat.DisplayName.ToUpperInvariant()
                : "GLADYATÖR";
            return $"{heroName}   ·   CAN  {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private void OnFlashRequested(Color color, float peakAlpha, float duration)
        {
            if (flashOverlay == null) return;
            if (_flashTween != null) StopCoroutine(_flashTween);
            _flashTween = StartCoroutine(Ease.Tween(duration, t =>
            {
                float a = Mathf.Lerp(peakAlpha, 0f, t);
                flashOverlay.color = ArenaPalette.WithAlpha(color, a);
            }, Ease.OutCubic, unscaled: true));
        }

        private void StartFadeTo(float targetAlpha, float duration)
        {
            if (fadeOverlay == null) return;
            if (_fadeTween != null) StopCoroutine(_fadeTween);
            float startAlpha = fadeOverlay.color.a;
            _fadeTween = StartCoroutine(Ease.Tween(duration, t =>
            {
                float a = Mathf.Lerp(startAlpha, targetAlpha, t);
                fadeOverlay.color = ArenaPalette.WithAlpha(ArenaPalette.ShadowDark, a);
            }, Ease.OutCubic, unscaled: true));
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            return $"{mins:00}:{secs:00}";
        }
    }
}
