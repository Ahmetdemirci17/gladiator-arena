using System;
using UnityEngine;

namespace GladiatorArena
{
    public enum ArenaPickupType
    {
        Health,
        Rage
    }

    /// <summary>
    /// Bobbing, spinning, glowing arena supply pickup (Health Chalice or Rage Crest).
    /// Triggered by Player Gladiator via OnTriggerEnter (with distance fallback for reliability).
    /// </summary>
    public class ArenaPickup : MonoBehaviour
    {
        [SerializeField] private ArenaPickupType pickupType = ArenaPickupType.Health;
        [SerializeField] private float healAmount = 32f;
        [SerializeField] private float rageDuration = 8f;
        [SerializeField] private Transform visualSpinRoot;

        private bool _collected;
        private float _spawnTime;
        private Vector3 _baseVisualPos;

        public ArenaPickupType PickupType => pickupType;
        public event Action<ArenaPickup> Collected;

        public void Configure(ArenaPickupType type, Transform spinRoot)
        {
            pickupType = type;
            visualSpinRoot = spinRoot;
        }

        private void Start()
        {
            _spawnTime = Time.time;
            if (visualSpinRoot != null)
                _baseVisualPos = visualSpinRoot.localPosition;
        }

        private void Update()
        {
            if (_collected) return;

            if (visualSpinRoot != null)
            {
                float t = Time.time - _spawnTime;
                visualSpinRoot.localPosition = _baseVisualPos + Vector3.up * (Mathf.Sin(t * 3.2f) * 0.14f);
                visualSpinRoot.Rotate(0f, 95f * Time.deltaTime, 0f, Space.Self);
            }

            // Distance fallback so CharacterController always triggers reliably
            var loop = ArenaGameLoop.Instance;
            if (loop != null && loop.State == RunState.Playing && loop.PlayerCombat != null && loop.PlayerCombat.IsAlive)
            {
                Vector3 diff = loop.PlayerCombat.transform.position - transform.position;
                diff.y = 0f;
                if (diff.sqrMagnitude <= 1.35f * 1.35f)
                    CollectBy(loop.PlayerCombat);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || other == null) return;
            var combat = other.GetComponentInParent<GladiatorCombat>();
            if (combat != null && combat.Team == GladiatorTeam.Player && combat.IsAlive)
                CollectBy(combat);
        }

        private void CollectBy(GladiatorCombat player)
        {
            if (_collected || player == null) return;
            _collected = true;

            bool isRage = pickupType == ArenaPickupType.Rage;
            if (isRage)
            {
                player.ApplyRageBuff(rageDuration);
                DamagePopupManager.Instance?.SpawnPopup(
                    player.transform.position + Vector3.up * 1.8f,
                    "ÖFKE +45%!",
                    ArenaPalette.RageAccent,
                    1.22f,
                    0.95f);
            }
            else
            {
                player.Heal(healAmount);
                DamagePopupManager.Instance?.SpawnPopup(
                    player.transform.position + Vector3.up * 1.8f,
                    $"+{Mathf.RoundToInt(healAmount)} CAN",
                    ArenaPalette.HealAccent,
                    1.15f,
                    0.90f);
            }

            ArenaVfx.Instance?.PlayPickupBurst(transform.position + Vector3.up * 0.7f, isRage);
            ArenaAudio.Instance?.PlayPickup(isRage);
            ArenaCrowd.Instance?.TriggerCheer(0.45f, bigCheer: false);

            var motion = player.GetComponent<GladiatorMotion>();
            motion?.TriggerDodgeSquash();

            Collected?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
