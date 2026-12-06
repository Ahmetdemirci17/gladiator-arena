using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Spinning world-space golden diamond reticle hovering on the player's currently locked-on gladiator.
    /// </summary>
    public class LockOnIndicator : MonoBehaviour
    {
        [SerializeField] private RectTransform diamondRect;
        [SerializeField] private CanvasGroup canvasGroup;

        private GladiatorCombat _target;
        private float _spinAngle;

        public void Configure(RectTransform diamond, CanvasGroup group)
        {
            diamondRect = diamond;
            canvasGroup = group;
        }

        public void SetTarget(GladiatorCombat target)
        {
            _target = target;
            UpdateVisibility();
        }

        private void Start()
        {
            UpdateVisibility();
        }

        private void LateUpdate()
        {
            bool visible = _target != null && _target.IsAlive &&
                           (ArenaGameLoop.Instance == null || ArenaGameLoop.Instance.State == RunState.Playing);

            if (canvasGroup != null)
                canvasGroup.alpha = visible ? 1f : 0f;

            if (!visible)
                return;

            transform.position = _target.transform.position + Vector3.up * 1.45f;

            Camera cam = Camera.main;
            if (cam != null)
                transform.rotation = cam.transform.rotation;

            _spinAngle = (_spinAngle + Time.unscaledDeltaTime * 95f) % 360f;
            float pulse = 1.0f + 0.12f * Mathf.Sin(Time.unscaledTime * 7.5f);
            if (diamondRect != null)
            {
                diamondRect.localRotation = Quaternion.Euler(0f, 0f, 45f + _spinAngle);
                diamondRect.localScale = Vector3.one * pulse;
            }
        }

        private void UpdateVisibility()
        {
            if (canvasGroup != null)
                canvasGroup.alpha = (_target != null && _target.IsAlive) ? 1f : 0f;
        }
    }
}
