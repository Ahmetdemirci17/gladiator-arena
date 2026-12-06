using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Pooled stylized blood splatter & expanding death-pool decal system on the arena sand.
    /// Zero per-hit Instantiate/Destroy allocations; smoothly pops in hit splatters and spreads
    /// pools beneath fallen gladiators.
    /// </summary>
    public class ArenaBloodSystem : MonoBehaviour
    {
        public static ArenaBloodSystem Instance { get; private set; }

        [SerializeField] private Material bloodDecalMaterial;

        private sealed class BloodDecal
        {
            public GameObject Go;
            public Transform Tr;
            public float Elapsed;
            public float GrowDuration;
            public float TargetScale;
            public bool Active;
        }

        private const int PoolSize = 48;
        private readonly List<BloodDecal> _pool = new List<BloodDecal>(PoolSize);
        private int _nextIndex;
        private Mesh _quadMesh;

        public int ActiveDecalCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _pool.Count; i++)
                    if (_pool[i].Active) c++;
                return c;
            }
        }

        public void SetBloodMaterial(Material mat)
        {
            bloodDecalMaterial = mat;
        }

        private void Awake()
        {
            Instance = this;
            EnsureMaterial();
            BuildPool();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void EnsureMaterial()
        {
            if (bloodDecalMaterial != null) return;
            Shader s = Shader.Find("GladiatorArena/StylizedBloodDecal");
            if (s == null) s = Shader.Find("Sprites/Default");
            bloodDecalMaterial = new Material(s) { name = "Mat_BloodDecalRuntime" };
            bloodDecalMaterial.SetColor("_BaseColor", ArenaPalette.WithAlpha(ArenaPalette.BloodDark, 0.92f));
            bloodDecalMaterial.SetTexture("_BaseMap", ArenaPalette.CreateBloodSplatTexture(128));
        }

        private void BuildPool()
        {
            _pool.Clear();
            var tempQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _quadMesh = tempQuad.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempQuad);

            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject($"BloodDecal_{i}");
                go.transform.SetParent(transform, false);

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _quadMesh;

                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = bloodDecalMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                go.SetActive(false);

                _pool.Add(new BloodDecal
                {
                    Go = go,
                    Tr = go.transform,
                    Active = false
                });
            }
        }

        public void SpawnHitSplatter(Vector3 worldPos, Vector3 hitDir, bool heavy)
        {
            int count = heavy ? 3 : 2;
            hitDir.y = 0f;
            if (hitDir.sqrMagnitude < 0.001f) hitDir = Vector3.forward;
            hitDir.Normalize();

            for (int i = 0; i < count; i++)
            {
                float forwardDist = Random.Range(0.25f, heavy ? 1.45f : 0.95f);
                Vector3 side = Vector3.Cross(Vector3.up, hitDir) * Random.Range(-0.55f, 0.55f);
                Vector3 spot = worldPos + hitDir * forwardDist + side;
                float size = Random.Range(heavy ? 0.65f : 0.42f, heavy ? 1.25f : 0.82f);
                PlaceDecal(spot, size, growDuration: 0.16f);
            }
        }

        public void SpawnDripDrop(Vector3 worldPos)
        {
            Vector3 spot = worldPos + new Vector3(Random.Range(-0.25f, 0.25f), 0f, Random.Range(-0.25f, 0.25f));
            PlaceDecal(spot, Random.Range(0.24f, 0.38f), growDuration: 0.12f);
        }

        public void SpawnDeathPool(Vector3 worldPos)
        {
            PlaceDecal(worldPos, Random.Range(1.65f, 2.15f), growDuration: 1.45f);
            PlaceDecal(worldPos + new Vector3(0.55f, 0f, 0.35f), Random.Range(0.75f, 1.05f), growDuration: 0.90f);
        }

        private void PlaceDecal(Vector3 worldPos, float targetSize, float growDuration)
        {
            if (_pool.Count == 0) return;

            // Clamp inside sand floor radius
            Vector2 xz = new Vector2(worldPos.x, worldPos.z);
            if (xz.magnitude > 15.2f)
                xz = xz.normalized * 15.2f;

            BloodDecal decal = _pool[_nextIndex];
            _nextIndex = (_nextIndex + 1) % _pool.Count;

            // Slight height stagger avoids z-fighting between overlapping pools
            float yHeight = 0.024f + (_nextIndex * 0.00025f);
            decal.Tr.position = new Vector3(xz.x, yHeight, xz.y);
            decal.Tr.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            decal.Tr.localScale = Vector3.one * (targetSize * 0.15f);
            decal.TargetScale = targetSize;
            decal.GrowDuration = Mathf.Max(0.05f, growDuration);
            decal.Elapsed = 0f;
            decal.Active = true;
            decal.Go.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < _pool.Count; i++)
            {
                BloodDecal d = _pool[i];
                if (!d.Active || d.Elapsed >= d.GrowDuration) continue;

                d.Elapsed += dt;
                float u = Mathf.Clamp01(d.Elapsed / d.GrowDuration);
                float eased = Ease.OutCubic(u);
                float scale = Mathf.Lerp(d.TargetScale * 0.15f, d.TargetScale, eased);
                d.Tr.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
