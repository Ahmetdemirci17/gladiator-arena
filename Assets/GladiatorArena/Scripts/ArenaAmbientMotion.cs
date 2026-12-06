using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Animates environmental secondary motion across the Colosseum:
    /// fluttering hanging banners in a warm Mediterranean breeze and stylized cel-shaded
    /// flickering brazier / plinth flames. Single flat-array update, zero allocations.
    /// </summary>
    public class ArenaAmbientMotion : MonoBehaviour
    {
        private struct AnimEntry
        {
            public Transform Target;
            public Vector3 BasePos;
            public Quaternion BaseRot;
            public Vector3 BaseScale;
            public float Phase;
            public bool IsFlameTip;
        }

        private struct LightEntry
        {
            public Light LightComp;
            public float BaseIntensity;
            public float Phase;
        }

        private readonly List<AnimEntry> _banners = new List<AnimEntry>();
        private readonly List<AnimEntry> _sails = new List<AnimEntry>();
        private readonly List<AnimEntry> _flames = new List<AnimEntry>();
        private readonly List<LightEntry> _brazierLights = new List<LightEntry>();
        private Material _emberMat;

        public int BannerCount => _banners.Count;
        public int SailCount => _sails.Count;
        public int FlameCount => _flames.Count;
        public int BrazierLightCount => _brazierLights.Count;

        private void OnEnable()
        {
            DiscoverArenaObjects();
        }

        private void DiscoverArenaObjects()
        {
            _banners.Clear();
            _sails.Clear();
            _flames.Clear();
            _brazierLights.Clear();

            GameObject arenaRoot = GameObject.Find("--- ROMAN ARENA ---");
            if (arenaRoot == null) return;

            Transform[] all = arenaRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (t == null) continue;
                string n = t.name;

                if (n.StartsWith("BannerCloth") || n.StartsWith("PodiumBanner_") || n.StartsWith("ImperialBanner_"))
                {
                    float phase = (i * 0.83f) % (Mathf.PI * 2f);
                    _banners.Add(new AnimEntry
                    {
                        Target = t,
                        BasePos = t.localPosition,
                        BaseRot = t.localRotation,
                        BaseScale = t.localScale,
                        Phase = phase
                    });

                    var mf = t.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable && mf.sharedMesh.bounds.size.y > 0.35f)
                    {
                        if (t.GetComponent<GladiatorClothWave>() == null)
                            t.gameObject.AddComponent<GladiatorClothWave>().Configure(null, 0.085f, 0.06f, 3.4f, 4.0f, 0.08f, phase);
                    }
                    else
                    {
                        var childMfs = t.GetComponentsInChildren<MeshFilter>(true);
                        for (int c = 0; c < childMfs.Length; c++)
                        {
                            var cmf = childMfs[c];
                            if (cmf == null || cmf.sharedMesh == null || !cmf.sharedMesh.isReadable) continue;
                            if (cmf.sharedMesh.bounds.size.y > 0.35f && cmf.GetComponent<GladiatorClothWave>() == null)
                                cmf.gameObject.AddComponent<GladiatorClothWave>().Configure(null, 0.085f, 0.06f, 3.4f, 4.0f, 0.08f, phase + c * 0.7f);
                        }
                    }
                }
                else if (n.StartsWith("VelariumSail_"))
                {
                    _sails.Add(new AnimEntry
                    {
                        Target = t,
                        BasePos = t.localPosition,
                        BaseRot = t.localRotation,
                        BaseScale = t.localScale,
                        Phase = (i * 0.59f) % (Mathf.PI * 2f)
                    });
                }
                else if (n == "FlameCore" || n == "FlameTip" || n.StartsWith("BrazierFlame"))
                {
                    _flames.Add(new AnimEntry
                    {
                        Target = t,
                        BasePos = t.localPosition,
                        BaseRot = t.localRotation,
                        BaseScale = t.localScale,
                        Phase = (i * 1.27f) % (Mathf.PI * 2f),
                        IsFlameTip = n == "FlameTip"
                    });

                    if (n == "FlameCore" || n.StartsWith("BrazierFlame"))
                        AttachLiveBrazierAtmosphere(t, (i * 1.27f) % (Mathf.PI * 2f));
                }
            }

            BuildArmoryWallTrophies(arenaRoot);
        }

        private static readonly float[] TrophyPilasterAnglesDeg =
        {
            37.5f, 67.5f, 127.5f, 157.5f, -142.5f, -112.5f, -52.5f, -22.5f
        };

        private void BuildArmoryWallTrophies(GameObject arenaRoot)
        {
            if (arenaRoot == null || arenaRoot.transform.Find("ArenaArmoryTrophies") != null)
                return;

            GladiatorWeaponAssetLibrary weaponLib = GladiatorWeaponAssetLibrary.Load();
            if (weaponLib == null || weaponLib.arenaTrophyShields == null || weaponLib.arenaTrophyShields.Length == 0)
                return;

            var trophyRoot = new GameObject("ArenaArmoryTrophies");
            trophyRoot.transform.SetParent(arenaRoot.transform, false);

            for (int i = 0; i < TrophyPilasterAnglesDeg.Length; i++)
            {
                float rad = TrophyPilasterAnglesDeg[i] * Mathf.Deg2Rad;
                Vector3 wallPos = new Vector3(Mathf.Sin(rad) * 22.24f, 2.95f, Mathf.Cos(rad) * 22.24f);
                Vector3 toCenter = new Vector3(-wallPos.x, 0f, -wallPos.z).normalized;

                var mount = new GameObject($"WallTrophy_{i}");
                mount.transform.SetParent(trophyRoot.transform, false);
                mount.transform.position = wallPos;
                mount.transform.rotation = Quaternion.LookRotation(toCenter, Vector3.up);

                MountedWeaponEntry shieldEntry = weaponLib.arenaTrophyShields[i % weaponLib.arenaTrophyShields.Length];
                SpawnTrophyPiece(shieldEntry, $"TrophyShield_{i}", mount.transform, Vector3.zero, 0f);

                bool useSwords = (i % 2 == 1) && weaponLib.arenaTrophySwords != null && weaponLib.arenaTrophySwords.Length > 0;
                MountedWeaponEntry[] sidePool = useSwords ? weaponLib.arenaTrophySwords : weaponLib.arenaTrophySpears;
                if (sidePool != null && sidePool.Length > 0)
                {
                    MountedWeaponEntry sideEntry = sidePool[(i / 2) % sidePool.Length];
                    SpawnTrophyPiece(sideEntry, $"TrophyWeaponL_{i}", mount.transform, new Vector3(0f, 0f, -0.05f), 34f);
                    SpawnTrophyPiece(sideEntry, $"TrophyWeaponR_{i}", mount.transform, new Vector3(0f, 0f, -0.05f), -34f);
                }
            }
        }

        private static void SpawnTrophyPiece(MountedWeaponEntry entry, string name, Transform parent, Vector3 extraOffset, float rollDeg)
        {
            if (entry == null || !entry.IsValid) return;

            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = Quaternion.Euler(0f, 0f, rollDeg) * entry.localPosition + extraOffset;
            holder.transform.localRotation = Quaternion.Euler(0f, 0f, rollDeg) * Quaternion.Euler(entry.localEulerAngles);
            holder.transform.localScale = entry.localScale;

            var model = Instantiate(entry.prefab, holder.transform, false);
            model.name = name + "_Model";
            model.transform.localPosition = Vector3.zero;

            var colliders = model.GetComponentsInChildren<Collider>(true);
            for (int c = 0; c < colliders.Length; c++)
                Destroy(colliders[c]);

            var bodies = model.GetComponentsInChildren<Rigidbody>(true);
            for (int b = 0; b < bodies.Length; b++)
                Destroy(bodies[b]);
        }

        private void AttachLiveBrazierAtmosphere(Transform flameAnchor, float phase)
        {
            if (flameAnchor == null) return;

            Transform existingGlow = flameAnchor.Find("BrazierGlowLight");
            if (existingGlow == null)
            {
                var lGo = new GameObject("BrazierGlowLight");
                lGo.transform.SetParent(flameAnchor, false);
                lGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                var ptLight = lGo.AddComponent<Light>();
                ptLight.type = LightType.Point;
                ptLight.color = ArenaPalette.Hex("#FFA038");
                ptLight.range = 10.5f;
                ptLight.intensity = 2.4f;
                ptLight.shadows = LightShadows.None;
                _brazierLights.Add(new LightEntry { LightComp = ptLight, BaseIntensity = 2.4f, Phase = phase });
            }
            else
            {
                var ptLight = existingGlow.GetComponent<Light>();
                if (ptLight != null)
                    _brazierLights.Add(new LightEntry { LightComp = ptLight, BaseIntensity = ptLight.intensity > 0.1f ? ptLight.intensity : 2.4f, Phase = phase });
            }

            if (flameAnchor.Find("BrazierEmbers") == null)
            {
                if (_emberMat == null)
                {
                    Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    _emberMat = new Material(sh) { name = "BrazierEmberMat" };
                }

                var psGo = new GameObject("BrazierEmbers");
                psGo.transform.SetParent(flameAnchor, false);
                psGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                var ps = psGo.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.playOnAwake = true;
                main.loop = true;
                main.prewarm = true;
                main.duration = 2.0f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.85f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    ArenaPalette.Hex("#FFA834"),
                    ArenaPalette.Hex("#FF521B"));
                main.gravityModifier = -0.22f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 28;

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = 9f;

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 18f;
                shape.radius = 0.24f;
                shape.rotation = new Vector3(-90f, 0f, 0f);

                var sizeOverLifetime = ps.sizeOverLifetime;
                sizeOverLifetime.enabled = true;
                sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

                var pr = psGo.GetComponent<ParticleSystemRenderer>();
                pr.sharedMaterial = _emberMat;

                ps.Play();
            }
        }

        private void Update()
        {
            float t = Time.time;

            // Gentle layered breeze on ALL hanging Colosseum banners (Podium + Imperial + Legacy)
            for (int i = 0; i < _banners.Count; i++)
            {
                AnimEntry b = _banners[i];
                if (b.Target == null) continue;
                float gust = Mathf.Sin(t * 2.1f + b.Phase) * 8.5f + Mathf.Sin(t * 4.7f + b.Phase * 1.7f) * 3.4f;
                float side = Mathf.Cos(t * 1.6f + b.Phase) * 2.8f;
                b.Target.localRotation = b.BaseRot * Quaternion.Euler(gust, 0f, side);
            }

            // Gentle Mediterranean ripple on upper Velarium shade sails
            for (int i = 0; i < _sails.Count; i++)
            {
                AnimEntry s = _sails[i];
                if (s.Target == null) continue;
                float swell = Mathf.Sin(t * 1.45f + s.Phase) * 1.8f + Mathf.Cos(t * 2.9f + s.Phase * 1.3f) * 0.7f;
                s.Target.localRotation = s.BaseRot * Quaternion.Euler(swell, 0f, 0f);
            }

            // Warm flickering firelight on every brazier
            for (int i = 0; i < _brazierLights.Count; i++)
            {
                LightEntry l = _brazierLights[i];
                if (l.LightComp == null) continue;
                float fl = 0.85f + 0.15f * Mathf.Sin(t * 9.4f + l.Phase) + 0.08f * Mathf.Cos(t * 17.2f + l.Phase * 1.7f);
                l.LightComp.intensity = l.BaseIntensity * fl;
            }

            // Lively stylized cartoon flicker + squash-stretch dance on all torch & brazier flames!
            for (int i = 0; i < _flames.Count; i++)
            {
                AnimEntry f = _flames[i];
                if (f.Target == null) continue;

                float rate = f.IsFlameTip ? 11.5f : 8.2f;
                float s1 = Mathf.Sin(t * rate + f.Phase);
                float s2 = Mathf.Cos(t * (rate * 1.43f) + f.Phase * 1.9f);
                float flickerY = 1f + s1 * (f.IsFlameTip ? 0.22f : 0.14f) + s2 * 0.06f;
                float flickerXZ = 1f - s1 * (f.IsFlameTip ? 0.10f : 0.06f);
                float twist = s2 * (f.IsFlameTip ? 14f : 7f);
                float sway = s1 * (f.IsFlameTip ? 9f : 4f);

                f.Target.localScale = new Vector3(f.BaseScale.x * flickerXZ, f.BaseScale.y * flickerY, f.BaseScale.z * flickerXZ);
                f.Target.localRotation = f.BaseRot * Quaternion.Euler(sway, twist, -sway * 0.6f);
                f.Target.localPosition = f.BasePos + new Vector3(0f, s1 * (f.IsFlameTip ? 0.045f : 0.02f), 0f);
            }
        }
    }
}
