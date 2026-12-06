using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GladiatorArena
{
    /// <summary>
    /// Procedural Hand-Painted Stylized Heroic Gladiator & 8-Weapon Builder.
    /// Constructs smooth-shaded muscular heroic anatomy (sculpted pectorals, abs, deltoids, forearms/hands,
    /// thighs/calves, bare feet in open Roman sandals), studded leather chest harnesses & limb wraps,
    /// layered crimson warrior tassets, hammered iron/gold helmets with fanned feather crests, beveled
    /// shoulder pauldrons, and 8 forged dark-iron & gleaming silver-edged weapons.
    /// Strictly uses GladiatorArena/StylizedToon (smooth hand-painted shading + skin subsurface warmth).
    /// </summary>
    public static class GladiatorRigBuilder
    {
        private static readonly Dictionary<string, Material> s_MaterialCache = new Dictionary<string, Material>();
        private static Shader s_ToonShader;

        private static Material GetLowPolyMaterial(
            Color baseColor,
            float specStrength = 0.08f,
            float rimStrength = 0.24f,
            string tag = "std",
            float subsurface = 0.0f,
            float flatShading = 0.0f,
            Texture2D baseMap = null)
        {
            Color32 c32 = baseColor;
            int specKey = Mathf.RoundToInt(specStrength * 100f);
            int sssKey = Mathf.RoundToInt(subsurface * 100f);
            string texKey = baseMap != null ? baseMap.name : "notex";
            string key = $"v3_{c32.r}_{c32.g}_{c32.b}_{specKey}_{sssKey}_{tag}_{texKey}";
            if (s_MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            if (s_ToonShader == null)
                s_ToonShader = Shader.Find("GladiatorArena/StylizedToon");

            Shader shader = s_ToonShader != null ? s_ToonShader : Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader) { name = $"RuntimeHeroic_{tag}_{c32.r}_{c32.g}_{c32.b}" };

            if (baseMap != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseMap);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", ArenaPalette.ToonShadowTint);
            if (mat.HasProperty("_SpecColor")) mat.SetColor("_SpecColor", ArenaPalette.ToonRimLight);
            if (mat.HasProperty("_SpecStrength")) mat.SetFloat("_SpecStrength", specStrength);
            if (mat.HasProperty("_SpecSize")) mat.SetFloat("_SpecSize", 0.90f);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", ArenaPalette.ToonRimLight);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", rimStrength);
            if (mat.HasProperty("_RimPower")) mat.SetFloat("_RimPower", 3.6f);
            if (mat.HasProperty("_SubsurfaceColor")) mat.SetColor("_SubsurfaceColor", ArenaPalette.SkinSubsurface);
            if (mat.HasProperty("_SubsurfaceStrength")) mat.SetFloat("_SubsurfaceStrength", subsurface);
            if (mat.HasProperty("_UseVertexColor")) mat.SetFloat("_UseVertexColor", 1.0f);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", ArenaPalette.EmissionOff);
            if (mat.HasProperty("_FlatShading")) mat.SetFloat("_FlatShading", flatShading);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", 0.0f);

            s_MaterialCache[key] = mat;
            return mat;
        }

        public static void ApplyCharacterVisuals(GameObject gladiatorRoot, GladiatorCharacterSpec spec, bool isPlayer)
        {
            if (gladiatorRoot == null) return;

            Transform visualRoot = gladiatorRoot.transform.Find("VisualRoot");
            if (visualRoot == null)
            {
                var vrGo = new GameObject("VisualRoot");
                vrGo.transform.SetParent(gladiatorRoot.transform, false);
                visualRoot = vrGo.transform;
            }
            else
            {
                for (int i = visualRoot.childCount - 1; i >= 0; i--)
                {
                    Transform ch = visualRoot.GetChild(i);
                    ch.SetParent(null);
                    ch.gameObject.SetActive(false);
                    if (Application.isPlaying)
                        Object.Destroy(ch.gameObject);
                    else
                        Object.DestroyImmediate(ch.gameObject);
                }
            }

            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = Vector3.one;

            // Grounded heroic human proportions: open Roman sandal soles ALWAYS sit cleanly at exact world y = 0!
            float h = spec.HeightScale;
            float w = spec.TorsoWidthScale;
            float d = spec.BellyDepthScale;
            float lLen = spec.LegLengthScale * h;
            float limbT = spec.LimbThicknessScale;

            float kneeDrop = 0.37f * lLen;
            float calfDrop = 0.30f * lLen;
            float hipY = kneeDrop + calfDrop + 0.065f;
            float hipSpread = 0.145f * w;
            float bootLocalY = -(calfDrop + 0.01f);

            float torsoY = hipY + 0.34f * h;
            float headY = 0.535f * h;

            TorsoBuildType build = spec.HasRoundBelly
                ? TorsoBuildType.StoutBelly
                : (w >= 1.20f ? TorsoBuildType.HeroicBrute : (w <= 0.86f ? TorsoBuildType.Slim : TorsoBuildType.Athletic));

            bool isRefGladiator = spec.Id == GladiatorCharacterId.Bram;
            bool usesTassets = build != TorsoBuildType.Slim;

            // Smooth Hand-Painted Heroic Materials (hand-painted muscular skin maps + subsurface warmth + brushed steel sheen)
            Material skinMat = GetLowPolyMaterial(spec.SkinColor, 0.14f, 0.24f, "skin", subsurface: 0.40f);
            Material torsoSkinMat = GetLowPolyMaterial(spec.SkinColor, 0.16f, 0.24f, "tskin", subsurface: 0.42f,
                baseMap: ArenaPalette.GetPaintedTorsoTexture(heroicMuscular: build != TorsoBuildType.Slim));
            Material limbSkinMat = GetLowPolyMaterial(spec.SkinColor, 0.15f, 0.24f, "lskin", subsurface: 0.40f,
                baseMap: ArenaPalette.GetPaintedLimbTexture());
            Material mouthMat = GetLowPolyMaterial(ArenaPalette.SkinSubsurface, 0.04f, 0.05f, "mouth");
            Material hairMat = GetLowPolyMaterial(spec.HairColor, 0.10f, 0.20f, "hair");
            Material primaryMat = GetLowPolyMaterial(spec.PrimaryColor, 0.10f, 0.24f, "prim");
            Material secondaryMat = GetLowPolyMaterial(spec.SecondaryColor, 0.42f, 0.30f, "sec");
            Material accentMat = GetLowPolyMaterial(spec.AccentColor, 0.34f, 0.28f, "acc");
            Material leatherMat = GetLowPolyMaterial(ArenaPalette.LeatherDark, 0.14f, 0.18f, "lth");
            Material leatherStrapMat = GetLowPolyMaterial(ArenaPalette.LeatherStrap, 0.16f, 0.20f, "lstr");
            Material creamMat = GetLowPolyMaterial(ArenaPalette.BandageCream, 0.06f, 0.20f, "crm");
            Material steelMat = GetLowPolyMaterial(ArenaPalette.SteelBlade, 0.74f, 0.42f, "stl");
            Material ironMat = GetLowPolyMaterial(ArenaPalette.IronArmor, 0.66f, 0.38f, "iron");
            Material ironDarkMat = GetLowPolyMaterial(ArenaPalette.IronDark, 0.46f, 0.26f, "idrk");
            Material goldMat = GetLowPolyMaterial(ArenaPalette.GoldAccent, 0.58f, 0.36f, "gld");
            Material woodMat = GetLowPolyMaterial(ArenaPalette.WoodProp, 0.08f, 0.16f, "wd");
            Material eyeMat = GetLowPolyMaterial(ArenaPalette.EyeInk, 0.24f, 0.06f, "eye");
            Material eyeSparkleMat = GetLowPolyMaterial(ArenaPalette.EyeHighlight, 0.0f, 0.0f, "eyehi");
            Material blushMat = GetLowPolyMaterial(ArenaPalette.RosyCheek, 0.04f, 0.10f, "blush");

            Material studMat = isRefGladiator ? ironMat : (isPlayer ? goldMat : ironMat);

            // 1. SCULPTED MUSCULAR LEGS, LEATHER STRAPS & OPEN ROMAN SANDALS
            Mesh thighMesh = LowPolyMeshLibrary.GetThigh();
            Mesh calfMesh = LowPolyMeshLibrary.GetCalf();
            Mesh sandalStrapsMesh = LowPolyMeshLibrary.GetSandalSoleAndStraps();
            Mesh sandalFootMesh = LowPolyMeshLibrary.GetSandalFoot();
            Mesh bandStrapMesh = LowPolyMeshLibrary.GetLimbStrap(crossed: false);
            Mesh crossedStrapMesh = LowPolyMeshLibrary.GetLimbStrap(crossed: true);

            Transform leftLegPivot = CreatePivot("LeftLegPivot", visualRoot, new Vector3(-hipSpread, hipY, 0f));
            CreateMeshPart(thighMesh, "Thigh", leftLegPivot, Vector3.zero, Vector3.zero, new Vector3(limbT, lLen, limbT), limbSkinMat);
            if (usesTassets)
                CreateMeshPart(bandStrapMesh, "ThighStrapL", leftLegPivot, new Vector3(0f, -0.155f * lLen, 0.010f * limbT), Vector3.zero, new Vector3(limbT * 1.12f, 1.0f, limbT * 1.15f), leatherStrapMat);
            Transform leftKneePivot = CreatePivot("LeftKneePivot", leftLegPivot, new Vector3(0f, -kneeDrop, 0f));
            CreateMeshPart(calfMesh, "ShinGuard", leftKneePivot, Vector3.zero, Vector3.zero, new Vector3(limbT, lLen, limbT), limbSkinMat);
            CreateMeshPart(crossedStrapMesh, "CalfWrapL", leftKneePivot, new Vector3(0f, -0.175f * lLen, -0.009f * limbT), Vector3.zero, new Vector3(limbT * 0.96f, lLen * 1.15f, limbT * 1.00f), leatherMat);
            CreateMeshPart(sandalStrapsMesh, "Sandal", leftKneePivot, new Vector3(0f, bootLocalY, 0f), Vector3.zero, new Vector3(limbT, 1f, limbT), leatherMat);
            CreateMeshPart(sandalFootMesh, "SandalFoot", leftKneePivot, new Vector3(0f, bootLocalY, 0f), Vector3.zero, new Vector3(limbT, 1f, limbT), skinMat);

            Transform rightLegPivot = CreatePivot("RightLegPivot", visualRoot, new Vector3(hipSpread, hipY, 0f));
            CreateMeshPart(thighMesh, "Thigh", rightLegPivot, Vector3.zero, Vector3.zero, new Vector3(limbT, lLen, limbT), limbSkinMat);
            if (usesTassets)
                CreateMeshPart(bandStrapMesh, "ThighStrapR", rightLegPivot, new Vector3(0f, -0.155f * lLen, 0.010f * limbT), Vector3.zero, new Vector3(limbT * 1.12f, 1.0f, limbT * 1.15f), leatherStrapMat);
            Transform rightKneePivot = CreatePivot("RightKneePivot", rightLegPivot, new Vector3(0f, -kneeDrop, 0f));
            CreateMeshPart(calfMesh, "ShinGuard", rightKneePivot, Vector3.zero, Vector3.zero, new Vector3(limbT, lLen, limbT), limbSkinMat);
            CreateMeshPart(crossedStrapMesh, "CalfWrapR", rightKneePivot, new Vector3(0f, -0.175f * lLen, -0.009f * limbT), new Vector3(0f, 180f, 0f), new Vector3(limbT * 0.96f, lLen * 1.15f, limbT * 1.00f), leatherMat);
            CreateMeshPart(sandalStrapsMesh, "Sandal", rightKneePivot, new Vector3(0f, bootLocalY, 0f), Vector3.zero, new Vector3(limbT, 1f, limbT), leatherMat);
            CreateMeshPart(sandalFootMesh, "SandalFoot", rightKneePivot, new Vector3(0f, bootLocalY, 0f), Vector3.zero, new Vector3(limbT, 1f, limbT), skinMat);

            // 2. SCULPTED MUSCULAR TORSO, STUDDED BELT, LAYERED TASSETS & DIAGONAL CHEST HARNESS
            Transform torso = CreatePivot("Torso", visualRoot, new Vector3(0f, torsoY, 0f));
            CreateMeshPart(LowPolyMeshLibrary.GetHumanTorso(build), "BareChest", torso, Vector3.zero, Vector3.zero, new Vector3(w, h, d), torsoSkinMat);

            float beltScaleW = build == TorsoBuildType.StoutBelly ? w * 1.18f : (build == TorsoBuildType.HeroicBrute ? w * 0.94f : w * 0.92f);
            float beltScaleD = build == TorsoBuildType.StoutBelly ? d * 1.28f : (build == TorsoBuildType.HeroicBrute ? d * 0.96f : d * 0.92f);

            var motionComp = gladiatorRoot.GetComponent<GladiatorMotion>();

            if (usesTassets)
            {
                // Reference-accurate open-hip crimson/team layered warrior tassets (muscular thighs stay clearly visible!)
                var sub = CreateMeshPart(LowPolyMeshLibrary.GetGladiatorTassets(), "Subligaculum", torso, new Vector3(0f, -0.20f * h, 0f), Vector3.zero, new Vector3(beltScaleW, h, beltScaleD), primaryMat);
                sub.AddComponent<GladiatorClothWave>().Configure(motionComp, 0.024f, 0.032f, 5.0f, 4.4f, 0.48f, (int)spec.Id * 0.9f);
            }
            else
            {
                var sub = CreateMeshPart(LowPolyMeshLibrary.GetPleatedSkirt(), "Subligaculum", torso, new Vector3(0f, -0.25f * h, 0f), Vector3.zero, new Vector3(w * 0.96f, h, d * 0.96f), primaryMat);
                sub.AddComponent<GladiatorClothWave>().Configure(motionComp, 0.036f, 0.048f, 5.0f, 4.4f, 0.28f, (int)spec.Id * 0.9f);
            }

            CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "Belt", torso, new Vector3(0f, -0.17f * h, 0f), Vector3.zero, new Vector3(beltScaleW, h, beltScaleD), leatherMat);
            CreateMeshPart(LowPolyMeshLibrary.GetBeltStuds(), "BeltStuds", torso, new Vector3(0f, -0.17f * h, 0f), Vector3.zero, new Vector3(beltScaleW, h, beltScaleD), studMat);

            // Tailor-fitted studded diagonal leather chest harness (fitted cleanly to EVERY build including Bora!)
            Material harnessMat = spec.Id == GladiatorCharacterId.Sera ? primaryMat : leatherMat;
            CreateMeshPart(LowPolyMeshLibrary.GetStuddedChestHarness(build), "LeatherStrap", torso, Vector3.zero, Vector3.zero, new Vector3(w, h, d), harnessMat);
            CreateMeshPart(LowPolyMeshLibrary.GetChestHarnessStuds(build), "StrapStuds", torso, Vector3.zero, Vector3.zero, new Vector3(w, h, d), studMat);

            // Sculpted beveled heavy iron shoulder pauldron / fur mantle hugging the deltoid cap!
            if (spec.HasPauldron)
            {
                bool fur = spec.Headgear == CharacterHeadgearStyle.BearFurBeard;
                Mesh pauldronMesh = LowPolyMeshLibrary.GetSculptedPauldron(fur);
                if (fur)
                {
                    CreateMeshPart(pauldronMesh, "FurPauldronL", torso, new Vector3(-0.382f * w, 0.34f * h, 0f), new Vector3(0f, 0f, 20f), Vector3.one * (h * 0.96f), secondaryMat);
                    CreateMeshPart(pauldronMesh, "FurPauldronR", torso, new Vector3( 0.382f * w, 0.34f * h, 0f), new Vector3(0f, 0f, -20f), Vector3.one * (h * 0.96f), secondaryMat);
                }
                else
                {
                    float pauldronX = (build == TorsoBuildType.HeroicBrute ? -0.388f : -0.336f) * w;
                    Vector3 pauldronScale = build == TorsoBuildType.HeroicBrute
                        ? new Vector3(1.14f * h, 0.98f * h, 1.14f * h)
                        : new Vector3(1.00f * h, 0.92f * h, 1.00f * h);
                    Material pauldronMat = isRefGladiator ? ironMat : secondaryMat;
                    CreateMeshPart(pauldronMesh, "LeftPauldron", torso, new Vector3(pauldronX, 0.358f * h, 0.008f), new Vector3(0f, 0f, 26f), pauldronScale, pauldronMat);
                }
            }

            // Secondary flowing cloth pivots (Cape, Loincloth, Scarf)
            if (spec.HasCape)
            {
                Material capeMat = spec.Id == GladiatorCharacterId.Bora ? secondaryMat : primaryMat;
                Transform capePivot = CreatePivot("CapePivot", torso, new Vector3(0f, 0.35f * h, -0.17f * d));
                var capeGo = CreateMeshPart(LowPolyMeshLibrary.GetCurvedCape(), "CharacterCape", capePivot, Vector3.zero, Vector3.zero, new Vector3(w, h, 1f), capeMat);
                capeGo.AddComponent<GladiatorClothWave>().Configure(motionComp, 0.095f, 0.16f, 5.4f, 4.8f, 0.04f, (int)spec.Id * 1.13f);
            }

            Transform loinPivot = CreatePivot("LoinClothPivot", torso, new Vector3(0f, -0.19f * h, 0.165f * beltScaleD));
            if (!usesTassets)
            {
                var loinGo = CreateMeshPart(LowPolyMeshLibrary.GetLoinCloth(), "LoinClothFront", loinPivot, Vector3.zero, Vector3.zero, new Vector3(w * 0.88f, h, 1f), secondaryMat);
                loinGo.AddComponent<GladiatorClothWave>().Configure(motionComp, 0.042f, 0.060f, 5.8f, 4.8f, 0.08f, (int)spec.Id * 1.3f);
            }

            if (spec.HasScarf)
            {
                Material scarfMat = spec.Id == GladiatorCharacterId.Kenji ? secondaryMat : primaryMat;
                Transform scarfPivot = CreatePivot("ScarfPivot", torso, new Vector3(0f, 0.39f * h, -0.12f * d));
                CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "NeckScarf", torso, new Vector3(0f, 0.42f * h, 0f), Vector3.zero, new Vector3(0.68f * w, 0.72f, 0.76f * d), scarfMat);
                var scarfGo = CreateMeshPart(LowPolyMeshLibrary.GetScarfTail(), "ScarfTails", scarfPivot, Vector3.zero, Vector3.zero, Vector3.one * h, scarfMat);
                scarfGo.AddComponent<GladiatorClothWave>().Configure(motionComp, 0.072f, 0.13f, 6.8f, 5.6f, 0.05f, (int)spec.Id * 1.7f);
            }

            // 3. CHISELED HEROIC HEAD, EARS, JAW, NOSE, EXPRESSIVE WARRIOR EYES & SIGNATURE HEADGEAR
            Transform head = CreatePivot("Head", torso, new Vector3(0f, headY, 0.012f));
            head.localScale = Vector3.one * spec.HeadScale;

            CreateMeshPart(LowPolyMeshLibrary.GetHumanHead(), "Face", head, Vector3.zero, Vector3.zero, Vector3.one, skinMat);
            CreateMeshPart(LowPolyMeshLibrary.GetHumanEar(), "EarL", head, new Vector3(-0.160f, 0.055f, -0.005f), Vector3.zero, Vector3.one, skinMat);
            CreateMeshPart(LowPolyMeshLibrary.GetHumanEar(), "EarR", head, new Vector3( 0.160f, 0.055f, -0.005f), new Vector3(0f, 180f, 0f), Vector3.one, skinMat);
            CreateMeshPart(LowPolyMeshLibrary.GetHumanNose(), "Nose", head, new Vector3(0f, 0.044f, 0.174f), Vector3.zero, Vector3.one, skinMat);

            // Surface-placed expressive warrior eyes (white sclera + dark iris + catchlight!) + determined sculpted brows + mouth!
            CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "EyeWhiteL", head, new Vector3(-0.056f, 0.078f, 0.168f), new Vector3(0f, -18f, 0f), new Vector3(0.048f, 0.028f, 0.016f), eyeSparkleMat);
            Transform eyeL = CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "EyeL", head, new Vector3(-0.055f, 0.078f, 0.175f), new Vector3(0f, -18f, 0f), new Vector3(0.025f, 0.027f, 0.012f), eyeMat).transform;
            CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "EyeDotL", eyeL, new Vector3(0.18f, 0.22f, 0.46f), Vector3.zero, new Vector3(0.28f, 0.28f, 0.24f), eyeSparkleMat);

            CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "EyeWhiteR", head, new Vector3( 0.056f, 0.078f, 0.168f), new Vector3(0f,  18f, 0f), new Vector3(0.048f, 0.028f, 0.016f), eyeSparkleMat);
            Transform eyeR = CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "EyeR", head, new Vector3( 0.055f, 0.078f, 0.175f), new Vector3(0f,  18f, 0f), new Vector3(0.025f, 0.027f, 0.012f), eyeMat).transform;
            CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "EyeDotR", eyeR, new Vector3(0.18f, 0.22f, 0.46f), Vector3.zero, new Vector3(0.28f, 0.28f, 0.24f), eyeSparkleMat);

            CreateMeshPart(LowPolyMeshLibrary.GetFacetedShaft(4), "BrowL", head, new Vector3(-0.058f, 0.105f, 0.176f), new Vector3(0f, -16f, 78f), new Vector3(0.019f, 0.068f, 0.018f), hairMat);
            CreateMeshPart(LowPolyMeshLibrary.GetFacetedShaft(4), "BrowR", head, new Vector3( 0.058f, 0.105f, 0.176f), new Vector3(0f,  16f, -78f), new Vector3(0.019f, 0.068f, 0.018f), hairMat);

            if (!spec.HasBeard)
            {
                CreateMeshPart(LowPolyMeshLibrary.GetFacetedShaft(4), "MouthLine", head, new Vector3(0f, -0.026f, 0.171f), new Vector3(0f, 0f, 90f), new Vector3(0.013f, 0.062f, 0.014f), mouthMat);
            }

            if (spec.HasRosyCheeks)
            {
                CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "CheekL", head, new Vector3(-0.098f, 0.022f, 0.156f), Vector3.zero, new Vector3(0.042f, 0.024f, 0.018f), blushMat);
                CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "CheekR", head, new Vector3( 0.098f, 0.022f, 0.156f), Vector3.zero, new Vector3(0.042f, 0.024f, 0.018f), blushMat);
            }

            if (spec.HasNoseBandage)
            {
                CreateMeshPart(LowPolyMeshLibrary.GetFacetedShaft(4), "NoseBandage", head, new Vector3(0f, 0.058f, 0.194f), new Vector3(0f, 0f, 80f), new Vector3(0.028f, 0.088f, 0.015f), creamMat);
            }

            if (spec.HasMustache)
            {
                CreateMeshPart(LowPolyMeshLibrary.GetSculptedBeard(false), "MustacheL", head, new Vector3(-0.042f, 0.005f, 0.172f), new Vector3(0f, 0f, -68f), new Vector3(0.28f, 0.34f, 0.28f), hairMat);
                CreateMeshPart(LowPolyMeshLibrary.GetSculptedBeard(false), "MustacheR", head, new Vector3( 0.042f, 0.005f, 0.172f), new Vector3(0f, 0f,  68f), new Vector3(0.28f, 0.34f, 0.28f), hairMat);
            }

            if (spec.HasBeard)
            {
                Transform beardPivot = CreatePivot("BeardPivot", head, new Vector3(0f, -0.055f, 0.115f));
                bool forked = spec.Id == GladiatorCharacterId.Bora;
                CreateMeshPart(LowPolyMeshLibrary.GetSculptedBeard(forked), "BeardMesh", beardPivot, Vector3.zero, Vector3.zero, Vector3.one, hairMat);
            }

            Transform plume = BuildHeadgear(head, spec, hairMat, primaryMat, secondaryMat, accentMat, goldMat, ironMat, creamMat, leatherMat);

            // 4. SEAMLESS MUSCULAR ARMS, LEATHER BICEP/FOREARM WRAPS, HANDS & FORGED WEAPONS
            float shoulderX = (build == TorsoBuildType.HeroicBrute
                ? 0.408f
                : (build == TorsoBuildType.StoutBelly
                    ? 0.402f
                    : (build == TorsoBuildType.Slim ? 0.285f : 0.332f))) * w;
            float shoulderY = 0.305f * h;
            Mesh upperArmMesh = LowPolyMeshLibrary.GetUpperArm();
            Mesh forearmMeshR = LowPolyMeshLibrary.GetForearmAndHand(isLeft: false);
            Mesh forearmMeshL = LowPolyMeshLibrary.GetForearmAndHand(isLeft: true);

            Transform rightArmPivot = CreatePivot("RightArmPivot", torso, new Vector3(shoulderX, shoulderY, 0.01f));
            CreateMeshPart(upperArmMesh, "UpperArmR", rightArmPivot, Vector3.zero, Vector3.zero, new Vector3(limbT, h, limbT), limbSkinMat);
            CreateMeshPart(bandStrapMesh, "BicepStrapR", rightArmPivot, new Vector3(0f, -0.145f * h, 0.010f * limbT), Vector3.zero, new Vector3(limbT * 0.97f, 0.88f, limbT * 0.99f), leatherStrapMat);
            Transform rightElbowPivot = CreatePivot("RightElbowPivot", rightArmPivot, new Vector3(0.005f, -0.26f * h, 0.02f));
            CreateMeshPart(forearmMeshR, "ForearmR", rightElbowPivot, Vector3.zero, Vector3.zero, new Vector3(limbT, h, limbT), limbSkinMat);
            CreateMeshPart(bandStrapMesh, "BracerR", rightElbowPivot, new Vector3(0f, -0.095f * h, 0.110f * limbT), new Vector3(52.5f, 0f, 0f), new Vector3(limbT * 0.68f, h * 1.35f, limbT * 0.68f), leatherMat);
            Transform swordPivot = CreatePivot("SwordPivot", rightElbowPivot, new Vector3(0f, -0.172f * h, 0.224f * limbT), new Vector3(68f, 0f, 0f));

            Transform leftArmPivot = CreatePivot("LeftArmPivot", torso, new Vector3(-shoulderX, shoulderY, 0.01f));
            CreateMeshPart(upperArmMesh, "UpperArmL", leftArmPivot, Vector3.zero, Vector3.zero, new Vector3(limbT, h, limbT), limbSkinMat);
            CreateMeshPart(bandStrapMesh, "BicepStrapL", leftArmPivot, new Vector3(0f, -0.145f * h, 0.010f * limbT), Vector3.zero, new Vector3(limbT * 0.97f, 0.88f, limbT * 0.99f), leatherStrapMat);
            Transform leftElbowPivot = CreatePivot("LeftElbowPivot", leftArmPivot, new Vector3(-0.005f, -0.26f * h, 0.02f));
            CreateMeshPart(forearmMeshL, "ForearmL", leftElbowPivot, Vector3.zero, Vector3.zero, new Vector3(limbT, h, limbT), limbSkinMat);
            CreateMeshPart(bandStrapMesh, "BracerL", leftElbowPivot, new Vector3(0f, -0.095f * h, 0.110f * limbT), new Vector3(52.5f, 0f, 0f), new Vector3(limbT * 0.68f, h * 1.35f, limbT * 0.68f), leatherMat);
            Transform shieldPivot = CreatePivot("ShieldPivot", leftElbowPivot, new Vector3(0f, -0.172f * h, 0.224f * limbT), new Vector3(64f, 0f, 0f));

            Renderer bladeRenderer = BuildSignatureWeapons(
                spec,
                swordPivot,
                shieldPivot,
                primaryMat,
                secondaryMat,
                accentMat,
                steelMat,
                ironDarkMat,
                goldMat,
                woodMat,
                leatherMat);

            // 5. CHARACTER CONTROLLER, HEALTH BAR, VISUALS & MOTION SYNC
            var cc = gladiatorRoot.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.height = Mathf.Clamp(1.88f * h, 1.45f, 2.35f);
                cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
                cc.radius = Mathf.Clamp(0.45f * w, 0.35f, 0.60f);
            }

            Transform hpBar = gladiatorRoot.transform.Find("EnemyHealthBar");
            if (hpBar != null)
                hpBar.localPosition = new Vector3(0f, 2.22f * h + 0.18f, 0f);

            var visuals = gladiatorRoot.GetComponent<GladiatorVisuals>();
            if (visuals != null)
            {
                visuals.AssignRig(visualRoot, torso, head, plume, leftArmPivot, rightArmPivot, leftLegPivot, rightLegPivot, swordPivot, shieldPivot, bladeRenderer);
                visuals.RefreshAfterRigRebuild(spec.WeaponType);
            }

            var motion = gladiatorRoot.GetComponent<GladiatorMotion>();
            if (motion != null)
                motion.RecaptureRig(spec);
        }

        private static Transform BuildHeadgear(
            Transform head,
            GladiatorCharacterSpec spec,
            Material hairMat,
            Material primaryMat,
            Material secondaryMat,
            Material accentMat,
            Material goldMat,
            Material ironMat,
            Material creamMat,
            Material leatherMat)
        {
            var motionComp = head.root != null ? head.root.GetComponent<GladiatorMotion>() : head.GetComponentInParent<GladiatorMotion>();
            Transform plume = null;

            switch (spec.Headgear)
            {
                case CharacterHeadgearStyle.RomanCrest:
                    Material helmMat = spec.Id == GladiatorCharacterId.Bram ? ironMat : goldMat;
                    CreateMeshPart(LowPolyMeshLibrary.GetRomanHelmet(), "OpenHelmCap", head, Vector3.zero, Vector3.zero, Vector3.one, helmMat);
                    plume = CreatePivot("Plume", head, new Vector3(0f, 0.295f, -0.01f));
                    CreateMeshPart(LowPolyMeshLibrary.GetRomanCrest(), "CrestArc", plume, Vector3.zero, Vector3.zero, Vector3.one, primaryMat);
                    break;

                case CharacterHeadgearStyle.BearFurBeard:
                    CreateMeshPart(LowPolyMeshLibrary.GetHairCap(spiky: true), "HairDome", head, new Vector3(0f, 0.02f, 0f), Vector3.zero, Vector3.one * 1.04f, secondaryMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "EarTuftL", head, new Vector3(-0.14f, 0.28f, -0.01f), Vector3.zero, new Vector3(0.09f, 0.09f, 0.07f), secondaryMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "EarTuftR", head, new Vector3( 0.14f, 0.28f, -0.01f), Vector3.zero, new Vector3(0.09f, 0.09f, 0.07f), secondaryMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "BrowBand", head, new Vector3(0f, 0.165f, 0.00f), Vector3.zero, new Vector3(0.82f, 0.50f, 1.06f), primaryMat);
                    break;

                case CharacterHeadgearStyle.TwinPigtails:
                    CreateMeshPart(LowPolyMeshLibrary.GetHairCap(spiky: false), "HairCap", head, Vector3.zero, Vector3.zero, Vector3.one, hairMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "Headband", head, new Vector3(0f, 0.172f, 0.00f), Vector3.zero, new Vector3(0.80f, 0.42f, 1.04f), primaryMat);
                    Transform tailL = CreatePivot("TwinTailL", head, new Vector3(-0.18f, 0.15f, -0.05f));
                    CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "TieL", tailL, Vector3.zero, Vector3.zero, new Vector3(0.065f, 0.065f, 0.065f), primaryMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBraidedPigtail(), "PigtailL", tailL, new Vector3(-0.02f, -0.02f, 0f), new Vector3(0f, 0f, -18f), Vector3.one, hairMat);
                    Transform tailR = CreatePivot("TwinTailR", head, new Vector3(0.18f, 0.15f, -0.05f));
                    CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "TieR", tailR, Vector3.zero, Vector3.zero, new Vector3(0.065f, 0.065f, 0.065f), primaryMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBraidedPigtail(), "PigtailR", tailR, new Vector3(0.02f, -0.02f, 0f), new Vector3(0f, 0f, 18f), Vector3.one, hairMat);
                    break;

                case CharacterHeadgearStyle.FlowingHeadband:
                    CreateMeshPart(LowPolyMeshLibrary.GetHairCap(spiky: true), "HairCap", head, Vector3.zero, Vector3.zero, Vector3.one, hairMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "Headband", head, new Vector3(0f, 0.155f, 0f), Vector3.zero, new Vector3(0.80f, 0.45f, 1.05f), primaryMat);
                    plume = CreatePivot("Plume", head, new Vector3(0f, 0.14f, -0.19f));
                    var hrGo = CreateMeshPart(LowPolyMeshLibrary.GetScarfTail(), "HeadRibbons", plume, Vector3.zero, new Vector3(20f, 0f, 0f), new Vector3(0.8f, 0.9f, 0.8f), primaryMat);
                    hrGo.AddComponent<GladiatorClothWave>().Configure(motionComp, 0.068f, 0.12f, 7.2f, 5.8f, 0.06f, (int)spec.Id * 2.1f);
                    break;

                case CharacterHeadgearStyle.HornedCapBeard:
                    CreateMeshPart(LowPolyMeshLibrary.GetHairCap(spiky: false), "OpenHelmCap", head, new Vector3(0f, 0.02f, 0f), Vector3.zero, Vector3.one * 1.03f, leatherMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetCurvedHorn(), "CuteHornL", head, new Vector3(-0.15f, 0.21f, 0.01f), new Vector3(0f, 180f, -24f), Vector3.one, creamMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetCurvedHorn(), "CuteHornR", head, new Vector3( 0.15f, 0.21f, 0.01f), new Vector3(0f, 0f,   -24f), Vector3.one, creamMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "HelmBand", head, new Vector3(0f, 0.158f, 0f), Vector3.zero, new Vector3(0.82f, 0.44f, 1.07f), goldMat);
                    break;

                case CharacterHeadgearStyle.LaurelBun:
                    CreateMeshPart(LowPolyMeshLibrary.GetHairCap(spiky: false), "HairCap", head, Vector3.zero, Vector3.zero, Vector3.one, hairMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "HairBun", head, new Vector3(0f, 0.30f, -0.05f), Vector3.zero, new Vector3(0.15f, 0.13f, 0.15f), hairMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetLaurelCrown(), "GoldCirclet", head, new Vector3(0f, 0.17f, 0f), new Vector3(-8f, 0f, 0f), Vector3.one, goldMat);
                    plume = CreatePivot("Plume", head, new Vector3(0f, 0.16f, -0.19f));
                    var srGo = CreateMeshPart(LowPolyMeshLibrary.GetLoinCloth(), "SashRibbon", plume, new Vector3(0f, 0.02f, -0.02f), new Vector3(-16f, 0f, 0f), new Vector3(0.55f, 0.85f, 0.7f), primaryMat);
                    srGo.AddComponent<GladiatorClothWave>().Configure(motionComp, 0.068f, 0.12f, 7.2f, 5.8f, 0.06f, (int)spec.Id * 2.1f);
                    break;

                case CharacterHeadgearStyle.SpikyBandana:
                    CreateMeshPart(LowPolyMeshLibrary.GetHairCap(spiky: true), "HairCap", head, Vector3.zero, Vector3.zero, Vector3.one * 1.04f, hairMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetCurvedHorn(), "HairLockTop", head, new Vector3(-0.02f, 0.26f, 0.04f), new Vector3(-28f, 90f, -15f), new Vector3(0.95f, 0.90f, 0.95f), hairMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "Headband", head, new Vector3(0f, 0.155f, 0f), Vector3.zero, new Vector3(0.82f, 0.46f, 1.07f), primaryMat);
                    plume = CreatePivot("Plume", head, new Vector3(0f, 0.15f, -0.20f));
                    var bkGo = CreateMeshPart(LowPolyMeshLibrary.GetScarfTail(), "BandanaKnot", plume, Vector3.zero, new Vector3(24f, 0f, 0f), new Vector3(0.75f, 0.68f, 0.75f), primaryMat);
                    bkGo.AddComponent<GladiatorClothWave>().Configure(motionComp, 0.068f, 0.12f, 7.2f, 5.8f, 0.06f, (int)spec.Id * 2.1f);
                    break;

                case CharacterHeadgearStyle.DesertTurban:
                    CreateMeshPart(LowPolyMeshLibrary.GetDesertTurban(), "TurbanWrap", head, Vector3.zero, new Vector3(-6f, 0f, 0f), Vector3.one, creamMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "TurbanBand", head, new Vector3(0f, 0.14f, 0f), new Vector3(-6f, 0f, 0f), new Vector3(0.94f, 0.44f, 1.18f), goldMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetFacetedOrb(), "RubyGem", head, new Vector3(0f, 0.18f, 0.23f), Vector3.zero, new Vector3(0.07f, 0.09f, 0.045f), accentMat);
                    plume = CreatePivot("Plume", head, new Vector3(0f, 0.24f, 0.14f));
                    CreateMeshPart(LowPolyMeshLibrary.GetCurvedHorn(), "TurbanFeather", plume, Vector3.zero, new Vector3(-18f, 90f, 10f), new Vector3(0.70f, 1.25f, 0.70f), primaryMat);
                    break;

                case CharacterHeadgearStyle.SamuraiKabuto:
                    CreateMeshPart(LowPolyMeshLibrary.GetSamuraiKabuto(), "KabutoDome", head, Vector3.zero, Vector3.zero, Vector3.one, primaryMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetSamuraiKuwagata(), "KabutoCrest", head, Vector3.zero, Vector3.zero, Vector3.one, goldMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "KabutoCord", head, new Vector3(0f, 0.148f, 0f), Vector3.zero, new Vector3(0.84f, 0.36f, 1.07f), secondaryMat);
                    break;

                case CharacterHeadgearStyle.HunterHood:
                    CreateMeshPart(LowPolyMeshLibrary.GetHunterHood(), "HunterHoodCap", head, Vector3.zero, Vector3.zero, Vector3.one, primaryMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "HunterBrowBand", head, new Vector3(0f, 0.155f, 0f), Vector3.zero, new Vector3(0.86f, 0.40f, 1.08f), leatherMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetCurvedHorn(), "HunterFangL", head, new Vector3(-0.145f, 0.155f, 0.12f), new Vector3(22f, 160f, -18f), new Vector3(0.36f, 0.36f, 0.36f), creamMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetCurvedHorn(), "HunterFangR", head, new Vector3( 0.145f, 0.155f, 0.12f), new Vector3(22f,  20f, -18f), new Vector3(0.36f, 0.36f, 0.36f), creamMat);
                    break;
            }

            return plume;
        }

        private static Renderer BuildSignatureWeapons(
            GladiatorCharacterSpec spec,
            Transform swordPivot,
            Transform shieldPivot,
            Material primaryMat,
            Material secondaryMat,
            Material accentMat,
            Material steelMat,
            Material ironDarkMat,
            Material goldMat,
            Material woodMat,
            Material leatherMat)
        {
            Renderer blade = null;
            Mesh shaft = LowPolyMeshLibrary.GetFacetedShaft(6);
            Mesh orb = LowPolyMeshLibrary.GetFacetedOrb();
            GladiatorWeaponAssetLibrary weaponLib = GladiatorWeaponAssetLibrary.Load();

            switch (spec.WeaponType)
            {
                case GladiatorWeaponType.SwordShield:
                    if (!TryMountAssetPrefab(weaponLib != null ? weaponLib.marcusSword : null, "MedievalSword", swordPivot, out blade))
                    {
                        CreateMeshPart(shaft, "SwordGrip", swordPivot, Vector3.zero, Vector3.zero, new Vector3(0.048f, 0.22f, 0.048f), woodMat);
                        CreateMeshPart(orb, "Pommel", swordPivot, new Vector3(0f, -0.13f, 0f), Vector3.zero, new Vector3(0.085f, 0.085f, 0.085f), goldMat);
                        CreateMeshPart(LowPolyMeshLibrary.GetFacetedShaft(4), "Crossguard", swordPivot, new Vector3(0f, 0.12f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.055f, 0.24f, 0.075f), goldMat);
                        blade = CreateMeshPart(LowPolyMeshLibrary.GetGladiusBlade(), "GladiusBlade", swordPivot, Vector3.zero, Vector3.zero, Vector3.one, steelMat).GetComponent<Renderer>();
                    }

                    if (!TryMountAssetPrefab(weaponLib != null ? weaponLib.marcusShield : null, "MedievalShield", shieldPivot, out _))
                    {
                        // Sculpted cylindrical-arc Roman Scutum shield with gold boss!
                        CreateMeshPart(LowPolyMeshLibrary.GetCurvedScutumShield(), "ShieldFace", shieldPivot, Vector3.zero, Vector3.zero, Vector3.one, primaryMat);
                        CreateMeshPart(LowPolyMeshLibrary.GetCurvedScutumShield(), "ShieldTrim", shieldPivot, new Vector3(0f, 0f, -0.008f), Vector3.zero, new Vector3(1.06f, 1.05f, 0.92f), goldMat);
                        CreateMeshPart(orb, "ShieldBoss", shieldPivot, new Vector3(0f, 0.00f, 0.155f), Vector3.zero, new Vector3(0.16f, 0.16f, 0.09f), goldMat);
                    }
                    break;

                case GladiatorWeaponType.WarHammer:
                    CreateMeshPart(shaft, "HammerShaft", swordPivot, new Vector3(0f, 0.50f, 0f), Vector3.zero, new Vector3(0.068f, 1.32f, 0.068f), woodMat);
                    CreateMeshPart(orb, "HammerPommel", swordPivot, new Vector3(0f, -0.15f, 0f), Vector3.zero, new Vector3(0.10f, 0.10f, 0.10f), goldMat);
                    blade = CreateMeshPart(LowPolyMeshLibrary.GetWarHammerHead(), "HammerHead", swordPivot, new Vector3(0f, 1.12f, 0f), new Vector3(90f, 0f, 0f), Vector3.one, steelMat).GetComponent<Renderer>();
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "HammerCollar", swordPivot, new Vector3(0f, 1.12f, -0.26f), new Vector3(90f, 0f, 0f), new Vector3(0.88f, 0.85f, 0.88f), goldMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "HammerCollarF", swordPivot, new Vector3(0f, 1.12f, 0.26f), new Vector3(90f, 0f, 0f), new Vector3(0.88f, 0.85f, 0.88f), goldMat);
                    break;

                case GladiatorWeaponType.DualBlades:
                    if (!TryMountAssetPrefab(weaponLib != null ? weaponLib.linaBladeRight : null, "MedievalDaggerR", swordPivot, out blade))
                    {
                        CreateMeshPart(shaft, "DaggerGripR", swordPivot, Vector3.zero, Vector3.zero, new Vector3(0.044f, 0.20f, 0.044f), primaryMat);
                        CreateMeshPart(shaft, "DaggerGuardR", swordPivot, new Vector3(0f, 0.11f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.045f, 0.18f, 0.06f), goldMat);
                        blade = CreateMeshPart(LowPolyMeshLibrary.GetGladiusBlade(), "DaggerBladeR", swordPivot, new Vector3(0f, 0.02f, 0f), new Vector3(5f, 0f, 0f), new Vector3(0.85f, 0.72f, 0.85f), steelMat).GetComponent<Renderer>();
                    }

                    if (!TryMountAssetPrefab(weaponLib != null ? weaponLib.linaBladeLeft : null, "MedievalDaggerL", shieldPivot, out _))
                    {
                        CreateMeshPart(shaft, "DaggerGripL", shieldPivot, Vector3.zero, Vector3.zero, new Vector3(0.044f, 0.20f, 0.044f), primaryMat);
                        CreateMeshPart(shaft, "DaggerGuardL", shieldPivot, new Vector3(0f, 0.11f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.045f, 0.18f, 0.06f), goldMat);
                        CreateMeshPart(LowPolyMeshLibrary.GetGladiusBlade(), "DaggerBladeL", shieldPivot, new Vector3(0f, 0.02f, 0f), new Vector3(5f, 0f, 0f), new Vector3(0.85f, 0.72f, 0.85f), steelMat);
                    }
                    break;

                case GladiatorWeaponType.WarClub:
                    // Two-handed iron-banded spiked oak war club matching uploaded reference!
                    CreateMeshPart(LowPolyMeshLibrary.GetSpikedWarClubWood(), "WarClubWood", swordPivot, Vector3.zero, Vector3.zero, Vector3.one, woodMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "ClubGripWrap1", swordPivot, new Vector3(0f, -0.06f, 0f), Vector3.zero, new Vector3(0.20f, 0.36f, 0.20f), leatherMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "ClubGripWrap2", swordPivot, new Vector3(0f,  0.08f, 0f), Vector3.zero, new Vector3(0.21f, 0.36f, 0.21f), leatherMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "ClubGripWrap3", swordPivot, new Vector3(0f,  0.26f, 0f), Vector3.zero, new Vector3(0.22f, 0.36f, 0.22f), leatherMat);
                    blade = CreateMeshPart(LowPolyMeshLibrary.GetSpikedWarClubIron(), "WarClubIron", swordPivot, Vector3.zero, Vector3.zero, Vector3.one, ironDarkMat).GetComponent<Renderer>();
                    break;

                case GladiatorWeaponType.GreatAxe:
                    // Reference double-headed battle axe: wood haft + iron pommel + forged dark-iron & bright-silver crescent blades + top spike!
                    CreateMeshPart(shaft, "AxeHaft", swordPivot, new Vector3(0f, 0.48f, 0f), Vector3.zero, new Vector3(0.064f, 1.36f, 0.064f), woodMat);
                    CreateMeshPart(orb, "AxePommel", swordPivot, new Vector3(0f, -0.17f, 0f), Vector3.zero, new Vector3(0.095f, 0.115f, 0.095f), ironDarkMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "AxeGripWrap", swordPivot, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.165f, 1.45f, 0.195f), ironDarkMat);
                    blade = CreateMeshPart(LowPolyMeshLibrary.GetDoubleAxeHead(), "AxeHead", swordPivot, new Vector3(0f, 1.04f, 0f), Vector3.zero, Vector3.one, steelMat).GetComponent<Renderer>();
                    CreateMeshPart(LowPolyMeshLibrary.GetGladiusBlade(), "AxeTopSpike", swordPivot, new Vector3(0f, 1.14f, 0f), Vector3.zero, new Vector3(0.68f, 0.28f, 0.85f), steelMat);
                    break;

                case GladiatorWeaponType.BattleStaff:
                    blade = CreateMeshPart(shaft, "StaffPole", swordPivot, new Vector3(0f, 0.18f, 0f), Vector3.zero, new Vector3(0.055f, 2.46f, 0.055f), primaryMat).GetComponent<Renderer>();
                    CreateMeshPart(orb, "StaffOrbTop", swordPivot, new Vector3(0f, 1.44f, 0f), Vector3.zero, new Vector3(0.14f, 0.18f, 0.14f), goldMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "StaffRingTop", swordPivot, new Vector3(0f, 1.30f, 0f), Vector3.zero, new Vector3(0.28f, 0.50f, 0.28f), goldMat);
                    CreateMeshPart(orb, "StaffOrbBot", swordPivot, new Vector3(0f, -1.08f, 0f), Vector3.zero, new Vector3(0.12f, 0.16f, 0.12f), goldMat);
                    break;

                case GladiatorWeaponType.SpikedMace:
                    CreateMeshPart(shaft, "MaceHandle", swordPivot, new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(0.058f, 0.90f, 0.058f), woodMat);
                    blade = CreateMeshPart(orb, "MaceBall", swordPivot, new Vector3(0f, 0.84f, 0f), Vector3.zero, new Vector3(0.29f, 0.29f, 0.29f), steelMat).GetComponent<Renderer>();
                    Mesh spikeMesh = LowPolyMeshLibrary.GetCurvedHorn();
                    CreateMeshPart(spikeMesh, "MaceSpikeN", swordPivot, new Vector3(0f, 0.94f, 0f), Vector3.zero, new Vector3(0.65f, 0.72f, 0.65f), goldMat);
                    CreateMeshPart(spikeMesh, "MaceSpikeL", swordPivot, new Vector3(-0.11f, 0.84f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.60f, 0.68f, 0.60f), goldMat);
                    CreateMeshPart(spikeMesh, "MaceSpikeR", swordPivot, new Vector3( 0.11f, 0.84f, 0f), new Vector3(0f, 0f, -90f), new Vector3(0.60f, 0.68f, 0.60f), goldMat);
                    CreateMeshPart(spikeMesh, "MaceSpikeF", swordPivot, new Vector3(0f, 0.84f, 0.11f), new Vector3(90f, 0f, 0f), new Vector3(0.60f, 0.68f, 0.60f), goldMat);
                    CreateMeshPart(spikeMesh, "MaceSpikeB", swordPivot, new Vector3(0f, 0.84f, -0.11f), new Vector3(-90f, 0f, 0f), new Vector3(0.60f, 0.68f, 0.60f), goldMat);

                    if (!TryMountAssetPrefab(weaponLib != null ? weaponLib.kodaShield : null, "MedievalBuckler", shieldPivot, out _))
                    {
                        CreateMeshPart(LowPolyMeshLibrary.GetDomedBuckler(), "WoodenBuckler", shieldPivot, new Vector3(0f, 0.04f, 0.08f), new Vector3(90f, 0f, 0f), Vector3.one, woodMat);
                        CreateMeshPart(orb, "WoodenBucklerRim", shieldPivot, new Vector3(0f, 0.04f, 0.16f), Vector3.zero, new Vector3(0.14f, 0.14f, 0.07f), primaryMat);
                    }
                    break;

                case GladiatorWeaponType.CurvedSabre:
                    if (!TryMountAssetPrefab(weaponLib != null ? weaponLib.vexSabre : null, "MedievalSabre", swordPivot, out blade))
                    {
                        CreateMeshPart(shaft, "SabreGrip", swordPivot, Vector3.zero, Vector3.zero, new Vector3(0.048f, 0.20f, 0.048f), goldMat);
                        CreateMeshPart(shaft, "SabreGuard", swordPivot, new Vector3(0f, 0.11f, 0.02f), new Vector3(90f, 0f, 0f), new Vector3(0.06f, 0.22f, 0.055f), goldMat);
                        blade = CreateMeshPart(LowPolyMeshLibrary.GetCurvedScimitarBlade(), "SabreBlade", swordPivot, Vector3.zero, Vector3.zero, Vector3.one, steelMat).GetComponent<Renderer>();
                        CreateMeshPart(orb, "SabreGem", swordPivot, new Vector3(0f, -0.13f, 0f), Vector3.zero, new Vector3(0.085f, 0.085f, 0.085f), accentMat);
                    }
                    break;

                case GladiatorWeaponType.Katana:
                    // Authentic two-handed katana: long wrapped tsuka hilt (extending down to y=-0.30 for left hand!), ornate tsuba, gleaming curved blade!
                    CreateMeshPart(shaft, "KatanaTsuka", swordPivot, new Vector3(0f, -0.10f, 0f), Vector3.zero, new Vector3(0.036f, 0.40f, 0.048f), primaryMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "TsukaWrap1", swordPivot, new Vector3(0f, -0.22f, 0f), Vector3.zero, new Vector3(0.12f, 0.34f, 0.15f), secondaryMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "TsukaWrap2", swordPivot, new Vector3(0f, -0.10f, 0f), Vector3.zero, new Vector3(0.12f, 0.34f, 0.15f), secondaryMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "TsukaWrap3", swordPivot, new Vector3(0f,  0.02f, 0f), Vector3.zero, new Vector3(0.12f, 0.34f, 0.15f), secondaryMat);
                    CreateMeshPart(orb, "KatanaKashira", swordPivot, new Vector3(0f, -0.31f, 0f), Vector3.zero, new Vector3(0.056f, 0.048f, 0.068f), goldMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetKatanaTsuba(), "KatanaTsuba", swordPivot, new Vector3(0f, 0.11f, 0f), Vector3.zero, Vector3.one, goldMat);
                    CreateMeshPart(shaft, "KatanaHabaki", swordPivot, new Vector3(0f, 0.145f, 0f), Vector3.zero, new Vector3(0.042f, 0.05f, 0.062f), goldMat);
                    blade = CreateMeshPart(LowPolyMeshLibrary.GetKatanaBlade(), "KatanaBlade", swordPivot, Vector3.zero, Vector3.zero, Vector3.one, steelMat).GetComponent<Renderer>();
                    break;

                case GladiatorWeaponType.HookSickle:
                    // Unique curved hunter's hook sickle in right hand + ready-to-deploy folded iron bear trap in left hand!
                    CreateMeshPart(shaft, "SickleHaft", swordPivot, new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(0.050f, 0.72f, 0.050f), woodMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "SickleCollar", swordPivot, new Vector3(0f, 0.46f, 0f), Vector3.zero, new Vector3(0.14f, 0.36f, 0.14f), secondaryMat);
                    CreateMeshPart(orb, "SicklePommel", swordPivot, new Vector3(0f, -0.16f, 0f), Vector3.zero, new Vector3(0.082f, 0.095f, 0.082f), ironDarkMat);
                    blade = CreateMeshPart(LowPolyMeshLibrary.GetHookSickleBlade(), "HookSickleBlade", swordPivot, Vector3.zero, Vector3.zero, Vector3.one, steelMat).GetComponent<Renderer>();

                    CreateMeshPart(LowPolyMeshLibrary.GetBeltRing(), "CarriedTrapRing", shieldPivot, new Vector3(0f, 0.02f, 0.06f), new Vector3(90f, 0f, 0f), new Vector3(0.45f, 0.35f, 0.45f), ironDarkMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBearTrapJaw(), "CarriedTrapJawR", shieldPivot, new Vector3(0f, 0.02f, 0.06f), new Vector3(90f, 0f, 45f), new Vector3(0.42f, 0.42f, 0.42f), steelMat);
                    CreateMeshPart(LowPolyMeshLibrary.GetBearTrapJaw(), "CarriedTrapJawL", shieldPivot, new Vector3(0f, 0.02f, 0.06f), new Vector3(90f, 180f, 45f), new Vector3(0.42f, 0.42f, 0.42f), steelMat);
                    break;
            }

            return blade;
        }

        private static bool TryMountAssetPrefab(
            MountedWeaponEntry entry,
            string name,
            Transform parent,
            out Renderer primaryRenderer)
        {
            primaryRenderer = null;
            if (entry == null || !entry.IsValid || parent == null)
                return false;

            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = entry.localPosition;
            holder.transform.localRotation = Quaternion.Euler(entry.localEulerAngles);
            holder.transform.localScale = entry.localScale;

            var model = Object.Instantiate(entry.prefab, holder.transform, false);
            model.name = name + "_Model";
            // Imported Medieval Weaponry FBX nodes carry baked scene layout offsets; zeroing localPosition aligns the geometry pivot.
            model.transform.localPosition = Vector3.zero;

            var colliders = model.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                Object.Destroy(colliders[i]);

            var bodies = model.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < bodies.Length; i++)
                Object.Destroy(bodies[i]);

            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            float bestScore = -1f;
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                if (r.name.IndexOf("Blade", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    primaryRenderer = r;
                    bestScore = float.MaxValue;
                }
                else if (bestScore < float.MaxValue)
                {
                    Vector3 sz = r.bounds.size;
                    float score = sz.x * sz.y * sz.z + sz.magnitude;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        primaryRenderer = r;
                    }
                }
            }

            return renderers.Length > 0;
        }

        private static Transform CreatePivot(string name, Transform parent, Vector3 localPos, Vector3 localEuler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            return go.transform;
        }

        private static GameObject CreateMeshPart(
            Mesh mesh,
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;

            return go;
        }
    }
}
