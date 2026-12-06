using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Smashable cel-shaded wooden arena supply barrel.
    /// Breaking it with any melee swing, special, or hard knockback shatters it into tumbling
    /// stylized splinters and drops a Health or Rage pickup right onto the sand.
    /// Automatically respawns at the start of each new Wave!
    /// </summary>
    public class ArenaDestructibleBarrel : MonoBehaviour
    {
        public static readonly List<ArenaDestructibleBarrel> AllBarrels = new List<ArenaDestructibleBarrel>();

        [SerializeField] private ArenaPickupType dropType = ArenaPickupType.Health;
        [SerializeField] private float hitRadius = 0.85f;
        [SerializeField] private GameObject visualGroup;
        [SerializeField] private Material woodMaterial;
        [SerializeField] private Material ironMaterial;

        private bool _broken;
        private Collider _solidCollider;

        public bool IsIntact => !_broken;
        public float HitRadius => hitRadius;
        public ArenaPickupType DropType => dropType;

        public void Configure(ArenaPickupType type, GameObject visuals, Material woodMat, Material ironMat)
        {
            dropType = type;
            visualGroup = visuals;
            woodMaterial = woodMat;
            ironMaterial = ironMat;
        }

        private void OnEnable()
        {
            if (!AllBarrels.Contains(this))
                AllBarrels.Add(this);
        }

        private void OnDisable()
        {
            AllBarrels.Remove(this);
        }

        private void Awake()
        {
            _solidCollider = GetComponent<Collider>();
            if (visualGroup == null && transform.childCount > 0)
                visualGroup = transform.GetChild(0).gameObject;
        }

        public static void RespawnAllBarrels()
        {
            for (int i = 0; i < AllBarrels.Count; i++)
            {
                if (AllBarrels[i] != null)
                    AllBarrels[i].Respawn();
            }
        }

        public void Respawn()
        {
            _broken = false;
            if (visualGroup != null) visualGroup.SetActive(true);
            if (_solidCollider != null) _solidCollider.enabled = true;
            ArenaVfx.Instance?.PlaySandPuff(transform.position + Vector3.up * 0.2f, 4);
        }

        public bool TrySmash(Vector3 impactDir, bool spawnedByPlayer = true)
        {
            if (_broken) return false;
            _broken = true;

            if (visualGroup != null) visualGroup.SetActive(false);
            if (_solidCollider != null) _solidCollider.enabled = false;

            Vector3 center = transform.position + Vector3.up * 0.55f;
            ArenaVfx.Instance?.PlayWoodSplinters(center, 24);
            ArenaAudio.Instance?.PlayBarrelBreak(center);
            SpawnTumblingPlanks(center, impactDir);

            // Spawn guaranteed glowing supply pickup right where the barrel shattered!
            if (ArenaPickupSpawner.Instance != null)
                ArenaPickupSpawner.Instance.SpawnPickup(dropType, new Vector3(transform.position.x, 0f, transform.position.z));

            if (spawnedByPlayer)
            {
                string label = dropType == ArenaPickupType.Rage ? "ÖFKE FIÇISI!" : "ŞİFA FIÇISI!";
                Color col = dropType == ArenaPickupType.Rage ? ArenaPalette.RageAccent : ArenaPalette.HealAccent;
                DamagePopupManager.Instance?.SpawnPopup(center + Vector3.up * 0.6f, label, col, 1.0f, 0.85f);
            }

            return true;
        }

        private void SpawnTumblingPlanks(Vector3 origin, Vector3 hitDir)
        {
            Vector3 dir = hitDir;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();

            for (int i = 0; i < 4; i++)
            {
                var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = "BrokenBarrelPlank";
                var col = plank.GetComponent<Collider>();
                if (col != null) Destroy(col);

                plank.transform.position = origin + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(-0.15f, 0.25f), Random.Range(-0.25f, 0.25f));
                plank.transform.localScale = i == 3
                    ? new Vector3(0.45f, 0.07f, 0.14f)
                    : new Vector3(0.16f, 0.58f, 0.08f);

                var r = plank.GetComponent<Renderer>();
                if (r != null)
                {
                    Material mat = (i == 3 && ironMaterial != null) ? ironMaterial : woodMaterial;
                    if (mat != null) r.sharedMaterial = mat;
                }

                float angle = (i * 90f + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
                Vector3 burst = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(2.4f, 4.2f);
                Vector3 vel = dir * 2.5f + burst + Vector3.up * Random.Range(4.2f, 6.4f);
                Vector3 ang = new Vector3(Random.Range(-420f, 420f), Random.Range(-360f, 360f), Random.Range(-420f, 420f));

                var piece = plank.AddComponent<FlyingGearPiece>();
                piece.Launch(vel, ang, restHeight: 0.07f, isMetal: i == 3);
                Destroy(plank, 8.5f);
            }
        }
    }
}
