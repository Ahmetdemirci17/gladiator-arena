using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Smoothly animated world-space health bar floating above an enemy gladiator.
    /// Billboards toward the active main camera and hides cleanly on Title or Death.
    /// </summary>
    public class EnemyHealthBar : MonoBehaviour
    {
        [SerializeField] private GladiatorCombat targetCombat;
        [SerializeField] private UnityEngine.UI.Image fillImage;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 2.38f, 0f);

        private float _displayedFill = 1f;
        private float _targetFill = 1f;

        public void Configure(GladiatorCombat combat, UnityEngine.UI.Image fill, CanvasGroup group)
        {
            targetCombat = combat;
            fillImage = fill;
            canvasGroup = group;
        }

        private void Start()
        {
            if (targetCombat == null)
                targetCombat = GetComponentInParent<GladiatorCombat>();

            if (fillImage != null)
            {
                if (fillImage.sprite == null)
                    fillImage.sprite = ArenaPalette.GetSolidSprite();
                fillImage.type = UnityEngine.UI.Image.Type.Filled;
                fillImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                fillImage.color = ArenaPalette.EnemyHealthFill;
            }

            if (targetCombat != null)
            {
                targetCombat.HealthChanged += OnHealthChanged;
                _displayedFill = targetCombat.HealthNormalized;
                _targetFill = _displayedFill;
                if (fillImage != null) fillImage.fillAmount = _displayedFill;
            }
        }

        private void OnDestroy()
        {
            if (targetCombat != null)
                targetCombat.HealthChanged -= OnHealthChanged;
        }

        private void OnHealthChanged(float current, float max)
        {
            _targetFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void LateUpdate()
        {
            if (targetCombat == null)
                return;

            bool shouldShow = targetCombat.IsAlive &&
                              (ArenaGameLoop.Instance == null || ArenaGameLoop.Instance.State == RunState.Playing);

            if (canvasGroup != null)
                canvasGroup.alpha = shouldShow ? 1f : 0f;

            if (!shouldShow)
                return;

            float heightScale = targetCombat.HeightScale * targetCombat.transform.localScale.y;
            transform.position = targetCombat.transform.position + new Vector3(worldOffset.x, worldOffset.y * heightScale, worldOffset.z);

            Camera cam = Camera.main;
            if (cam != null)
                transform.rotation = cam.transform.rotation;

            if (fillImage != null)
            {
                _displayedFill = Mathf.MoveTowards(_displayedFill, _targetFill, Time.deltaTime * 2.8f);
                fillImage.fillAmount = _displayedFill;
            }
        }
    }
}
