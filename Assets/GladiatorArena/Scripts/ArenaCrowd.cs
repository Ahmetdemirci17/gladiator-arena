using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Animates stylized spectators seated across the Colosseum bleachers with gentle idle waves
    /// and synchronized leaping cheer bursts on kills, perfect parries, guard breaks, and victory.
    /// Single-component flat array update for minimal CPU overhead.
    /// </summary>
    public class ArenaCrowd : MonoBehaviour
    {
        public static ArenaCrowd Instance { get; private set; }

        [SerializeField] private List<Transform> spectators = new List<Transform>();

        private Vector3[] _baseLocalPositions;
        private Quaternion[] _baseLocalRotations;
        private Vector3[] _baseLocalScales;
        private Transform[] _armLs;
        private Transform[] _armRs;
        private float[] _phaseOffsets;
        private float[] _enthusiasm;
        private float _excitement;
        private float _excitementDecayRate = 0.42f;
        private float _cheerAudioCooldown;

        public float CurrentExcitement => _excitement;
        public int SpectatorCount => spectators != null ? spectators.Count : 0;

        public void RegisterSpectators(List<Transform> list)
        {
            spectators = list ?? new List<Transform>();
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Start()
        {
            if (spectators == null || spectators.Count == 0)
            {
                spectators = new List<Transform>();
                foreach (Transform child in transform)
                    spectators.Add(child);
            }

            int n = spectators.Count;
            _baseLocalPositions = new Vector3[n];
            _baseLocalRotations = new Quaternion[n];
            _baseLocalScales = new Vector3[n];
            _armLs = new Transform[n];
            _armRs = new Transform[n];
            _phaseOffsets = new float[n];
            _enthusiasm = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (spectators[i] != null)
                {
                    _baseLocalPositions[i] = spectators[i].localPosition;
                    _baseLocalRotations[i] = spectators[i].localRotation;
                    _baseLocalScales[i] = spectators[i].localScale;
                    _armLs[i] = spectators[i].Find("ArmL");
                    _armRs[i] = spectators[i].Find("ArmR");
                }
                _phaseOffsets[i] = (i * 0.67f) % (Mathf.PI * 2f);
                _enthusiasm[i] = 0.78f + ((i * 37) % 10) * 0.048f;
            }
        }

        public void TriggerCheer(float intensity = 0.85f, bool bigCheer = false)
        {
            _excitement = Mathf.Clamp01(Mathf.Max(_excitement, intensity));
            _excitementDecayRate = bigCheer ? 0.28f : 0.45f;

            if (_cheerAudioCooldown <= 0f)
            {
                ArenaAudio.Instance?.PlayCrowdCheer(bigCheer);
                _cheerAudioCooldown = bigCheer ? 1.8f : 1.1f;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_cheerAudioCooldown > 0f)
                _cheerAudioCooldown = Mathf.Max(0f, _cheerAudioCooldown - dt);

            if (_excitement > 0f)
                _excitement = Mathf.Max(0f, _excitement - dt * _excitementDecayRate);

            if (spectators == null || _baseLocalPositions == null || _baseLocalRotations == null || _baseLocalScales == null || _enthusiasm == null) return;

            float t = Time.time;
            float idleAmp = 0.055f;
            float cheerAmp = 0.52f * _excitement;
            float freq = Mathf.Lerp(2.3f, 9.8f, _excitement);

            for (int i = 0; i < spectators.Count; i++)
            {
                Transform s = spectators[i];
                if (s == null) continue;

                float phase = t * freq * _enthusiasm[i] + _phaseOffsets[i];
                float wave = Mathf.Sin(phase);
                float absWave = Mathf.Abs(wave);
                float jump = _excitement > 0.05f ? absWave * cheerAmp * _enthusiasm[i] : wave * idleAmp;
                Vector3 basePos = _baseLocalPositions[i];
                s.localPosition = new Vector3(basePos.x, basePos.y + jump, basePos.z);

                // Joyful cartoon squash & stretch + side-to-side sway!
                float swayRoll = Mathf.Sin(t * Mathf.Lerp(1.8f, 6.2f, _excitement) + _phaseOffsets[i] * 1.3f) * Mathf.Lerp(3.5f, 11.5f, _excitement);
                float cheerPitch = _excitement > 0.05f ? (absWave - 0.5f) * 14f * _excitement : Mathf.Cos(phase * 0.5f) * 2.5f;
                s.localRotation = _baseLocalRotations[i] * Quaternion.Euler(cheerPitch, 0f, swayRoll);

                float stretch = _excitement > 0.05f ? (absWave - 0.42f) * 0.22f * _excitement : wave * 0.03f;
                Vector3 bs = _baseLocalScales[i];
                s.localScale = new Vector3(bs.x * (1f - stretch * 0.45f), bs.y * (1f + stretch), bs.z * (1f - stretch * 0.45f));

                // Animate expressive cheering arms (idle clap/gestures -> raised pumping fists on big cheers!)
                if (_armLs != null && _armLs[i] != null)
                {
                    float liftL = _excitement > 0.05f
                        ? Mathf.Lerp(-45f, -158f, _excitement) + wave * 28f * _excitement
                        : -26f + Mathf.Sin(t * 2.4f + _phaseOffsets[i]) * 18f;
                    _armLs[i].localRotation = Quaternion.Euler(liftL, 0f, 18f + _excitement * 16f);
                }
                if (_armRs != null && _armRs[i] != null)
                {
                    float liftR = _excitement > 0.05f
                        ? Mathf.Lerp(-45f, -158f, _excitement) - wave * 28f * _excitement
                        : -26f + Mathf.Cos(t * 2.2f + _phaseOffsets[i]) * 18f;
                    _armRs[i].localRotation = Quaternion.Euler(liftR, 0f, -18f - _excitement * 16f);
                }
            }
        }
    }
}
