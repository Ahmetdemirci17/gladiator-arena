using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Zero-allocation procedural traveling-wave cloth deformer for capes, scarves, headbands,
    /// skirts/tassets, and Colosseum banners. Pins top seam vertices strictly to the pivot while
    /// billowing & rippling free edges reactively from gladiator speed, turns, attacks, and wind.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public class GladiatorClothWave : MonoBehaviour
    {
        private MeshFilter _meshFilter;
        private Mesh _instanceMesh;
        private Vector3[] _baseVerts;
        private Vector3[] _workVerts;
        private float[] _pinWeight;
        private float[] _uCoord;

        private GladiatorMotion _ownerMotion;
        private float _waveAmplitude = 0.08f;
        private float _billowBackZ = 0.14f;
        private float _waveFrequency = 5.4f;
        private float _spatialFrequency = 4.8f;
        private float _pinStartFrac = 0.05f;
        private float _phase;
        private bool _initialized;

        public float LastMaxVertexDisplacement { get; private set; }

        public void Configure(
            GladiatorMotion ownerMotion,
            float waveAmplitude = 0.085f,
            float billowBackZ = 0.14f,
            float waveFrequency = 5.4f,
            float spatialFrequency = 4.8f,
            float pinStartFrac = 0.05f,
            float phaseOffset = 0f)
        {
            _ownerMotion = ownerMotion;
            _waveAmplitude = waveAmplitude;
            _billowBackZ = billowBackZ;
            _waveFrequency = waveFrequency;
            _spatialFrequency = spatialFrequency;
            _pinStartFrac = Mathf.Clamp01(pinStartFrac);
            _phase = phaseOffset;

            EnsureInitialized();
        }

        private void Awake()
        {
            if (!_initialized)
                EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;

            _meshFilter = GetComponent<MeshFilter>();
            if (_meshFilter == null) return;

            Mesh src = _meshFilter.sharedMesh;
            if (src == null || !src.isReadable)
                return;

            _instanceMesh = Instantiate(src);
            _instanceMesh.name = $"{src.name}_ClothInst";
            _instanceMesh.MarkDynamic();
            _meshFilter.sharedMesh = _instanceMesh;

            _baseVerts = _instanceMesh.vertices;
            int count = _baseVerts.Length;
            if (count == 0) return;

            _workVerts = new Vector3[count];
            _pinWeight = new float[count];
            _uCoord = new float[count];

            float minY = float.MaxValue;
            float maxY = float.MinValue;
            float minX = float.MaxValue;
            float maxX = float.MinValue;

            for (int i = 0; i < count; i++)
            {
                Vector3 v = _baseVerts[i];
                if (v.y < minY) minY = v.y;
                if (v.y > maxY) maxY = v.y;
                if (v.x < minX) minX = v.x;
                if (v.x > maxX) maxX = v.x;
            }

            float spanY = Mathf.Max(0.01f, maxY - minY);
            float halfSpanX = (maxX - minX) * 0.5f;
            float midX = (minX + maxX) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                Vector3 v = _baseVerts[i];
                float t = Mathf.Clamp01((maxY - v.y) / spanY);
                float freeT = Mathf.Clamp01((t - _pinStartFrac) / Mathf.Max(0.05f, 1f - _pinStartFrac));
                _pinWeight[i] = freeT * freeT;
                _uCoord[i] = halfSpanX > 0.01f ? Mathf.Clamp((v.x - midX) / halfSpanX, -1f, 1f) : 0f;
                _workVerts[i] = v;
            }

            _initialized = true;
        }

        private void OnDestroy()
        {
            if (_instanceMesh != null)
            {
                if (Application.isPlaying)
                    Destroy(_instanceMesh);
                else
                    DestroyImmediate(_instanceMesh);
                _instanceMesh = null;
            }
        }

        private void LateUpdate()
        {
            if (!_initialized || _instanceMesh == null || _baseVerts == null)
                return;

            float speedN = 0f;
            float turnRate = 0f;
            float torsoTwistVel = 0f;
            bool isDodging = false;
            bool isAttacking = false;

            if (_ownerMotion != null)
            {
                speedN = _ownerMotion.CurrentSpeedNormalized;
                turnRate = _ownerMotion.CurrentTurnRate;
                torsoTwistVel = _ownerMotion.CurrentTorsoTwistVelocity;
                isDodging = _ownerMotion.IsDodging;
                isAttacking = _ownerMotion.IsAttackingMotion;
            }

            float energy = 1.0f
                         + speedN * 1.45f
                         + (isDodging ? 0.95f : 0f)
                         + (isAttacking ? 0.55f : 0f)
                         + Mathf.Clamp01(Mathf.Abs(torsoTwistVel) / 240f) * 0.65f;

            float windTime = Time.time * (_waveFrequency * (1.0f + speedN * 0.45f)) + _phase;
            float sideDrag = Mathf.Clamp(-turnRate * 0.00055f - torsoTwistVel * 0.00045f, -0.14f, 0.14f);
            float billowOffset = _billowBackZ * (0.28f + speedN * 0.95f + (isDodging ? 0.55f : 0f));

            float maxDispSq = 0f;
            int count = _baseVerts.Length;
            for (int i = 0; i < count; i++)
            {
                float w = _pinWeight[i];
                Vector3 bv = _baseVerts[i];
                if (w <= 0.0001f)
                {
                    _workVerts[i] = bv;
                    continue;
                }

                float t = Mathf.Sqrt(w);
                float u = _uCoord[i];
                float ripple1 = Mathf.Sin(windTime - t * _spatialFrequency + u * 1.65f);
                float ripple2 = Mathf.Cos(windTime * 1.63f - t * (_spatialFrequency * 1.45f) - u * 2.2f);

                float dz = (ripple1 * 0.72f + ripple2 * 0.28f) * _waveAmplitude * energy * w - billowOffset * w;
                float dx = ((ripple1 * 0.45f - ripple2 * 0.35f) * _waveAmplitude * 0.75f * energy + sideDrag) * w;
                float dy = Mathf.Max(0f, -dz) * 0.28f;

                _workVerts[i] = new Vector3(bv.x + dx, bv.y + dy, bv.z + dz);

                float dSq = dx * dx + dy * dy + dz * dz;
                if (dSq > maxDispSq)
                    maxDispSq = dSq;
            }

            LastMaxVertexDisplacement = Mathf.Sqrt(maxDispSq);
            _instanceMesh.vertices = _workVerts;
            _instanceMesh.RecalculateNormals();
        }
    }
}
