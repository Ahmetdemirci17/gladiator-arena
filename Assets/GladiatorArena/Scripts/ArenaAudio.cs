using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Procedural synthesized audio for Gladiator Arena.
    /// Includes sword/heavy hits, shield clang/parry, guard-break shatter, crowd cheer roar,
    /// health/rage pickup chimes, ambient arena wind, and Music/SFX gain layer.
    /// </summary>
    public class ArenaAudio : MonoBehaviour
    {
        public static ArenaAudio Instance { get; private set; }

        [Header("Gain Layer")]
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.65f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;

        private const int SampleRate = 44100;
        private const float AmbientBaseGain = 0.22f;

        private AudioSource _ambientSource;
        private AudioSource _uiSfxSource;
        private AudioSource _worldSfxSource;

        private AudioClip _swordSwingClip;
        private AudioClip _swordHitClip;
        private AudioClip _heavyHitClip;
        private AudioClip[] _enemyGruntClips;
        private AudioClip _shieldBlockClip;
        private AudioClip _perfectParryClip;
        private AudioClip _guardBreakClip;
        private AudioClip _dodgeClip;
        private AudioClip _playerHurtClip;
        private AudioClip _enemyDefeatClip;
        private AudioClip _crowdCheerSmallClip;
        private AudioClip _crowdCheerBigClip;
        private AudioClip _pickupHealClip;
        private AudioClip _pickupRageClip;
        private AudioClip _victoryClip;
        private AudioClip _defeatClip;
        private AudioClip _uiClickClip;
        private AudioClip _gearClankClip;
        private AudioClip _specialCastClip;
        private AudioClip _groundSlamClip;
        private AudioClip _spikeTrapClip;
        private AudioClip _barrelBreakClip;
        private AudioClip _fireBurnClip;
        private AudioClip _waveHornClip;
        private AudioClip _ambientClip;

        // Studio-recorded CC0 combat SFX variation arrays loaded from Resources/Audio/SFX/
        private AudioClip[] _sfxSwingClips;
        private AudioClip[] _sfxLightPunchClips;
        private AudioClip[] _sfxLightSteelClips;
        private AudioClip[] _sfxHeavyPunchClips;
        private AudioClip[] _sfxHeavySteelClips;
        private AudioClip[] _sfxShieldBlockClips;
        private AudioClip[] _sfxShieldRingClips;
        private AudioClip[] _sfxParryBellClips;
        private AudioClip[] _sfxParryPlateClips;
        private AudioClip[] _sfxGuardBreakClips;
        private AudioClip[] _sfxGearClankClips;
        private AudioClip[] _sfxBarrelWoodClips;
        private AudioClip[] _sfxGroundSlamClips;
        private AudioClip[] _sfxDodgeClothClips;
        private AudioClip[] _sfxPlayerHurtClips;
        private AudioClip[] _sfxUiClickClips;
        private AudioClip[] _sfxFootstepClips;

        public int LoadedRealSfxCount { get; private set; }

        private bool _isPausedDuck;

        public float MusicVolume => musicVolume;
        public float SfxVolume => sfxVolume;
        public AudioSource AmbientSource => _ambientSource;
        public AudioSource UiSfxSource => _uiSfxSource;

        private void Awake()
        {
            Instance = this;
            EnsureSources();
            BuildAllClips();
            StartAmbient();
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void SetPausedDuck(bool paused)
        {
            _isPausedDuck = paused;
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            float duck = _isPausedDuck ? 0.5f : 1f;
            if (_ambientSource != null)
                _ambientSource.volume = AmbientBaseGain * musicVolume * duck;
            if (_uiSfxSource != null)
                _uiSfxSource.volume = sfxVolume;
            if (_worldSfxSource != null)
                _worldSfxSource.volume = sfxVolume;
        }

        private void EnsureSources()
        {
            _ambientSource = GetOrCreateChildSource("AmbientSource", spatial: false, loop: true);
            _uiSfxSource = GetOrCreateChildSource("UiSfxSource", spatial: false, loop: false);
            _worldSfxSource = GetOrCreateChildSource("WorldSfxSource", spatial: true, loop: false);
        }

        private AudioSource GetOrCreateChildSource(string childName, bool spatial, bool loop)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);

            var src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>();

            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = spatial ? 1f : 0f;
            src.minDistance = 3f;
            src.maxDistance = 30f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            return src;
        }

        private void StartAmbient()
        {
            if (_ambientSource == null || _ambientClip == null) return;
            _ambientSource.clip = _ambientClip;
            _ambientSource.Play();
        }

        public void PlaySwordSwing(Vector3 worldPos, bool combo = false)
        {
            AudioClip clip = Pick(_sfxSwingClips, _swordSwingClip);
            PlayWorld(clip, worldPos, combo ? 0.72f : 0.60f, combo ? 1.02f : 0.90f, combo ? 1.18f : 1.05f);
        }

        public void PlaySwordHit(Vector3 worldPos, bool heavy = false, bool isBoss = false)
        {
            if (heavy)
            {
                // Layer crushing body impact + heavy steel bite for visceral heavy strikes!
                PlayWorld(Pick(_sfxHeavyPunchClips, _heavyHitClip), worldPos, 1.0f, 0.86f, 1.04f);
                if (_sfxHeavySteelClips != null && _sfxHeavySteelClips.Length > 0)
                    PlayWorld(Pick(_sfxHeavySteelClips, null), worldPos, 0.82f, 0.88f, 1.08f);
            }
            else
            {
                // Layer crisp impact punch + sharp blade chop/metal bite!
                PlayWorld(Pick(_sfxLightPunchClips, _swordHitClip), worldPos, 0.92f, 0.92f, 1.12f);
                if (_sfxLightSteelClips != null && _sfxLightSteelClips.Length > 0)
                    PlayWorld(Pick(_sfxLightSteelClips, null), worldPos, 0.70f, 0.94f, 1.15f);
            }

            if (_enemyGruntClips != null && _enemyGruntClips.Length > 0)
            {
                AudioClip grunt = _enemyGruntClips[Random.Range(0, _enemyGruntClips.Length)];
                float pitchMin = isBoss ? 0.68f : 0.88f;
                float pitchMax = isBoss ? 0.80f : 1.14f;
                PlayWorld(grunt, worldPos, heavy ? 0.68f : 0.46f, pitchMin, pitchMax);
            }
        }

        public void PlayShieldBlock(Vector3 worldPos, bool perfectParry = false)
        {
            if (perfectParry)
            {
                PlayWorld(Pick(_sfxParryBellClips, _perfectParryClip), worldPos, 0.96f, 0.96f, 1.08f);
                if (_sfxParryPlateClips != null && _sfxParryPlateClips.Length > 0)
                    PlayWorld(Pick(_sfxParryPlateClips, null), worldPos, 0.88f, 0.94f, 1.06f);
            }
            else
            {
                PlayWorld(Pick(_sfxShieldBlockClips, _shieldBlockClip), worldPos, 0.94f, 0.92f, 1.08f);
                if (_sfxShieldRingClips != null && _sfxShieldRingClips.Length > 0)
                    PlayWorld(Pick(_sfxShieldRingClips, null), worldPos, 0.62f, 0.96f, 1.12f);
            }
        }

        public void PlayGuardBreak(Vector3 worldPos)
        {
            PlayWorld(Pick(_sfxParryPlateClips, _guardBreakClip), worldPos, 1.0f, 0.82f, 0.96f);
            if (_sfxGuardBreakClips != null && _sfxGuardBreakClips.Length > 0)
                PlayWorld(Pick(_sfxGuardBreakClips, null), worldPos, 0.90f, 0.85f, 1.00f);
        }

        public void PlayCrowdCheer(bool big)
            => Play2D(big ? _crowdCheerBigClip : _crowdCheerSmallClip, big ? 0.72f : 0.50f, 0.94f, 1.06f);

        public void PlayPickup(bool isRage)
            => Play2D(isRage ? _pickupRageClip : _pickupHealClip, 0.82f, 0.97f, 1.04f);

        public void PlayDodge(Vector3 worldPos)
            => PlayWorld(Pick(_sfxDodgeClothClips, _dodgeClip), worldPos, 0.72f, 0.94f, 1.10f);

        public void PlayPlayerHurt()
        {
            Play2D(Pick(_sfxPlayerHurtClips, _playerHurtClip), 0.92f, 0.88f, 1.02f);
            Play2D(_playerHurtClip, 0.35f, 0.92f, 1.02f);
        }

        public void PlayEnemyDefeat(Vector3 worldPos)
        {
            PlayWorld(Pick(_sfxHeavyPunchClips, _enemyDefeatClip), worldPos, 0.88f, 0.78f, 0.92f);
            PlayWorld(_enemyDefeatClip, worldPos, 0.55f, 0.94f, 1.04f);
        }

        public void PlayVictoryFanfare() => Play2D(_victoryClip, 0.85f, 1f, 1f);
        public void PlayDefeatSting() => Play2D(_defeatClip, 0.80f, 1f, 1f);
        public void PlayUiClick() => Play2D(Pick(_sfxUiClickClips, _uiClickClip), 0.55f, 0.96f, 1.06f);

        public void PlayGearClank(Vector3 worldPos, float volumeScale = 0.85f)
            => PlayWorld(Pick(_sfxGearClankClips, _gearClankClip), worldPos, 0.90f * volumeScale, 0.88f, 1.16f);

        public void PlaySpecialCast(Vector3 worldPos)
        {
            PlayWorld(Pick(_sfxSwingClips, _specialCastClip), worldPos, 0.82f, 0.78f, 0.90f);
            PlayWorld(_specialCastClip, worldPos, 0.65f, 0.95f, 1.05f);
        }

        public void PlayGroundSlam(Vector3 worldPos)
        {
            PlayWorld(Pick(_sfxGroundSlamClips, _groundSlamClip), worldPos, 1.0f, 0.82f, 0.96f);
            if (_sfxHeavyPunchClips != null && _sfxHeavyPunchClips.Length > 0)
                PlayWorld(Pick(_sfxHeavyPunchClips, null), worldPos, 0.85f, 0.72f, 0.86f);
        }

        public void PlaySpikeTrap(Vector3 worldPos)
        {
            PlayWorld(Pick(_sfxHeavySteelClips, _spikeTrapClip), worldPos, 0.94f, 0.95f, 1.12f);
            if (_sfxSwingClips != null && _sfxSwingClips.Length > 0)
                PlayWorld(Pick(_sfxSwingClips, null), worldPos, 0.70f, 1.05f, 1.18f);
        }

        public void PlayBarrelBreak(Vector3 worldPos)
            => PlayWorld(Pick(_sfxBarrelWoodClips, _barrelBreakClip), worldPos, 0.98f, 0.88f, 1.10f);

        public void PlayFireBurn(Vector3 worldPos)
            => PlayWorld(_fireBurnClip, worldPos, 0.85f, 0.94f, 1.08f);
        public void PlayWaveHorn()
            => Play2D(_waveHornClip, 0.88f, 0.98f, 1.02f);

        public void PlaySandFootstep(Vector3 worldPos, bool isPlayer = false, bool isHeavy = false)
        {
            AudioClip clip = Pick(_sfxFootstepClips, null);
            if (clip == null) return;
            float vol = isPlayer ? 0.34f : 0.16f;
            float pMin = isHeavy ? 0.78f : 0.94f;
            float pMax = isHeavy ? 0.94f : 1.14f;
            PlayWorld(clip, worldPos, vol, pMin, pMax);
        }

        private static AudioClip Pick(AudioClip[] pool, AudioClip fallback)
        {
            if (pool != null && pool.Length > 0)
                return pool[Random.Range(0, pool.Length)];
            return fallback;
        }

        private AudioClip[] LoadSfxPool(params string[] clipNames)
        {
            var list = new System.Collections.Generic.List<AudioClip>(clipNames.Length);
            for (int i = 0; i < clipNames.Length; i++)
            {
                var c = Resources.Load<AudioClip>("Audio/SFX/" + clipNames[i]);
                if (c != null)
                {
                    list.Add(c);
                    LoadedRealSfxCount++;
                }
            }
            return list.ToArray();
        }

        private void LoadRealSfxAssets()
        {
            LoadedRealSfxCount = 0;
            _sfxSwingClips = LoadSfxPool("knifeSlice", "knifeSlice2", "drawKnife1", "drawKnife2", "drawKnife3");
            _sfxLightPunchClips = LoadSfxPool("impactPunch_medium_000", "impactPunch_medium_001", "impactPunch_medium_002", "impactPunch_medium_003");
            _sfxLightSteelClips = LoadSfxPool("chop", "impactMetal_medium_000", "impactMetal_medium_001", "impactMetal_medium_002", "impactMetal_medium_003");
            _sfxHeavyPunchClips = LoadSfxPool("impactPunch_heavy_000", "impactPunch_heavy_001", "impactPunch_heavy_002", "impactPunch_heavy_003");
            _sfxHeavySteelClips = LoadSfxPool("impactMetal_heavy_000", "impactMetal_heavy_001", "impactMetal_heavy_002", "impactMetal_heavy_003");
            _sfxShieldBlockClips = LoadSfxPool("impactPlate_medium_000", "impactPlate_medium_001", "impactPlate_medium_002", "impactPlate_medium_003");
            _sfxShieldRingClips = LoadSfxPool("impactMetal_light_000", "impactMetal_light_001", "impactMetal_light_002");
            _sfxParryBellClips = LoadSfxPool("impactBell_heavy_000", "impactBell_heavy_001", "impactBell_heavy_002");
            _sfxParryPlateClips = LoadSfxPool("impactPlate_heavy_000", "impactPlate_heavy_001", "impactPlate_heavy_002");
            _sfxGuardBreakClips = LoadSfxPool("impactMining_000", "impactMining_001", "impactMining_002", "impactMining_003");
            _sfxGearClankClips = LoadSfxPool("impactTin_medium_000", "impactTin_medium_001", "impactTin_medium_002", "impactTin_medium_003", "metalPot1", "metalPot2");
            _sfxBarrelWoodClips = LoadSfxPool("impactWood_heavy_000", "impactWood_heavy_001", "impactWood_heavy_002", "impactWood_heavy_003");
            _sfxGroundSlamClips = LoadSfxPool("impactMining_000", "impactMining_001", "impactMining_002", "impactMining_003");
            _sfxDodgeClothClips = LoadSfxPool("cloth1", "cloth2", "cloth3", "cloth4");
            _sfxPlayerHurtClips = LoadSfxPool("impactPunch_heavy_000", "impactPunch_heavy_001", "dropLeather");
            _sfxUiClickClips = LoadSfxPool("metalClick", "metalLatch");
            _sfxFootstepClips = LoadSfxPool("footstep_carpet_000", "footstep_carpet_001", "footstep_carpet_002", "footstep_carpet_003", "footstep_carpet_004");
        }

        private void Play2D(AudioClip clip, float scale, float pitchMin, float pitchMax)
        {
            if (clip == null || _uiSfxSource == null) return;
            _uiSfxSource.pitch = Random.Range(pitchMin, pitchMax);
            _uiSfxSource.PlayOneShot(clip, scale);
        }

        private void PlayWorld(AudioClip clip, Vector3 worldPos, float scale, float pitchMin, float pitchMax)
        {
            if (clip == null || _worldSfxSource == null) return;
            _worldSfxSource.transform.position = worldPos;
            _worldSfxSource.pitch = Random.Range(pitchMin, pitchMax);
            _worldSfxSource.PlayOneShot(clip, scale);
        }

        private void BuildAllClips()
        {
            LoadRealSfxAssets();
            _swordSwingClip = CreateWhooshClip("SFX_SwordSwing", 0.17f, 1050f, 220f, 0.62f);
            _dodgeClip = CreateWhooshClip("SFX_Dodge", 0.14f, 520f, 180f, 0.42f);
            _swordHitClip = CreateFleshHitClip("SFX_FleshHit", 0.21f, heavy: false);
            _heavyHitClip = CreateFleshHitClip("SFX_FleshHeavyHit", 0.28f, heavy: true);
            _enemyGruntClips = new[]
            {
                CreateVocalGruntClip("SFX_GruntA", 0.16f, 175f, 118f, 301),
                CreateVocalGruntClip("SFX_GruntB", 0.19f, 205f, 132f, 409),
                CreateVocalGruntClip("SFX_GruntC", 0.15f, 158f, 102f, 521)
            };
            _shieldBlockClip = CreateMetalClangClip("SFX_ShieldBlock", 0.30f, parry: false);
            _perfectParryClip = CreateMetalClangClip("SFX_PerfectParry", 0.42f, parry: true);
            _guardBreakClip = CreateGuardBreakClip("SFX_GuardBreak", 0.44f);
            _crowdCheerSmallClip = CreateCrowdCheerClip("SFX_CrowdCheerSmall", 1.35f, big: false);
            _crowdCheerBigClip = CreateCrowdCheerClip("SFX_CrowdCheerBig", 2.15f, big: true);
            _pickupHealClip = CreatePickupClip("SFX_PickupHeal", 0.34f, rage: false);
            _pickupRageClip = CreatePickupClip("SFX_PickupRage", 0.42f, rage: true);
            _playerHurtClip = CreateHurtClip("SFX_PlayerHurt", 0.25f);
            _enemyDefeatClip = CreateDefeatEnemyClip("SFX_EnemyDefeat", 0.36f);
            _victoryClip = CreateVictoryFanfareClip("SFX_Victory", 0.90f);
            _defeatClip = CreateDefeatStingClip("SFX_Defeat", 0.80f);
            _uiClickClip = CreateUiClickClip("SFX_UiClick", 0.024f);
            _gearClankClip = CreateGearClankClip("SFX_GearClank", 0.28f);
            _specialCastClip = CreateSpecialCastClip("SFX_SpecialCast", 0.34f);
            _groundSlamClip = CreateGroundSlamClip("SFX_GroundSlam", 0.46f);
            _spikeTrapClip = CreateSpikeTrapClip("SFX_SpikeTrap", 0.24f);
            _barrelBreakClip = CreateBarrelBreakClip("SFX_BarrelBreak", 0.30f);
            _fireBurnClip = CreateFireBurnClip("SFX_FireBurn", 0.36f);
            _waveHornClip = CreateWaveHornClip("SFX_WaveHorn", 1.15f);
            _ambientClip = CreateAmbientClip("AMB_ArenaWind", 6.0f);
        }

        private static AudioClip MakeClip(string clipName, float[] samples)
        {
            ApplyEdgeFade(samples, 0.005f);
            var clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static void ApplyEdgeFade(float[] samples, float fadeSeconds)
        {
            int fadeCount = Mathf.Min(Mathf.RoundToInt(fadeSeconds * SampleRate), samples.Length / 2);
            for (int i = 0; i < fadeCount; i++)
            {
                float gain = (float)i / fadeCount;
                samples[i] *= gain;
                samples[samples.Length - 1 - i] *= gain;
            }
        }

        private static AudioClip CreateWhooshClip(string name, float dur, float startFreq, float endFreq, float amp)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(name.GetHashCode());
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Sin(t * Mathf.PI) * Mathf.Pow(1f - t, 0.45f);
                float cutoff = Mathf.Lerp(startFreq, endFreq, t);
                float alpha = Mathf.Clamp01(cutoff / SampleRate * 6.28f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += alpha * (white - lp);
                phase += (2f * Mathf.PI * Mathf.Lerp(startFreq * 0.45f, endFreq * 0.5f, t)) / SampleRate;
                float tone = Mathf.Sin(phase) * 0.22f;
                data[i] = Mathf.Clamp((lp * 1.75f + tone) * env * amp, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateFleshHitClip(string name, float dur, bool heavy)
        {
            // Organic meaty impact + sharp wet flesh-cut slice — ZERO metallic sine ringing!
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(heavy ? 5209 : 4201);
            float phase = 0f;
            float subPhase = 0f;
            float lpSlice = 0f;
            float lpBody = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // 1. Deep fleshy body thump (warm low-mid punch 138Hz -> 42Hz)
                float thudEnv = Mathf.Exp(-t * (heavy ? 10.5f : 14.5f));
                float bodyFreq = Mathf.Lerp(heavy ? 142f : 132f, heavy ? 38f : 48f, Mathf.Pow(t, 0.52f));
                phase += (2f * Mathf.PI * bodyFreq) / SampleRate;
                subPhase += (2f * Mathf.PI * Mathf.Lerp(82f, 34f, t)) / SampleRate;
                float bodyPunch = Mathf.Sin(phase) * thudEnv * (heavy ? 0.90f : 0.76f)
                                + Mathf.Sin(subPhase) * Mathf.Exp(-t * 9f) * (heavy ? 0.45f : 0.25f);

                // 2. Crisp organic flesh-slice transient (fast filtered noise sweep, NO metallic tone!)
                float sliceCutoff = Mathf.Lerp(heavy ? 2400f : 2900f, 520f, Mathf.Pow(t, 0.45f));
                float sliceAlpha = Mathf.Clamp01(sliceCutoff / SampleRate * 6.28f);
                lpSlice += sliceAlpha * (white - lpSlice);
                float sliceEnv = Mathf.Sin(Mathf.Clamp01(t / 0.09f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * (heavy ? 16f : 22f));
                float fleshSlice = (white * 0.28f + lpSlice * 1.15f) * sliceEnv * (heavy ? 0.72f : 0.62f);

                // 3. Soft leather/flesh slap texture
                lpBody += 0.10f * (white - lpBody);
                float wetSlap = lpBody * Mathf.Exp(-t * 18f) * 0.55f;

                data[i] = Mathf.Clamp((float)System.Math.Tanh((bodyPunch + fleshSlice + wetSlap) * 1.25f), -0.96f, 0.96f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateVocalGruntClip(string name, float dur, float f0Start, float f0End, int seed)
        {
            // Synthesized stylized gladiator pain grunt ("ugh!" / "gah!") using glottal pulse + vowel formants
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(seed);
            float glottalPhase = 0f;
            float f1Phase = 0f;
            float f2Phase = 0f;
            float breathLp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float f0 = Mathf.Lerp(f0Start, f0End, Mathf.Pow(t, 0.65f));
                glottalPhase += f0 / SampleRate;
                if (glottalPhase >= 1f) glottalPhase -= 1f;

                // Soft glottal saw/pulse excites mouth formants (~620Hz & ~1180Hz "uh/ah")
                float pulse = Mathf.Sin(glottalPhase * Mathf.PI * 2f) * 0.65f
                            + Mathf.Sin(glottalPhase * Mathf.PI * 4f) * 0.35f;
                f1Phase += (2f * Mathf.PI * Mathf.Lerp(660f, 520f, t)) / SampleRate;
                f2Phase += (2f * Mathf.PI * Mathf.Lerp(1220f, 960f, t)) / SampleRate;
                float formant = (Mathf.Sin(f1Phase) * 0.55f + Mathf.Sin(f2Phase) * 0.30f) * (0.5f + 0.5f * pulse);

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                breathLp += 0.14f * (white - breathLp);
                float breath = breathLp * 0.42f;

                float attack = Mathf.Clamp01(t / 0.09f);
                float decay = Mathf.Exp(-t * 4.8f);
                float env = attack * decay;

                data[i] = Mathf.Clamp((float)System.Math.Tanh((formant + breath) * env * 1.45f), -0.92f, 0.92f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateMetalClangClip(string name, float dur, bool parry)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(parry ? 8841 : 7731);
            float[] freqs = parry
                ? new[] { 740f, 1110f, 1660f, 2490f }
                : new[] { 620f, 945f, 1480f, 2210f };
            float[] amps = { 0.38f, 0.30f, 0.24f, 0.16f };
            float[] decays = parry
                ? new[] { 6.5f, 8.5f, 11.5f, 15f }
                : new[] { 10f, 13f, 18f, 24f };

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float time = (float)i / SampleRate;
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[k] * time) * amps[k] * Mathf.Exp(-t * decays[k]);
                float strike = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 50f) * 0.42f;
                data[i] = Mathf.Clamp(sum + strike, -0.96f, 0.96f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateGuardBreakClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(3317);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float time = (float)i / SampleRate;
                phase += (2f * Mathf.PI * Mathf.Lerp(260f, 46f, Mathf.Pow(t, 0.55f))) / SampleRate;
                float boom = Mathf.Sin(phase) * Mathf.Exp(-t * 7f) * 0.72f;
                float shatter = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 14f) * 0.65f;
                float crack = (Mathf.Sin(2f * Mathf.PI * 410f * time) + Mathf.Sin(2f * Mathf.PI * 890f * time))
                              * Mathf.Exp(-t * 18f) * 0.32f;
                data[i] = Mathf.Clamp((float)System.Math.Tanh((boom + shatter + crack) * 1.2f), -0.96f, 0.96f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateCrowdCheerClip(string name, float dur, bool big)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(big ? 6113 : 5113);
            float bp1 = 0f, bp2 = 0f, lp = 0f, clapHp = 0f, prevWhite = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float time = (float)i / SampleRate;
                // Swell up fast, hold stadium roar, taper out smoothly
                float rise = Mathf.Clamp01(t / 0.14f);
                float fall = Mathf.Pow(1f - Mathf.Clamp01((t - 0.22f) / 0.78f), 1.25f);
                float env = rise * fall;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Multi-formant stadium voice roar (~340-920 Hz)
                lp += 0.16f * (white - lp);
                bp1 += 0.052f * (white - bp1);
                bp2 = lp - bp1;

                // Crisp scattered stadium hand-claps during big cheers
                clapHp = clapHp * 0.65f + (white - prevWhite) * 0.35f;
                prevWhite = white;
                float clapGate = big
                    ? (0.45f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Sin(time * 23.5f)), 4f))
                    : 0.18f;
                float claps = clapHp * clapGate * 0.48f;

                float flutter = 0.76f + 0.24f * Mathf.Sin(time * (big ? 19f : 14f)) * Mathf.Cos(time * 7.3f);
                float choral = (Mathf.Sin(2f * Mathf.PI * 220f * time)
                             + 0.55f * Mathf.Sin(2f * Mathf.PI * 330f * time)
                             + 0.35f * Mathf.Sin(2f * Mathf.PI * 440f * time)) * 0.075f;

                float sample = ((bp2 * 2.6f + bp1 * 0.8f + choral) * flutter + claps) * env * (big ? 0.96f : 0.72f);
                data[i] = Mathf.Clamp((float)System.Math.Tanh(sample), -0.94f, 0.94f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreatePickupClip(string name, float dur, bool rage)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            float[] notes = rage
                ? new[] { 440f, 554.37f, 659.25f, 880f }
                : new[] { 587.33f, 783.99f, 1174.66f };
            float step = dur / notes.Length;

            for (int i = 0; i < count; i++)
            {
                float time = (float)i / SampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float local = time - n * step * 0.72f;
                    if (local < 0f || local > step * 1.4f) continue;
                    float u = local / (step * 1.4f);
                    float env = Mathf.Clamp01(local / 0.01f) * Mathf.Exp(-u * 4.2f);
                    float wave = Mathf.Sin(2f * Mathf.PI * notes[n] * time);
                    if (rage) wave += 0.35f * Mathf.Sin(2f * Mathf.PI * notes[n] * 2f * time);
                    sum += wave * env * 0.32f;
                }
                data[i] = Mathf.Clamp(sum, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateHurtClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(155f, 58f, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float wave = (Mathf.Sin(phase) + 0.40f * Mathf.Sin(phase * 2f)) * Mathf.Exp(-t * 9.5f) * 0.72f;
                data[i] = Mathf.Clamp(wave, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateDefeatEnemyClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(9001);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float time = (float)i / SampleRate;
                float note = (t < 0.45f) ? 440f : 330f;
                float localT = (t < 0.45f) ? t / 0.45f : (t - 0.45f) / 0.55f;
                float tone = Mathf.Sin(2f * Mathf.PI * note * time) * Mathf.Exp(-localT * 6f) * 0.35f;
                float rattle = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 12f) * 0.25f;
                data[i] = Mathf.Clamp(tone + rattle, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateVictoryFanfareClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float[] starts = { 0.00f, 0.14f, 0.28f, 0.42f };
            float[] lens = { 0.22f, 0.22f, 0.22f, 0.48f };

            for (int i = 0; i < count; i++)
            {
                float time = (float)i / SampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float local = time - starts[n];
                    if (local < 0f || local > lens[n]) continue;
                    float u = local / lens[n];
                    float attack = Mathf.Clamp01(local / 0.015f);
                    float decay = Mathf.Exp(-u * 2.8f);
                    float fundamental = Mathf.Sin(2f * Mathf.PI * notes[n] * time);
                    float harmonic = 0.30f * Mathf.Sin(2f * Mathf.PI * notes[n] * 2f * time);
                    sum += (fundamental + harmonic) * attack * decay * 0.28f;
                }
                data[i] = Mathf.Clamp(sum, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateDefeatStingClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            float[] notes = { 392.00f, 349.23f, 293.66f };
            float[] starts = { 0.00f, 0.20f, 0.40f };
            float[] lens = { 0.32f, 0.32f, 0.40f };

            for (int i = 0; i < count; i++)
            {
                float time = (float)i / SampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float local = time - starts[n];
                    if (local < 0f || local > lens[n]) continue;
                    float u = local / lens[n];
                    float attack = Mathf.Clamp01(local / 0.02f);
                    float decay = Mathf.Exp(-u * 3.0f);
                    sum += Mathf.Sin(2f * Mathf.PI * notes[n] * time) * attack * decay * 0.32f;
                }
                data[i] = Mathf.Clamp(sum, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateUiClickClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(101);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.25f * (white - lp);
                float ping = Mathf.Sin(2f * Mathf.PI * 1240f * i / SampleRate) * 0.25f;
                data[i] = Mathf.Clamp((lp * 0.7f + ping) * Mathf.Exp(-t * 10f), -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateGearClankClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(515);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float time = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 9.5f);
                // Hollow cartoon bronze helmet clink-ping!
                float bell = Mathf.Sin(2f * Mathf.PI * 690f * time) * 0.42f
                           + Mathf.Sin(2f * Mathf.PI * 1140f * time) * 0.34f
                           + Mathf.Sin(2f * Mathf.PI * 1890f * time) * 0.22f;
                float click = ((float)(rng.NextDouble() * 2.0 - 1.0)) * Mathf.Exp(-t * 48f) * 0.45f;
                data[i] = Mathf.Clamp((bell * env + click) * 0.82f, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateSpecialCastClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(616);
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(260f, 780f, t * t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Sin(t * Mathf.PI) * Mathf.Exp(-t * 1.4f);
                float tone = (Mathf.Sin(phase) * 0.45f + Mathf.Sin(phase * 1.5f) * 0.22f) * env;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.16f * (white - lp);
                float rush = lp * env * 0.55f;
                data[i] = Mathf.Clamp((float)System.Math.Tanh((tone + rush) * 1.35f), -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateGroundSlamClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(717);
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(155f, 38f, Mathf.Pow(t, 0.42f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float boom = Mathf.Sin(phase) * Mathf.Exp(-t * 4.5f) * 0.85f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.12f * (white - lp);
                float rubble = lp * Mathf.Exp(-t * 5.2f) * 0.65f;
                data[i] = Mathf.Clamp((float)System.Math.Tanh((boom + rubble) * 1.5f), -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateSpikeTrapClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(818);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float time = (float)i / SampleRate;
                float snap = ((float)(rng.NextDouble() * 2.0 - 1.0)) * Mathf.Exp(-t * 24f) * 0.65f;
                float metal = (Mathf.Sin(2f * Mathf.PI * 1420f * time) * 0.35f + Mathf.Sin(2f * Mathf.PI * 2280f * time) * 0.25f) * Mathf.Exp(-t * 14f);
                data[i] = Mathf.Clamp((snap + metal) * 0.9f, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateBarrelBreakClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(919);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float time = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.28f * (white - lp);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 75f, t) * time) * Mathf.Exp(-t * 9f) * 0.55f;
                float splinter = lp * (Mathf.Exp(-t * 10f) + 0.35f * Mathf.Exp(-Mathf.Abs(t - 0.22f) * 32f)) * 0.72f;
                data[i] = Mathf.Clamp((float)System.Math.Tanh((thud + splinter) * 1.4f), -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateFireBurnClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(1020);
            float bp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                bp = bp * 0.82f + white * 0.18f;
                float env = Mathf.Sin(Mathf.Min(1f, t * 4f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 3.8f);
                float crackle = Mathf.Abs(white) > 0.94f ? white * 0.45f : 0f;
                data[i] = Mathf.Clamp((bp * 0.75f + crackle) * env * 1.2f, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateWaveHornClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                // Dramatic Roman bronze war-horn rising fifth (D3 -> A3)
                float freq = t < 0.35f ? 146.83f : Mathf.Lerp(146.83f, 220.00f, Mathf.Clamp01((t - 0.35f) / 0.14f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float attack = Mathf.Clamp01(t / 0.08f);
                float release = Mathf.Clamp01((1f - t) / 0.28f);
                float brass = Mathf.Sin(phase) * 0.50f + Mathf.Sin(phase * 2f) * 0.28f + Mathf.Sin(phase * 3f) * 0.16f + Mathf.Sin(phase * 4f) * 0.08f;
                data[i] = Mathf.Clamp((float)System.Math.Tanh(brass * 1.35f) * attack * release * 0.72f, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateAmbientClip(string name, float dur)
        {
            int count = Mathf.RoundToInt(dur * SampleRate);
            var data = new float[count];
            var rng = new System.Random(2026);
            float brown = 0f;
            float lpCrowd = 0f, bpCrowd = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float time = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // Warm Mediterranean arena breeze
                brown = Mathf.Clamp(brown * 0.992f + white * 0.035f, -0.7f, 0.7f);
                float swell = 0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI);
                float warmDrone = Mathf.Sin(2f * Mathf.PI * 110f * i / SampleRate) * 0.040f * swell;

                // Living 264-spectator Colosseum background murmur (~280-650 Hz gentle voice-band bed)
                lpCrowd += 0.095f * (white - lpCrowd);
                bpCrowd += 0.035f * (white - bpCrowd);
                float murmurBand = lpCrowd - bpCrowd;
                float crowdPulse = 0.68f + 0.32f * Mathf.Sin(t * 2f * Mathf.PI * 2f + Mathf.Cos(time * 3.1f) * 0.45f);
                float crowdMurmur = murmurBand * 0.68f * crowdPulse;

                data[i] = Mathf.Clamp((brown * 0.48f * swell) + warmDrone + crowdMurmur, -0.8f, 0.8f);
            }

            int seam = Mathf.RoundToInt(0.18f * SampleRate);
            for (int i = 0; i < seam; i++)
            {
                float w = (float)i / seam;
                data[i] = Mathf.Lerp(data[count - seam + i], data[i], w);
            }
            return MakeClip(name, data);
        }
    }
}
