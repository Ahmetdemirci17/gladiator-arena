using UnityEngine;

namespace GladiatorArena
{
    /// <summary>
    /// Single source of color truth for the Gladiator Arena art bible.
    /// Style: Charming cel-shaded storybook Roman arena — soft 3-band toon lighting, crisp dark-ink
    /// outlines, creamy sunlit sand, cool lavender-blue shadow bounce, lively bare-chested stylized
    /// gladiators, and vivid stylized crimson blood splatters.
    /// </summary>
    public static class ArenaPalette
    {
        // Environment (bright, charming storybook Mediterranean tones)
        public static readonly Color SandFloor = Hex("#F2D9A7");
        public static readonly Color SandAccent = Hex("#DDB87C");
        public static readonly Color SandShadow = Hex("#BA925C");
        public static readonly Color StoneWall = Hex("#E5D1B0");
        public static readonly Color StoneTrim = Hex("#BA9C78");
        public static readonly Color StoneDark = Hex("#7A624E");
        public static readonly Color WoodProp = Hex("#875C3B");

        // Stylized Low-Poly Sun & Sky Shadow Tint (crisp cool bounce keeps faceted polygons super clear)
        public static readonly Color ToonShadowTint = Hex("#7B82A6");
        public static readonly Color ToonWarmShadow = Hex("#8F7C8E");
        public static readonly Color ToonRimLight = Hex("#FFF4D2");
        public static readonly Color ToonOutline = Hex("#2A2220");

        // Hero Gladiator
        public static readonly Color HeroPrimary = Hex("#D63B32");
        public static readonly Color HeroSecondary = Hex("#E2B352");

        // Rival Gladiators & 8-Character Storybook Costume Palette
        public static readonly Color EnemyPrimary = Hex("#3F78A8");
        public static readonly Color EnemySecondary = Hex("#9E886F");
        public static readonly Color EnemyChampion = Hex("#8C3E6E");

        public static readonly Color CharBoraAmber = Hex("#E58D35");
        public static readonly Color CharBoraFur = Hex("#8C603E");
        public static readonly Color CharLinaTeal = Hex("#2FA8A2");
        public static readonly Color CharNeroBlue = Hex("#3A78B8");
        public static readonly Color CharTorgRust = Hex("#8E3B2E");
        public static readonly Color CharBramForest = Hex("#3D8B55");
        public static readonly Color HairGinger = Hex("#C95B2B");
        public static readonly Color CharSeraViolet = Hex("#8A56B8");
        public static readonly Color CharKodaCoral = Hex("#EF6A45");
        public static readonly Color SpikyBlack = Hex("#262228");
        public static readonly Color CharVexEmerald = Hex("#29886B");
        public static readonly Color TurbanCream = Hex("#F5EBD6");
        public static readonly Color RubyGem = Hex("#D62839");
        public static readonly Color RosyCheek = Hex("#E8857A");
        public static readonly Color CharKenjiIndigo = Hex("#1F2A44");
        public static readonly Color CharKenjiCrimson = Hex("#C42B36");
        public static readonly Color CharRonanOlive = Hex("#4B6B44");
        public static readonly Color CharRonanBronze = Hex("#A46838");

        // Character Skin, Hair, Details (smooth hand-painted heroic tones matching reference)
        public static readonly Color SkinTone = Hex("#F5C39F");
        public static readonly Color SkinToneTan = Hex("#DEA57D");
        public static readonly Color SkinToneDeep = Hex("#B87E58");
        public static readonly Color SkinSubsurface = Hex("#D6593C");
        public static readonly Color HairDark = Hex("#3A2820");
        public static readonly Color HairChestnut = Hex("#69412C");
        public static readonly Color EyeInk = Hex("#231B1A");
        public static readonly Color EyeHighlight = Hex("#FFFDF8");
        public static readonly Color SteelBlade = Hex("#DFE7EE");
        public static readonly Color IronArmor = Hex("#9BA3AE");
        public static readonly Color IronDark = Hex("#5B626C");
        public static readonly Color LeatherDark = Hex("#4B3123");
        public static readonly Color LeatherStrap = Hex("#644330");
        public static readonly Color CrimsonTasset = Hex("#A92622");
        public static readonly Color BandageCream = Hex("#EFE2C8");

