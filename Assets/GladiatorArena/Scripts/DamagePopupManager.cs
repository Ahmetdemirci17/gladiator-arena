using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Pooled world-space floating combat text (-24, BLOK, SAVUŞTURMA!) for crisp hit confirmation.
    /// Zero per-hit Instantiate/Destroy or coroutine allocations.
    /// </summary>
    public class DamagePopupManager : MonoBehaviour
    {
        public static DamagePopupManager Instance { get; private set; }

        private sealed class PopupEntry
        {
            public GameObject Root;
            public TextMeshProUGUI Label;
            public Vector3 StartPos;
            public Vector3 Drift;
            public Color BaseColor;
            public float BaseScale;
            public float Elapsed;
            public float Duration;
            public bool Active;
        }

        private const int PoolSize = 18;
        private readonly List<PopupEntry> _pool = new List<PopupEntry>(PoolSize);
        private TMP_FontAsset _font;

        private void Awake()
        {
            Instance = this;
            _font = TMP_Settings.defaultFontAsset;
            BuildPool();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void BuildPool()
        {
            _pool.Clear();
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject($"CombatPopup_{i}");
                go.transform.SetParent(transform, false);

                var canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.sortingOrder = 25;

                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(260f, 64f);
                rt.localScale = Vector3.one * 0.012f;

                var textGo = new GameObject("Text");
                textGo.transform.SetParent(go.transform, false);
                var trt = textGo.AddComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                var tmp = textGo.AddComponent<TextMeshProUGUI>();
                if (_font != null) tmp.font = _font;
                tmp.fontSize = 36f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.characterSpacing = 4f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.raycastTarget = false;
                tmp.outlineWidth = 0.24f;
                tmp.outlineColor = ArenaPalette.ShadowDark;
                tmp.color = ArenaPalette.GoldAccent;

                go.SetActive(false);

                _pool.Add(new PopupEntry
                {
                    Root = go,
                    Label = tmp,
                    Active = false
                });
            }
        }

        public void SpawnPopup(Vector3 worldPos, string text, Color color, float scaleMultiplier = 1f, float duration = 0.68f)
        {
            PopupEntry entry = AcquireEntry();
            if (entry == null) return;

            entry.Active = true;
            entry.Elapsed = 0f;
            entry.Duration = Mathf.Max(0.25f, duration);
            entry.StartPos = worldPos + new Vector3(Random.Range(-0.22f, 0.22f), 0.35f, Random.Range(-0.22f, 0.22f));
            entry.Drift = new Vector3(Random.Range(-0.35f, 0.35f), 0.95f, Random.Range(-0.35f, 0.35f));
            entry.BaseColor = color;
            entry.BaseScale = 0.012f * scaleMultiplier;

            entry.Label.text = text;
            entry.Label.color = color;
            entry.Root.transform.position = entry.StartPos;
            entry.Root.transform.localScale = Vector3.one * (entry.BaseScale * 0.25f);
            entry.Root.SetActive(true);
        }

        private PopupEntry AcquireEntry()
        {
            PopupEntry oldest = null;
            float maxElapsed = -1f;

            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].Active)
                    return _pool[i];

                if (_pool[i].Elapsed > maxElapsed)
                {
                    maxElapsed = _pool[i].Elapsed;
                    oldest = _pool[i];
                }
            }
            return oldest;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            Camera cam = Camera.main;
            Quaternion camRot = cam != null ? cam.transform.rotation : Quaternion.identity;

            for (int i = 0; i < _pool.Count; i++)
            {
                PopupEntry e = _pool[i];
                if (!e.Active) continue;

                e.Elapsed += dt;
                float u = Mathf.Clamp01(e.Elapsed / e.Duration);
                if (u >= 1f)
                {
                    e.Active = false;
                    e.Root.SetActive(false);
                    continue;
                }

                // Pop scale in over first 28% using OutBack, then settle gently
                float popT = Mathf.Clamp01(u / 0.28f);
                float scaleFactor = u < 0.28f
                    ? Mathf.Lerp(0.30f, 1.0f, Ease.OutBack(popT))
                    : Mathf.Lerp(1.0f, 0.86f, (u - 0.28f) / 0.72f);

                float rise = Ease.OutCubic(u);
                e.Root.transform.position = e.StartPos + e.Drift * rise;
                e.Root.transform.rotation = camRot;
                e.Root.transform.localScale = Vector3.one * (e.BaseScale * Mathf.Max(0.05f, scaleFactor));

                float alpha = u > 0.62f ? Mathf.Lerp(1f, 0f, (u - 0.62f) / 0.38f) : 1f;
                e.Label.color = ArenaPalette.WithAlpha(e.BaseColor, alpha);
            }
        }
    }
}
