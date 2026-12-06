using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Centralized game-feel coordinator: Cinemachine Impulse camera shake, single-owner hit-stop,
    /// and screen flash events. Hit-stop and strong shake scope to player-involved impacts so
    /// distant AI-vs-AI duels never freeze the player's camera.
    /// </summary>
    public class ArenaFeel : MonoBehaviour
    {
        public static ArenaFeel Instance { get; private set; }

        [Header("Tunables")]
        [SerializeField] private float hitShakeForce = 0.42f;
        [SerializeField] private float heavyShakeForce = 0.68f;
        [SerializeField] private float blockShakeForce = 0.24f;
        [SerializeField] private float parryShakeForce = 0.38f;
        [SerializeField] private float hitStopDuration = 0.068f;
        [SerializeField] private float heavyHitStopDuration = 0.108f;
        [SerializeField] private float parryHitStopDuration = 0.075f;
        [SerializeField] private float hitStopTimeScale = 0.045f;

        [SerializeField] private CinemachineImpulseSource impulseSource;

        private Coroutine _hitStopRoutine;

        public event Action<Color, float, float> FlashRequested;

        public float HitShakeForce { get => hitShakeForce; set => hitShakeForce = value; }
        public float HitStopDuration { get => hitStopDuration; set => hitStopDuration = value; }

        private void Awake()
        {
            Instance = this;
            EnsureImpulseSource();
        }

        private void OnDestroy()
        {
            CancelHitStop();
            if (Instance == this)
                Instance = null;
        }

        public void EnsureImpulseSource()
        {
            if (impulseSource == null)
                impulseSource = GetComponent<CinemachineImpulseSource>();
            if (impulseSource == null)
                impulseSource = gameObject.AddComponent<CinemachineImpulseSource>();

            impulseSource.ImpulseDefinition.ImpulseChannel = 1;
            impulseSource.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulseSource.ImpulseDefinition.ImpulseDuration = 0.19f;
            impulseSource.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            impulseSource.DefaultVelocity = new Vector3(0.45f, -0.85f, 0.30f);
        }

        public void TriggerCombatImpact(
            Vector3 worldPos,
            bool wasBlocked,
            bool heavy = false,
            bool involvesPlayer = true,
            bool perfectParry = false)
        {
            EnsureImpulseSource();

            Vector3 dir = new Vector3(
                UnityEngine.Random.Range(-0.65f, 0.65f),
                -0.85f,
                UnityEngine.Random.Range(-0.55f, 0.55f)).normalized;

            if (!involvesPlayer)
            {
                // Subtle distant arena rumble only when AI clash happens right next to the player
                Camera cam = Camera.main;
                if (cam != null && Vector3.Distance(cam.transform.position, worldPos) < 9.5f)
                    impulseSource.GenerateImpulseAtPositionWithVelocity(worldPos, dir * 0.09f);
                return;
            }

            float force = perfectParry
                ? parryShakeForce
                : (wasBlocked ? blockShakeForce : (heavy ? heavyShakeForce : hitShakeForce));

            impulseSource.GenerateImpulseAtPositionWithVelocity(worldPos, dir * force);

            if (perfectParry)
            {
                StartHitStop(parryHitStopDuration, 0.04f);
                FlashRequested?.Invoke(ArenaPalette.BlockTint, 0.22f, 0.11f);
            }
            else if (wasBlocked)
            {
                StartHitStop(0.032f, 0.14f);
            }
            else if (hitStopDuration > 0.005f)
            {
                float dur = heavy ? heavyHitStopDuration : hitStopDuration;
                StartHitStop(dur, hitStopTimeScale);
                if (heavy)
                    FlashRequested?.Invoke(ArenaPalette.GoldAccent, 0.16f, 0.09f);
            }
        }

        public void TriggerDamageFlash()
        {
            FlashRequested?.Invoke(ArenaPalette.DangerBright, 0.38f, 0.18f);
        }

        public void TriggerMilestoneFlash()
        {
            FlashRequested?.Invoke(ArenaPalette.GoldAccent, 0.50f, 0.22f);
        }

        public void CancelHitStop()
        {
            if (_hitStopRoutine != null)
            {
                StopCoroutine(_hitStopRoutine);
                _hitStopRoutine = null;
            }
        }

        private void StartHitStop(float duration, float scale)
        {
            if (ArenaGameLoop.Instance != null && ArenaGameLoop.Instance.State != RunState.Playing)
                return;

            CancelHitStop();
            _hitStopRoutine = StartCoroutine(HitStopCoroutine(duration, scale));
        }

        private IEnumerator HitStopCoroutine(float duration, float scale)
        {
            Time.timeScale = scale;
            float end = Time.unscaledTime + duration;
            while (Time.unscaledTime < end)
                yield return null;

            if (ArenaGameLoop.Instance == null || ArenaGameLoop.Instance.State != RunState.Paused)
                Time.timeScale = 1f;

            _hitStopRoutine = null;
        }
    }
}