        // Accents, Blood & Feedback
        public static readonly Color GoldAccent = Hex("#F7CC54");
        public static readonly Color DangerBright = Hex("#F05D42");
        public static readonly Color BlockTint = Hex("#7ED0F0");
        public static readonly Color HealAccent = Hex("#4EC78E");
        public static readonly Color RageAccent = Hex("#FA8B16");
        public static readonly Color BloodBright = Hex("#CF232E");
        public static readonly Color BloodDark = Hex("#8A1420");

        // Crowd Tunics (cheerful harmonized Roman pastels)
        public static readonly Color CrowdTunicA = Hex("#CC6952");
        public static readonly Color CrowdTunicB = Hex("#EDE0C4");
        public static readonly Color CrowdTunicC = Hex("#5E8CB0");
        public static readonly Color CrowdTunicD = Hex("#73A06A");

        // Lighting & Stylized Sky
        public static readonly Color SunLight = Hex("#FFF4DC");
        public static readonly Color AmbientSky = Hex("#8EB5E0");
        public static readonly Color AmbientEquator = Hex("#DFC7A4");
        public static readonly Color AmbientGround = Hex("#665144");
        public static readonly Color FogColor = Hex("#E8DCBE");
        public static readonly Color SkyTop = Hex("#2F82D8");
        public static readonly Color SkyHorizon = Hex("#B6E1FA");
        public static readonly Color SkyGround = Hex("#8C6B4E");
        public static readonly Color SkyCloud = Hex("#FFF9ED");

        // Zero-RGB emission constant (never use ClearOf(colored) for HDR emission!)
        public static readonly Color EmissionOff = new Color(0f, 0f, 0f, 0f);

        // UI (Modern Deep Obsidian Slate & Antique Champagne Gold Soft-Pill Palette — eye-friendly, high-contrast, zero sharp corners)
        public static readonly Color ShadowDark = Hex("#10141D");
        public static readonly Color PanelBg = Hex("#161C28");
        public static readonly Color PanelCardBg = Hex("#1F2737");
        public static readonly Color PanelBorder = Hex("#FFFFFF");
        public static readonly Color PanelBorderDark = Hex("#3A465C");
        public static readonly Color ButtonNormal = Hex("#242D40");
        public static readonly Color ButtonHighlight = Hex("#313D56");
        public static readonly Color ButtonPressed = Hex("#1A2130");
        public static readonly Color CtaCrimson = Hex("#DC484C");
        public static readonly Color CtaCrimsonHover = Hex("#EF5E62");
        public static readonly Color TextLight = Hex("#F5F0E3");
        public static readonly Color TextOnDark = Hex("#FAF7F0");
        public static readonly Color TextMuted = Hex("#A9B4C7");
        public static readonly Color HealthFill = Hex("#E84A52");
        public static readonly Color HealthTrack = Hex("#2E2430");
        public static readonly Color StaminaFill = Hex("#36C9B8");
        public static readonly Color StaminaTrack = Hex("#1E2E38");
        public static readonly Color EnemyHealthFill = Hex("#F08A3C");
        public static readonly Color ModernSky = Hex("#4AB3E8");

        private static Sprite s_WhiteSprite;
        private static Sprite s_RoundedPanelSprite;
        private static Sprite s_RoundedBorderSprite;
        private static Sprite s_FullPillSprite;
        private static Sprite s_FullPillBorderSprite;
        private static Sprite s_CircleSprite;
        private static Sprite s_GlossyBarSprite;
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> s_UiIconCache = new System.Collections.Generic.Dictionary<string, Sprite>();
        private static Texture2D s_PaintedTorsoMuscularTex;
        private static Texture2D s_PaintedTorsoAthleticTex;
        private static Texture2D s_PaintedLimbTex;

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return new Color(0.85f, 0.72f, 0.55f, 1f);
        }

