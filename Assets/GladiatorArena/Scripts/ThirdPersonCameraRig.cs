using Unity.Cinemachine;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Drives Cinemachine 6.6 / 3.x third-person gameplay camera (with smooth Lock-On target framing)
    /// and slow-orbit Title camera. Avoids CinemachineDeoccluder recursion and keeps comfortable
    /// distance inside the circular stone Colosseum wall.
    /// </summary>
    public class ThirdPersonCameraRig : MonoBehaviour
    {
        [Header("Targets & Cameras")]
        [SerializeField] private Transform playerTarget;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private CinemachineCamera gameplayCamera;
        [SerializeField] private CinemachineCamera titleCamera;
        [SerializeField] private Transform titleOrbitPivot;

        [Header("Tuning")]
        [SerializeField] private float pivotHeight = 1.48f;
        [SerializeField] private float defaultYaw = 0f;
        [SerializeField] private float defaultPitch = 16f;
        [SerializeField] private float minPitch = -8f;
        [SerializeField] private float maxPitch = 46f;
        [SerializeField] private float baseCameraDistance = 5.8f;
        [SerializeField] private float wallSafeRadius = 21.0f;
        [SerializeField] private float titleOrbitSpeed = 1.15f;
        [SerializeField] private float lockOnTrackSpeed = 8.0f;

        private CinemachineThirdPersonFollow _thirdPersonFollow;
        private Transform _lockOnTarget;
        private float _yaw;
        private float _pitch;
        private float _titleAngle;

        public float Yaw => _yaw;
        public float Pitch => _pitch;
        public float ConfiguredDistance => baseCameraDistance;
        public CinemachineCamera GameplayCamera => gameplayCamera;
        public CinemachineCamera TitleCamera => titleCamera;

        public void Configure(
            Transform player,
            Transform pivot,
            CinemachineCamera gameplayCam,
            CinemachineCamera titleCam,
            Transform titlePivot)
        {
            playerTarget = player;
            cameraPivot = pivot;
            gameplayCamera = gameplayCam;
            titleCamera = titleCam;
            titleOrbitPivot = titlePivot;
        }

        public void SetLockOnTarget(Transform target)
        {
            _lockOnTarget = target;
        }

        private void Awake()
        {
            _yaw = defaultYaw;
            _pitch = defaultPitch;

            if (gameplayCamera != null)
            {
                _thirdPersonFollow = gameplayCamera.GetComponent<CinemachineThirdPersonFollow>();
                if (_thirdPersonFollow != null)
                {
                    _thirdPersonFollow.CameraDistance = baseCameraDistance;
                    _thirdPersonFollow.AvoidObstacles.Enabled = false;
                }
            }
        }

        private void Start()
        {
            if (ArenaGameLoop.Instance != null)
            {
                ArenaGameLoop.Instance.StateChanged += OnRunStateChanged;
                ApplyCameraPriorities(ArenaGameLoop.Instance.State);
            }

            if (playerTarget != null)
            {
                _yaw = playerTarget.eulerAngles.y;
                SnapPivotToPlayer();
            }
        }

        private void OnDestroy()
        {
            if (ArenaGameLoop.Instance != null)
                ArenaGameLoop.Instance.StateChanged -= OnRunStateChanged;
        }

        public void AddLookDelta(float deltaYaw, float deltaPitch)
        {
            _yaw = (_yaw + deltaYaw) % 360f;
            _pitch = Mathf.Clamp(_pitch - deltaPitch, minPitch, maxPitch);
        }

        public void SetAngles(float yaw, float pitch)
        {
            _yaw = yaw;
            _pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            float unscaledDt = Time.unscaledDeltaTime;
            float dt = Time.deltaTime;

            if (titleOrbitPivot != null)
            {
                _titleAngle = (_titleAngle + titleOrbitSpeed * unscaledDt) % 360f;
                // Gentle flattering showcase sway around the front 3/4 portrait view so the selected warrior + 7 rivals shine!
                float swayYaw = Mathf.Sin(_titleAngle) * 14f;
                titleOrbitPivot.rotation = Quaternion.Euler(0f, swayYaw, 0f);
            }

            if (playerTarget == null || cameraPivot == null)
                return;

            // Smoothly steer camera yaw/pitch to frame Player + Locked Target cleanly
            if (_lockOnTarget != null && dt > 0f)
            {
                Vector3 toTarget = _lockOnTarget.position - playerTarget.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.04f)
                {
                    float desiredYaw = Quaternion.LookRotation(toTarget.normalized, Vector3.up).eulerAngles.y;
                    float damp = 1f - Mathf.Exp(-lockOnTrackSpeed * dt);
                    _yaw = Mathf.LerpAngle(_yaw, desiredYaw, damp);
                    _pitch = Mathf.Lerp(_pitch, 18f, damp * 0.6f);
                }
            }

            Vector3 desiredPos = playerTarget.position + Vector3.up * pivotHeight;
            cameraPivot.position = desiredPos;
            cameraPivot.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            if (_thirdPersonFollow != null)
            {
                Vector3 backDir = -(cameraPivot.rotation * Vector3.forward);
                Vector3 projectedCam = desiredPos + backDir * baseCameraDistance;
                float camDistFromCenter = new Vector2(projectedCam.x, projectedCam.z).magnitude;
                float targetDistance = baseCameraDistance;

                if (camDistFromCenter > wallSafeRadius)
                {
                    float overshoot = camDistFromCenter - wallSafeRadius;
                    targetDistance = Mathf.Clamp(baseCameraDistance - overshoot * 0.65f, baseCameraDistance * 0.84f, baseCameraDistance);
                }

                _thirdPersonFollow.CameraDistance = Mathf.Lerp(
                    _thirdPersonFollow.CameraDistance,
                    targetDistance,
                    1f - Mathf.Exp(-8f * dt));
            }
        }

        private void SnapPivotToPlayer()
        {
            if (playerTarget == null || cameraPivot == null) return;
            cameraPivot.position = playerTarget.position + Vector3.up * pivotHeight;
            cameraPivot.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void OnRunStateChanged(RunState state)
        {
            ApplyCameraPriorities(state);
        }

        private void ApplyCameraPriorities(RunState state)
        {
            bool isTitle = state == RunState.Title;

            if (titleCamera != null)
            {
                titleCamera.Priority.Enabled = true;
                titleCamera.Priority.Value = isTitle ? 30 : 5;
            }

            if (gameplayCamera != null)
            {
                gameplayCamera.Priority.Enabled = true;
                gameplayCamera.Priority.Value = isTitle ? 10 : 30;
            }
        }
    }
}
