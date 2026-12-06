using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Detects tactical environmental knockback impacts across the arena:
    /// - Shoving a gladiator into any of the 4 flaming stone plinths deals slam damage + Burning DoT!
    /// - Slamming a gladiator forcefully into the outer Colosseum stone wall deals bonus Wall-Slam damage + stagger!
    /// - Knocking a gladiator into a wooden supply barrel shatters the barrel!
    /// </summary>
    public class ArenaHazardSystem : MonoBehaviour
    {
        public static ArenaHazardSystem Instance { get; private set; }

        [Header("Hazard Tuning")]
        [SerializeField] private float plinthTriggerRadius = 1.75f;
        [SerializeField] private float plinthMinKnockback = 4.2f;
        [SerializeField] private float plinthSlamDamage = 14f;
        [SerializeField] private float burnDuration = 3.0f;
        [SerializeField] private float burnDps = 6.0f;

        [SerializeField] private float wallMinKnockback = 5.6f;
        [SerializeField] private float wallSlamDamage = 12f;
        [SerializeField] private float hazardCooldownPerActor = 1.25f;

        private readonly List<Vector3> _plinthPositions = new List<Vector3>();
        private readonly Dictionary<GladiatorCombat, float> _lastHazardTime = new Dictionary<GladiatorCombat, float>();

        public int PlinthHazardCount => _plinthPositions.Count;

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
            DiscoverPlinths();
        }

        private void DiscoverPlinths()
        {
            _plinthPositions.Clear();
            GameObject props = GameObject.Find("ArenaProps");
            if (props != null)
            {
                for (int i = 0; i < props.transform.childCount; i++)
                {
                    Transform c = props.transform.GetChild(i);
                    if (c.name.StartsWith("StonePlinth"))
                        _plinthPositions.Add(new Vector3(c.position.x, 0f, c.position.z));
                }
            }

            if (_plinthPositions.Count == 0)
            {
                _plinthPositions.Add(new Vector3(-7.4f, 0f, -6.2f));
                _plinthPositions.Add(new Vector3(7.4f, 0f, -6.2f));
                _plinthPositions.Add(new Vector3(-7.4f, 0f, 6.2f));
                _plinthPositions.Add(new Vector3(7.4f, 0f, 6.2f));
            }
        }

        private void Update()
        {
            var loop = ArenaGameLoop.Instance;
            if (loop == null || loop.State != RunState.Playing)
                return;

            float now = Time.time;
            float wallCheckRadius = Mathf.Max(8f, loop.ArenaRadius - 0.42f);
            var gladiators = GladiatorCombat.ActiveGladiators;

            for (int i = 0; i < gladiators.Count; i++)
            {
                GladiatorCombat g = gladiators[i];
                if (g == null || !g.IsAlive) continue;

                float kbSpeed = g.KnockbackVelocity.magnitude;
                if (kbSpeed < plinthMinKnockback) continue;

                // Smash wooden barrels if a gladiator is blasted straight into one!
                Vector3 gPos = g.transform.position;
                var barrels = ArenaDestructibleBarrel.AllBarrels;
                for (int b = 0; b < barrels.Count; b++)
                {
                    var barrel = barrels[b];
                    if (barrel == null || !barrel.IsIntact) continue;
                    Vector3 bd = gPos - barrel.transform.position;
                    bd.y = 0f;
                    if (bd.sqrMagnitude <= (barrel.HitRadius + 0.55f) * (barrel.HitRadius + 0.55f))
                        barrel.TrySmash(g.KnockbackVelocity.normalized, spawnedByPlayer: true);
                }

                if (_lastHazardTime.TryGetValue(g, out float lastT) && (now - lastT) < hazardCooldownPerActor)
                    continue;

                // 1. Check knockback slam into the 4 flaming stone plinths (Braziers)
                bool triggered = false;
                for (int p = 0; p < _plinthPositions.Count; p++)
                {
                    Vector3 diff = gPos - _plinthPositions[p];
                    diff.y = 0f;
                    if (diff.sqrMagnitude <= plinthTriggerRadius * plinthTriggerRadius)
                    {
                        _lastHazardTime[g] = now;
                        Vector3 bounceDir = diff.sqrMagnitude > 0.01f ? diff.normalized : -g.KnockbackVelocity.normalized;
                        Vector3 fxPos = gPos + Vector3.up * 1.15f;
                        g.ApplyEnvironmentDamage(plinthSlamDamage, fxPos, bounceDir * 5.2f, "ALEVLİ MANGAL! -14", ArenaPalette.RageAccent, applyBlood: false, staggerDuration: 0.72f);
                        g.ApplyBurn(burnDuration, burnDps);
                        ArenaVfx.Instance?.PlayFireBurst(fxPos, 24);
                        ArenaAudio.Instance?.PlayFireBurn(fxPos);
                        ArenaCrowd.Instance?.TriggerCheer(0.65f, bigCheer: false);
                        triggered = true;
                        break;
                    }
                }
                if (triggered) continue;

                // 2. Check high-speed knockback slam into the Colosseum outer stone wall!
                if (kbSpeed >= wallMinKnockback)
                {
                    Vector2 xz = new Vector2(gPos.x, gPos.z);
                    if (xz.magnitude >= wallCheckRadius)
                    {
                        _lastHazardTime[g] = now;
                        Vector3 inward = new Vector3(-xz.x, 0f, -xz.y).normalized;
                        Vector3 fxPos = gPos + Vector3.up * 1.15f;
                        g.ApplyEnvironmentDamage(wallSlamDamage, fxPos, inward * 4.8f, "DUVARA ÇARPTI! -12", ArenaPalette.GoldAccent, applyBlood: false, staggerDuration: 0.65f);
                        ArenaVfx.Instance?.PlaySandPuff(fxPos, 14);
                        ArenaAudio.Instance?.PlayGroundSlam(fxPos);
                    }
                }
            }
        }
    }
}