        public static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        public static Color ClearOf(Color color)
        {
            return new Color(color.r, color.g, color.b, 0f);
        }

        public static Color ShadeTint(float brightness, float warmBias = 0f)
        {
            return new Color(
                Mathf.Clamp01(brightness + warmBias * 0.09f),
                Mathf.Clamp01(brightness - warmBias * 0.03f),
                Mathf.Clamp01(brightness - warmBias * 0.10f),
                1f);
        }

        public static Sprite GetSolidSprite()
        {
            if (s_WhiteSprite != null)
                return s_WhiteSprite;

            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            {
                name = "ArenaSolidWhite",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color fill = Hex("#FFFFFF");
            var pixels = new Color[16 * 16];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = fill;
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            s_WhiteSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            s_WhiteSprite.name = "ArenaSolidSprite";
            return s_WhiteSprite;
        }

        private static float EdgeStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Crisp 9-sliced rounded panel sprite with subtle top-to-bottom depth gradient (matches Figma Bronze & Obsidian HUD).
        /// </summary>
        public static Sprite GetRoundedPanelSprite()
        {
            if (s_RoundedPanelSprite != null) return s_RoundedPanelSprite;

            const int size = 64;
            const float radius = 11f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ArenaRoundedPanelTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float innerHalf = half - radius;

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1); // 0 bottom .. 1 top
                float shade = Mathf.Lerp(0.84f, 1.08f, ny);
                if (y >= size - 4) shade = Mathf.Min(1.16f, shade + 0.08f); // subtle top bevel highlight
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - half) - innerHalf);
                    float dy = Mathf.Max(0f, Mathf.Abs(y - half) - innerHalf);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = 1f - EdgeStep(radius - 1.1f, radius + 0.4f, dist);
                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            s_RoundedPanelSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
            s_RoundedPanelSprite.name = "ArenaRoundedPanelSprite";
            return s_RoundedPanelSprite;
        }

        /// <summary>
        /// Crisp 9-sliced hollow rounded frame border sprite (tinted to bronze/gold/semantic colors).
        /// </summary>
        public static Sprite GetRoundedBorderSprite()
        {
            if (s_RoundedBorderSprite != null) return s_RoundedBorderSprite;

            const int size = 64;
            const float radius = 11f;
            const float stroke = 2.6f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ArenaRoundedBorderTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float innerHalf = half - radius;

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                float glint = Mathf.Lerp(0.86f, 1.12f, ny);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - half) - innerHalf);
                    float dy = Mathf.Max(0f, Mathf.Abs(y - half) - innerHalf);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerMask = 1f - EdgeStep(radius - 1.0f, radius + 0.4f, dist);
                    float innerMask = EdgeStep(radius - stroke - 0.8f, radius - stroke + 0.4f, dist);
                    // Also cover straight edges inside the flat margin
                    float edgeDist = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    float flatStroke = 1f - EdgeStep(stroke - 0.8f, stroke + 0.4f, edgeDist);
                    float borderAlpha = outerMask * Mathf.Max(innerMask, flatStroke);
                    pixels[y * size + x] = new Color(glint, glint, glint, borderAlpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            s_RoundedBorderSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
            s_RoundedBorderSprite.name = "ArenaRoundedBorderSprite";
            return s_RoundedBorderSprite;
        }

        /// <summary>
        /// True semicircle-end 9-sliced full capsule pill sprite (zero boxy corners at any aspect ratio!).
        /// </summary>
        public static Sprite GetFullPillSprite()
        {
            if (s_FullPillSprite != null) return s_FullPillSprite;

            const int size = 64;
            const float radius = 30.5f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ArenaFullPillTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                float shade = Mathf.Lerp(0.95f, 1.03f, ny);
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = 1f - EdgeStep(radius - 1.1f, radius + 0.4f, dist);
                    pixels[y * size + x] = new Color(Mathf.Min(1f, shade), Mathf.Min(1f, shade), Mathf.Min(1f, shade), alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            s_FullPillSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect, new Vector4(31, 0, 31, 0));
            s_FullPillSprite.name = "ArenaFullPillSprite";
            return s_FullPillSprite;
        }

        /// <summary>
        /// Whisper-thin 9-sliced full capsule hairline border sprite.
        /// </summary>
        public static Sprite GetFullPillBorderSprite()
        {
            if (s_FullPillBorderSprite != null) return s_FullPillBorderSprite;

            const int size = 64;
            const float radius = 30.5f;
            const float stroke = 2.0f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ArenaFullPillBorderTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float outer = 1f - EdgeStep(radius - 1.0f, radius + 0.4f, dist);
                    float inner = EdgeStep(radius - stroke - 0.8f, radius - stroke + 0.4f, dist);
                    float alpha = outer * inner;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            s_FullPillBorderSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect, new Vector4(31, 0, 31, 0));
            s_FullPillBorderSprite.name = "ArenaFullPillBorderSprite";
            return s_FullPillBorderSprite;
        }

        /// <summary>
        /// Smooth anti-aliased pure circle sprite for Hero Avatar Orbs and Circular [R] Key Badges.
        /// </summary>
        public static Sprite GetCircleSprite()
        {
            if (s_CircleSprite != null) return s_CircleSprite;

            const int size = 64;
            const float radius = 30.5f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ArenaCircleTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                float shade = Mathf.Lerp(0.90f, 1.08f, ny);
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = 1f - EdgeStep(radius - 1.1f, radius + 0.4f, dist);
                    pixels[y * size + x] = new Color(Mathf.Min(1f, shade), Mathf.Min(1f, shade), Mathf.Min(1f, shade), alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            s_CircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            s_CircleSprite.name = "ArenaCircleSprite";
            return s_CircleSprite;
        }

        /// <summary>
        /// Glossy vertical-sheen bar sprite for Crimson HP, Amber Stamina, Gold Special, and Boss gauges.
        /// </summary>
        public static Sprite GetGlossyBarSprite()
        {
            if (s_GlossyBarSprite != null) return s_GlossyBarSprite;

            const int w = 16;
            const int h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "ArenaGlossyBarTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                float lum = ny > 0.68f
                    ? Mathf.Lerp(1.06f, 1.24f, (ny - 0.68f) / 0.32f)
                    : Mathf.Lerp(0.70f, 1.02f, ny / 0.68f);
                Color c = new Color(Mathf.Min(1f, lum), Mathf.Min(1f, lum), Mathf.Min(1f, lum), 1f);
                for (int x = 0; x < w; x++) pixels[y * w + x] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            s_GlossyBarSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            s_GlossyBarSprite.name = "ArenaGlossyBarSprite";
            return s_GlossyBarSprite;
        }

        /// <summary>
        /// Procedural crisp 32x32 white UI icon sprites ("heart", "bolt", "swords", "shield", "crown") tinted via Image.color.
        /// </summary>
        public static Sprite GetUiIconSprite(string iconName)
        {
            if (s_UiIconCache.TryGetValue(iconName, out Sprite cached) && cached != null)
                return cached;

            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                name = $"ArenaUiIcon_{iconName}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[s * s];

            for (int y = 0; y < s; y++)
            {
                float ny = ((float)y / (s - 1)) * 2f - 1f; // -1 bottom .. +1 top
                for (int x = 0; x < s; x++)
                {
                    float nx = ((float)x / (s - 1)) * 2f - 1f; // -1 left .. +1 right
                    float a = 0f;
                    switch (iconName)
                    {
                        case "heart":
                        {
                            float ax = Mathf.Abs(nx);
                            float lobe = Mathf.Sqrt((ax - 0.34f) * (ax - 0.34f) + (ny - 0.24f) * (ny - 0.24f));
                            float tri = Mathf.Max(ax * 1.15f - (ny + 0.85f) * 0.65f, ny - 0.28f);
                            float d = Mathf.Min(lobe - 0.44f, tri);
                            a = 1f - EdgeStep(-0.08f, 0.08f, d);
                            break;
                        }
                        case "bolt":
                        {
                            // Diagonal lightning bolt
                            bool upper = ny >= -0.05f && ny <= 0.86f && nx >= (-0.18f - (0.86f - ny) * 0.45f) && nx <= (0.28f - (0.86f - ny) * 0.22f);
                            bool lower = ny >= -0.86f && ny <= 0.08f && nx >= (-0.28f + (ny + 0.86f) * 0.22f) && nx <= (0.18f + (ny + 0.86f) * 0.45f);
                            a = (upper || lower) ? 1f : 0f;
                            break;
                        }
                        case "shield":
                        {
                            float ax = Mathf.Abs(nx);
                            float maxW = ny > 0.1f ? 0.72f : Mathf.Lerp(0.06f, 0.72f, Mathf.Clamp01((ny + 0.82f) / 0.92f));
                            bool inside = ny <= 0.76f && ny >= -0.82f && ax <= maxW;
                            a = inside ? 1f : 0f;
                            break;
                        }
                        case "crown":
                        {
                            float ax = Mathf.Abs(nx);
                            bool band = ny >= -0.58f && ny <= -0.26f && ax <= 0.76f;
                            float peak = Mathf.Max(
                                1f - Mathf.Abs(nx) * 2.6f,
                                1f - Mathf.Abs(ax - 0.62f) * 3.0f);
                            bool spikes = ny >= -0.26f && ny <= (-0.26f + peak * 0.88f) && ax <= 0.76f;
                            a = (band || spikes) ? 1f : 0f;
                            break;
                        }
                        default: // "swords"
                        {
                            float d1 = Mathf.Abs(nx - ny);
                            float d2 = Mathf.Abs(nx + ny);
                            bool blade1 = d1 < 0.14f && Mathf.Abs(nx + ny) < 1.35f;
                            bool blade2 = d2 < 0.14f && Mathf.Abs(nx - ny) < 1.35f;
                            a = (blade1 || blade2) ? 1f : 0f;
                            break;
                        }
                    }
                    pixels[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
            sp.name = $"ArenaUiIconSprite_{iconName}";
            s_UiIconCache[iconName] = sp;
            return sp;
        }

        /// <summary>
        /// Soft painterly sand grain texture (gentle 8% variation so toon shading shines cleanly).
        /// </summary>
        public static Texture2D CreateSandTexture(int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "ArenaSandTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color white = Hex("#FFFFFF");
            Color warm = Hex("#EEDDC2");
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float n = Mathf.PerlinNoise(nx * 8f + 1.3f, ny * 8f + 2.7f);
                    float band = Mathf.SmoothStep(0.35f, 0.65f, n);
                    pixels[y * size + x] = Color.Lerp(warm, white, band);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>
        /// Crisp stylized ashlar stone block texture (clean pastel mortar lines).
        /// </summary>
        public static Texture2D CreateStoneTexture(int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "ArenaStoneTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color lightBlock = Hex("#FFFFFF");
            Color warmBlock = Hex("#F0E4D2");
            Color mortarCol = Hex("#BDA892");

            var pixels = new Color[size * size];
            int rows = 4;
            int cols = 2;
            int rowHeight = size / rows;
            int colWidth = size / cols;

            for (int y = 0; y < size; y++)
            {
                int row = y / rowHeight;
                int localY = y % rowHeight;
                int xOffset = (row % 2 == 1) ? colWidth / 2 : 0;

                for (int x = 0; x < size; x++)
                {
                    int shiftedX = (x + xOffset) % size;
                    int localX = shiftedX % colWidth;

                    bool mortar = localY < 4 || localX < 4;
                    float nx = (float)x / size;
                    float ny = (float)y / size;
                    float noise = Mathf.PerlinNoise(nx * 6f + 3.1f, ny * 6f + 7.4f);

                    pixels[y * size + x] = mortar
                        ? mortarCol
                        : Color.Lerp(warmBlock, lightBlock, Mathf.SmoothStep(0.3f, 0.7f, noise));
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>
        /// Organic stylized ink-splash blood decal alpha mask (central pool + droplets around rim).
        /// </summary>
        public static Texture2D CreateBloodSplatTexture(int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "ArenaBloodSplatTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color white = Hex("#FFFFFF");
            var pixels = new Color[size * size];

            Vector2[] drops =
            {
                new Vector2(0.50f, 0.50f),
                new Vector2(0.64f, 0.56f),
                new Vector2(0.36f, 0.45f),
                new Vector2(0.52f, 0.66f),
                new Vector2(0.45f, 0.34f),
                new Vector2(0.75f, 0.38f),
                new Vector2(0.24f, 0.62f),
                new Vector2(0.66f, 0.77f),
                new Vector2(0.30f, 0.27f)
            };
            float[] radii = { 0.28f, 0.16f, 0.17f, 0.15f, 0.14f, 0.085f, 0.075f, 0.065f, 0.06f };

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / (size - 1);
                    float field = 0f;
                    for (int k = 0; k < drops.Length; k++)
                    {
                        float d = Vector2.Distance(new Vector2(nx, ny), drops[k]);
                        float blob = Mathf.Clamp01(1f - (d / radii[k]));
                        field = Mathf.Max(field, blob * blob * 1.4f);
                    }
                    float wobble = (Mathf.PerlinNoise(nx * 9f + 2.1f, ny * 9f + 4.3f) - 0.5f) * 0.25f;
                    float a = Mathf.Clamp01(field + wobble);
                    pixels[y * size + x] = new Color(white.r, white.g, white.b, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>
        /// Crisp stylized round dot texture for cel-shaded blood drops, sparks, and dust particles.
        /// </summary>
        public static Texture2D CreateCircleParticleTexture(int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "ArenaCircleParticleTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color white = Hex("#FFFFFF");
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = ((float)y / (size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = 1f - Mathf.SmoothStep(0.68f, 0.96f, dist);
                    pixels[y * size + x] = new Color(white.r, white.g, white.b, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>
        /// Hand-painted stylized heroic torso muscle texture mapped cleanly onto GetHumanTorso cylindrical UVs:
        /// u=0.25 front center (pecs, sternum cleft, 6-pack abs, serratus, clavicles), u=0.75 back center (spine, scapulae, lats).
        /// </summary>
        public static Texture2D GetPaintedTorsoTexture(bool heroicMuscular)
        {
            if (heroicMuscular && s_PaintedTorsoMuscularTex != null) return s_PaintedTorsoMuscularTex;
            if (!heroicMuscular && s_PaintedTorsoAthleticTex != null) return s_PaintedTorsoAthleticTex;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = heroicMuscular ? "ArenaPaintedTorsoMuscularTex" : "ArenaPaintedTorsoAthleticTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            float strength = heroicMuscular ? 1.0f : 0.48f;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1); // 0 pelvis .. 0.50 pecs .. 0.63 collarbone .. 0.75 traps .. 1.0 neck
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size; // 0.25 front center, 0.75 back center
                    float duFront = Mathf.DeltaAngle(u * 360f, 90f) / 360f;  // -0.5..+0.5
                    float absF = Mathf.Abs(duFront);
                    float duBack = Mathf.DeltaAngle(u * 360f, 270f) / 360f;
                    float absB = Mathf.Abs(duBack);

                    float lum = 1.0f;
                    float warm = 0.0f;

                    // Subtle painterly vertical light gradient (top traps/chest brighter, lower waist/pelvis warmer-darker)
                    lum += Mathf.Lerp(-0.08f, 0.06f, Mathf.SmoothStep(0.10f, 0.78f, v));

                    // --- FRONT ANATOMY (u ≈ 0.25) ---
                    // 1. Paired Pectoral Bulge Highlights + Crisp Under-Pec Shadow Crescent + Sternum Cleft
                    float pecCenterU = 0.072f;
                    float pecDist = Mathf.Sqrt(Mathf.Pow((absF - pecCenterU) / 0.064f, 2f) + Mathf.Pow((v - 0.545f) / 0.078f, 2f));
                    float pecHighlight = Mathf.Exp(-pecDist * pecDist * 1.45f) * 0.14f;
                    lum += pecHighlight * strength;

                    // Under-pec deep hand-painted warm contour crease (curves gently upward toward armpits!)
                    float pecCreaseV = 0.448f + Mathf.Pow(Mathf.Max(0f, absF - 0.04f) / 0.11f, 2f) * 0.055f;
                    float underPec = Mathf.Exp(-Mathf.Pow((v - pecCreaseV) / 0.022f, 2f)) * Mathf.SmoothStep(0.165f, 0.015f, absF);
                    lum -= underPec * 0.28f * strength;
                    warm += underPec * 0.75f * strength;

                    // Vertical sternum cleft between left & right pectorals
                    float sternum = Mathf.Exp(-Mathf.Pow(absF / 0.016f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.525f) / 0.082f, 2f));
                    lum -= sternum * 0.22f * strength;
                    warm += sternum * 0.65f * strength;

                    // 2. Sculpted 6-Pack Abs (3 rows at v=0.38, 0.30, 0.22) + Linea Alba + Obliques
                    float[] abRows = { 0.380f, 0.295f, 0.210f };
                    for (int row = 0; row < abRows.Length; row++)
                    {
                        float abD = Mathf.Sqrt(Mathf.Pow((absF - 0.036f) / 0.028f, 2f) + Mathf.Pow((v - abRows[row]) / 0.032f, 2f));
                        lum += Mathf.Exp(-abD * abD * 1.6f) * 0.095f * strength;

                        // Horizontal tendinous shadow line right below each ab block
                        float cutV = abRows[row] - 0.040f;
                        float hCut = Mathf.Exp(-Mathf.Pow((v - cutV) / 0.012f, 2f)) * Mathf.SmoothStep(0.085f, 0.018f, absF);
                        lum -= hCut * 0.16f * strength;
                        warm += hCut * 0.48f * strength;
                    }
                    // Vertical center ab line + lateral rectus border shadows
                    float abMaskV = Mathf.SmoothStep(0.14f, 0.20f, v) * Mathf.SmoothStep(0.45f, 0.39f, v);
                    float lineaAlba = Mathf.Exp(-Mathf.Pow(absF / 0.012f, 2f)) * abMaskV;
                    float lateralAbs = Mathf.Exp(-Mathf.Pow((absF - 0.082f) / 0.020f, 2f)) * abMaskV;
                    lum -= (lineaAlba * 0.19f + lateralAbs * 0.17f) * strength;
                    warm += (lineaAlba * 0.55f + lateralAbs * 0.50f) * strength;

                    // 3. Collarbone highlight + hollow underneath + neck V-tendons
                    float clavV = 0.635f + absF * 0.16f;
                    float clavHi = Mathf.Exp(-Mathf.Pow((v - clavV) / 0.018f, 2f)) * Mathf.SmoothStep(0.15f, 0.02f, absF);
                    float clavSh = Mathf.Exp(-Mathf.Pow((v - (clavV - 0.026f)) / 0.018f, 2f)) * Mathf.SmoothStep(0.14f, 0.02f, absF);
                    lum += (clavHi * 0.11f - clavSh * 0.16f) * strength;
                    warm += clavSh * 0.45f * strength;

                    float neckV = Mathf.Exp(-Mathf.Pow((absF - Mathf.Lerp(0.012f, 0.075f, Mathf.Clamp01((v - 0.68f) / 0.22f))) / 0.015f, 2f))
                        * Mathf.SmoothStep(0.65f, 0.72f, v) * Mathf.SmoothStep(0.95f, 0.85f, v);
                    lum -= neckV * 0.15f * strength;
                    warm += neckV * 0.42f * strength;

                    // --- BACK ANATOMY (u ≈ 0.75) ---
                    float spine = Mathf.Exp(-Mathf.Pow(absB / 0.018f, 2f)) * Mathf.SmoothStep(0.12f, 0.22f, v) * Mathf.SmoothStep(0.76f, 0.66f, v);
                    lum -= spine * 0.24f * strength;
                    warm += spine * 0.65f * strength;

                    float scapD = Mathf.Sqrt(Mathf.Pow((absB - 0.085f) / 0.068f, 2f) + Mathf.Pow((v - 0.56f) / 0.095f, 2f));
                    lum += Mathf.Exp(-scapD * scapD * 1.4f) * 0.12f * strength;
                    float underScap = Mathf.Exp(-Mathf.Pow((v - 0.44f) / 0.025f, 2f)) * Mathf.SmoothStep(0.17f, 0.02f, absB);
                    lum -= underScap * 0.18f * strength;
                    warm += underScap * 0.48f * strength;

                    // Subtle side rib/lat shading & armpit AO
                    float sideRib = Mathf.Exp(-Mathf.Pow((Mathf.Abs(absF - 0.25f)) / 0.08f, 2f)) * Mathf.SmoothStep(0.16f, 0.36f, v) * Mathf.SmoothStep(0.62f, 0.46f, v);
                    lum -= sideRib * 0.10f * strength;
                    warm += sideRib * 0.25f * strength;

                    // Gentle painterly brush grain (3% organic hand-painted feel)
                    float brush = (Mathf.PerlinNoise(u * 14f + 1.7f, v * 14f + 3.2f) - 0.5f) * 0.045f;
                    lum = Mathf.Clamp(lum + brush, 0.58f, 1.16f);

                    // Warm terracotta tint in muscle crevices (classic Warcraft hand-painted skin!)
                    Color c = new Color(
                        Mathf.Clamp01(lum + warm * 0.10f),
                        Mathf.Clamp01(lum - warm * 0.09f),
                        Mathf.Clamp01(lum - warm * 0.18f),
                        1f);
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(true, false);
            if (heroicMuscular) s_PaintedTorsoMuscularTex = tex;
            else s_PaintedTorsoAthleticTex = tex;
            return tex;
        }

        /// <summary>
        /// Hand-painted muscular limb shading texture (warm joint creases + deltoid/bicep/quad muscle sheen).
        /// </summary>
        public static Texture2D GetPaintedLimbTexture()
        {
            if (s_PaintedLimbTex != null) return s_PaintedLimbTex;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "ArenaPaintedLimbTex",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                // Darker warm crease at ends (joints), warm bright muscle belly in mid-upper section
                float belly = Mathf.Sin(v * Mathf.PI);
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float ridge = Mathf.Cos(u * Mathf.PI * 4f) * 0.045f * belly;
                    float brush = (Mathf.PerlinNoise(u * 10f + 4.1f, v * 10f + 2.3f) - 0.5f) * 0.04f;
                    float lum = Mathf.Clamp(0.87f + belly * 0.17f + ridge + brush, 0.72f, 1.10f);
                    float warm = (1f - belly) * 0.36f + Mathf.Max(0f, -ridge) * 2.4f;
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(lum + warm * 0.08f),
                        Mathf.Clamp01(lum - warm * 0.07f),
                        Mathf.Clamp01(lum - warm * 0.15f),
                        1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(true, false);
            s_PaintedLimbTex = tex;
            return tex;
        }
    }
}
