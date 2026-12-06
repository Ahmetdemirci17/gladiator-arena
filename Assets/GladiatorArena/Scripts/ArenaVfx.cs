using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Pooled, palette-strict ParticleSystems for Gladiator Arena impacts, impact flash stars,
    /// shield blocks, sand puffs, sunlit ambient dust motes, and victory celebration bursts.
    /// Zero per-event Instantiate/Destroy.
    /// </summary>
    public class ArenaVfx : MonoBehaviour
    {
        public static ArenaVfx Instance { get; private set; }

        [SerializeField] private Material particleMaterial;
        [SerializeField] private ParticleSystem hitSparkSystem;
        [SerializeField] private ParticleSystem hitFlashSystem;
        [SerializeField] private ParticleSystem blockSparkSystem;
        [SerializeField] private ParticleSystem bloodSpraySystem;
        [SerializeField] private ParticleSystem bloodDripSystem;
        [SerializeField] private ParticleSystem sandPuffSystem;
        [SerializeField] private ParticleSystem healPickupSystem;
        [SerializeField] private ParticleSystem ragePickupSystem;
        [SerializeField] private ParticleSystem victoryConfettiSystem;
        [SerializeField] private ParticleSystem shockwaveRingSystem;
        [SerializeField] private ParticleSystem gearPopSystem;
        [SerializeField] private ParticleSystem fireBurstSystem;
        [SerializeField] private ParticleSystem woodSplinterSystem;
        [SerializeField] private ParticleSystem ambientDustSystem;

        private Texture2D _bloodDropletTex;
        private Material _bloodDropletMat;

        public ParticleSystem HitSparkSystem => hitSparkSystem;
        public ParticleSystem HitFlashSystem => hitFlashSystem;
        public ParticleSystem BlockSparkSystem => blockSparkSystem;
        public ParticleSystem BloodSpraySystem => bloodSpraySystem;
        public ParticleSystem BloodDripSystem => bloodDripSystem;
        public ParticleSystem SandPuffSystem => sandPuffSystem;
        public ParticleSystem ShockwaveRingSystem => shockwaveRingSystem;
        public ParticleSystem GearPopSystem => gearPopSystem;
        public ParticleSystem VictoryConfettiSystem => victoryConfettiSystem;
        public ParticleSystem AmbientDustSystem => ambientDustSystem;

        public void SetParticleMaterial(Material mat)
        {
            particleMaterial = mat;
        }

        private void Awake()
        {
            Instance = this;
            EnsureSystems();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (_bloodDropletMat != null) Destroy(_bloodDropletMat);
            if (_bloodDropletTex != null) Destroy(_bloodDropletTex);
        }

        public void EnsureSystems()
        {
            if (particleMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                particleMaterial = new Material(shader) { name = "ArenaParticleRuntimeMat" };
            }

            if (hitSparkSystem == null)
                hitSparkSystem = CreateBurstSystem("VFX_HitSparks", ArenaPalette.GoldAccent * 1.55f, ArenaPalette.DangerBright * 1.35f, 0.44f, 0.22f, 7.4f, 1.35f);
            if (hitFlashSystem == null)
                hitFlashSystem = CreateFlashStarSystem("VFX_HitFlash");
            if (blockSparkSystem == null)
                blockSparkSystem = CreateBurstSystem("VFX_BlockSparks", ArenaPalette.BlockTint * 1.6f, ArenaPalette.GoldAccent * 1.45f, 0.38f, 0.22f, 7.8f, 0.7f);
            if (bloodSpraySystem == null)
                bloodSpraySystem = CreateBloodSpraySystem("VFX_BloodSpray");
            if (bloodDripSystem == null)
                bloodDripSystem = CreateBurstSystem("VFX_BloodDrip", ArenaPalette.BloodBright, ArenaPalette.BloodDark, 0.48f, 0.14f, 0.9f, 2.2f);
            if (sandPuffSystem == null)
                sandPuffSystem = CreateBurstSystem("VFX_SandPuffs", ArenaPalette.SandFloor, ArenaPalette.SandShadow, 0.45f, 0.36f, 2.2f, 0.35f);
            if (healPickupSystem == null)
                healPickupSystem = CreateBurstSystem("VFX_HealPickup", ArenaPalette.HealAccent * 1.4f, ArenaPalette.GoldAccent * 1.2f, 0.55f, 0.24f, 4.2f, -0.4f);
            if (ragePickupSystem == null)
                ragePickupSystem = CreateBurstSystem("VFX_RagePickup", ArenaPalette.RageAccent * 1.6f, ArenaPalette.DangerBright * 1.4f, 0.55f, 0.26f, 5.2f, -0.2f);
            if (victoryConfettiSystem == null)
                victoryConfettiSystem = CreateConfettiSystem("VFX_VictoryConfetti");
            if (shockwaveRingSystem == null)
                shockwaveRingSystem = CreateShockwaveRingSystem("VFX_ShockwaveRing");
            if (gearPopSystem == null)
                gearPopSystem = CreateBurstSystem("VFX_GearPop", ArenaPalette.GoldAccent * 1.5f, ArenaPalette.SteelBlade * 1.3f, 0.36f, 0.22f, 5.8f, 1.4f);
            if (fireBurstSystem == null)
                fireBurstSystem = CreateBurstSystem("VFX_FireBurst", ArenaPalette.RageAccent * 1.6f, ArenaPalette.GoldAccent * 1.5f, 0.45f, 0.26f, 3.8f, -0.8f);
            if (woodSplinterSystem == null)
                woodSplinterSystem = CreateBurstSystem("VFX_WoodSplinters", ArenaPalette.WoodProp, ArenaPalette.LeatherDark, 0.52f, 0.24f, 6.2f, 1.9f);
            if (ambientDustSystem == null)
                ambientDustSystem = CreateAmbientDustSystem("VFX_AmbientDust");

            ApplyCrispCartoonBloodStyle();
        }

        private void ApplyCrispCartoonBloodStyle()
        {
            if (_bloodDropletMat == null)
            {
                const int sz = 64;
                _bloodDropletTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
                {
                    name = "CrispToonBloodDropletTex",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                Color solidWhite = ArenaPalette.Hex("#FFFFFF");
                Color clearWhite = ArenaPalette.WithAlpha(solidWhite, 0f);
                var pixels = new Color[sz * sz];
                float half = (sz - 1) * 0.5f;
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float nx = (x - half) / half;
                        float ny = (y - half) / half;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        // Crisp hard-edged cel-shaded cartoon droplet with a subtle dark rim for contrast against bright sand!
                        if (r > 0.90f)
                        {
                            pixels[y * sz + x] = clearWhite;
                        }
                        else if (r > 0.74f)
                        {
                            float edge = 1f - Mathf.InverseLerp(0.74f, 0.90f, r);
                            Color rim = Color.Lerp(ArenaPalette.Hex("#881818"), solidWhite, edge);
                            pixels[y * sz + x] = ArenaPalette.WithAlpha(rim, Mathf.Clamp01((0.90f - r) / 0.08f));
                        }
                        else
                        {
                            pixels[y * sz + x] = solidWhite;
                        }
                    }
                }
                _bloodDropletTex.SetPixels(pixels);
                _bloodDropletTex.Apply();

                Shader sh = Shader.Find("Sprites/Default");
                if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                _bloodDropletMat = new Material(sh) { name = "CrispToonBloodDropletMat" };
                _bloodDropletMat.mainTexture = _bloodDropletTex;
                if (_bloodDropletMat.HasProperty("_BaseMap"))
                    _bloodDropletMat.SetTexture("_BaseMap", _bloodDropletTex);
            }

            if (bloodSpraySystem != null)
            {
                var main = bloodSpraySystem.main;
                main.startSize = new ParticleSystem.MinMaxCurve(0.095f, 0.185f);
                var r = bloodSpraySystem.GetComponent<ParticleSystemRenderer>();
                if (r != null)
                {
                    r.sharedMaterial = _bloodDropletMat;
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.045f;
                    r.lengthScale = 1.35f;
                }
            }

            if (bloodDripSystem != null)
            {
                var r = bloodDripSystem.GetComponent<ParticleSystemRenderer>();
                if (r != null)
                    r.sharedMaterial = _bloodDropletMat;
            }
        }

        public void PlayHitSparks(Vector3 position, int count = 18, bool heavy = false)
        {
            EmitBurst(hitSparkSystem, position, heavy ? count + 10 : count);
            EmitBurst(hitFlashSystem, position, heavy ? 3 : 2);
        }

        /// <summary>
        /// Organic flesh-cut impact VFX (crimson blood mist + directional blood spray — NO golden metal sparks!).
        /// </summary>
        public void PlayFleshImpact(Vector3 position, Vector3 sprayDir, bool heavy = false)
        {
            PlayBloodSpray(position, sprayDir, heavy);
            // Secondary quick radial crimson droplets right at the wound point for crisp hit confirmation
            if (bloodSpraySystem != null)
            {
                Vector3 sideDir = Vector3.Cross(Vector3.up, sprayDir.sqrMagnitude > 0.001f ? sprayDir.normalized : Vector3.forward);
                bloodSpraySystem.transform.position = position;
                bloodSpraySystem.transform.rotation = Quaternion.LookRotation((sideDir + Vector3.up * 0.4f).normalized, Vector3.up);
                bloodSpraySystem.Emit(heavy ? 14 : 8);
            }
        }

        public void PlayBloodSpray(Vector3 position, Vector3 sprayDir, bool heavy = false)
        {
            if (bloodSpraySystem == null) return;
            sprayDir.y = 0.28f;
            if (sprayDir.sqrMagnitude < 0.001f) sprayDir = Vector3.forward;
            bloodSpraySystem.transform.position = position;
            bloodSpraySystem.transform.rotation = Quaternion.LookRotation(sprayDir.normalized, Vector3.up);
            bloodSpraySystem.Emit(heavy ? 32 : 20);
        }

        public void PlayBloodDrip(Vector3 position)
        {
            EmitBurst(bloodDripSystem, position, 2);
        }

        public void PlayBlockSparks(Vector3 position, int count = 18)
        {
            EmitBurst(blockSparkSystem, position, count);
            EmitBurst(hitFlashSystem, position, 2);
        }

        public void PlayGuardBreakBurst(Vector3 position)
        {
            EmitBurst(hitSparkSystem, position, 26);
            EmitBurst(blockSparkSystem, position, 18);
            EmitBurst(hitFlashSystem, position, 4);
        }

        public void PlayPickupBurst(Vector3 position, bool isRage)
        {
            EmitBurst(isRage ? ragePickupSystem : healPickupSystem, position, 20);
            EmitBurst(hitFlashSystem, position, 2);
        }

        public void PlaySandPuff(Vector3 position, int count = 5)
        {
            EmitBurst(sandPuffSystem, position, count);
        }

        public void PlayVictoryConfetti(Vector3 position, int count = 42)
        {
            if (victoryConfettiSystem == null) return;
            victoryConfettiSystem.transform.position = position;
            victoryConfettiSystem.Emit(count);
        }

        public void PlayShockwaveRing(Vector3 position, int count = 38)
        {
            if (shockwaveRingSystem != null)
            {
                shockwaveRingSystem.transform.position = new Vector3(position.x, 0.22f, position.z);
                shockwaveRingSystem.Emit(count);
            }
            EmitBurst(sandPuffSystem, new Vector3(position.x, 0.16f, position.z), 16);
            EmitBurst(hitFlashSystem, position + Vector3.up * 0.45f, 4);
        }

        public void PlayWhirlwindBurst(Vector3 position)
        {
            if (shockwaveRingSystem != null)
            {
                shockwaveRingSystem.transform.position = position + Vector3.up * 0.95f;
                shockwaveRingSystem.Emit(14);
            }
            EmitBurst(hitSparkSystem, position + Vector3.up * 1.0f, 10);
        }

        public void PlayGearPopBurst(Vector3 position)
        {
            EmitBurst(gearPopSystem, position, 16);
            EmitBurst(hitFlashSystem, position, 2);
        }

        public void PlayFireBurst(Vector3 position, int count = 18)
        {
            EmitBurst(fireBurstSystem, position, count);
        }

        public void PlayWoodSplinters(Vector3 position, int count = 22)
        {
            EmitBurst(woodSplinterSystem, position, count);
            EmitBurst(sandPuffSystem, position, 8);
        }

        private static void EmitBurst(ParticleSystem ps, Vector3 position, int count)
        {
            if (ps == null) return;
            ps.transform.position = position;
            ps.Emit(count);
        }

        private ParticleSystem CreateFlashStarSystem(string childName)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.10f, 0.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 0.90f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                ArenaPalette.GoldAccent * 1.6f,
                ArenaPalette.TextLight * 1.3f);
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.04f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1.15f, 1f, 0f));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(ArenaPalette.GoldAccent, 0f), new GradientColorKey(ArenaPalette.DangerBright, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            return ps;
        }

        private ParticleSystem CreateBloodSpraySystem(string childName)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.36f, 0.60f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 6.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.29f);
            main.startColor = new ParticleSystem.MinMaxGradient(ArenaPalette.BloodBright, ArenaPalette.BloodDark);
            main.gravityModifier = 1.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 240;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 36f;
            shape.radius = 0.08f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1.0f, 1f, 0.20f));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(ArenaPalette.Hex("#FFFFFF"), 0f), new GradientColorKey(ArenaPalette.Hex("#D8B8B8"), 0.85f) },
                new[] { new GradientAlphaKey(1.0f, 0f), new GradientAlphaKey(0.95f, 0.70f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            return ps;
        }

        private ParticleSystem CreateBurstSystem(
            string childName,
            Color colorA,
            Color colorB,
            float lifetime,
            float startSize,
            float startSpeed,
            float gravity)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.65f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(startSpeed * 0.55f, startSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.65f, startSize);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 160;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.14f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(colorA, 0f), new GradientColorKey(colorB, 0.7f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            return ps;
        }

        private ParticleSystem CreateConfettiSystem(string childName)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 6.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(ArenaPalette.GoldAccent, ArenaPalette.HeroPrimary);
            main.gravityModifier = 0.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 128;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.4f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;

            return ps;
        }

        private ParticleSystem CreateShockwaveRingSystem(string childName)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.50f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7.5f, 11.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
            main.startColor = new ParticleSystem.MinMaxGradient(ArenaPalette.GoldAccent, ArenaPalette.SandFloor);
            main.gravityModifier = 0.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 180;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.45f;
            shape.radiusThickness = 0.05f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1.0f, 1f, 0.1f));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(ArenaPalette.Hex("#FFFFFF"), 0f), new GradientColorKey(ArenaPalette.SandFloor, 1f) },
                new[] { new GradientAlphaKey(0.96f, 0f), new GradientAlphaKey(0.75f, 0.6f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            return ps;
        }

        private ParticleSystem CreateAmbientDustSystem(string childName)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 3.2f, 0f);

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                ArenaPalette.WithAlpha(ArenaPalette.SunLight, 0.55f),
                ArenaPalette.WithAlpha(ArenaPalette.GoldAccent, 0.36f));
            main.gravityModifier = -0.015f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 26f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 19.5f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(ArenaPalette.GoldAccent, 0f), new GradientColorKey(ArenaPalette.SandFloor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.45f, 0.25f), new GradientAlphaKey(0.45f, 0.75f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;

            if (!ps.isPlaying)
                ps.Play();

            return ps;
        }
    }
}
