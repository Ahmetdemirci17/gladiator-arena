using System.Collections.Generic;
using UnityEngine;

namespace GladiatorArena
{
    public enum GladiatorCharacterId
    {
        Marcus = 0,
        Bora = 1,
        Lina = 2,
        Torg = 3,
        Bram = 4,
        Sera = 5,
        Koda = 6,
        Vex = 7,
        Kenji = 8,
        Ronan = 9
    }

    public enum CharacterHeadgearStyle
    {
        RomanCrest,
        BearFurBeard,
        TwinPigtails,
        FlowingHeadband,
        HornedCapBeard,
        LaurelBun,
        SpikyBandana,
        DesertTurban,
        SamuraiKabuto,
        HunterHood
    }

    public struct GladiatorCharacterSpec
    {
        // Identity
        public GladiatorCharacterId Id;
        public string DisplayName;
        public string RoleTag;
        public string WeaponLabel;
        public string BuildLabel;
        public GladiatorWeaponType WeaponType;

        // Combat Stats
        public float MaxHealth;
        public float AttackDamage;
        public float AttackRange;
        public float AttackArcDegrees;
        public float WindupDuration;
        public float ActiveSwingDuration;
        public float RecoveryDuration;
        public float AttackCooldown;
        public float BlockDamageMultiplier;
        public float MoveSpeedMultiplier;

        // Distinct Proportions (Boy & Kilo)
        public float HeightScale;
        public float TorsoWidthScale;
        public float BellyDepthScale;
        public float HeadScale;
        public float LegLengthScale;
        public float LimbThicknessScale;
        public bool HasRoundBelly;

        // Motion Personality
        public float StrideFreqMult;
        public float BounceMult;
        public float WeightSwayMult;

        // Storybook Colors
        public Color SkinColor;
        public Color HairColor;
        public Color PrimaryColor;
        public Color SecondaryColor;
        public Color AccentColor;

        // Cute Silhouettes & Accessories
        public CharacterHeadgearStyle Headgear;
        public bool HasCape;
        public bool HasPauldron;
        public bool HasBeard;
        public bool HasMustache;
        public bool HasScarf;
        public bool HasNoseBandage;
        public bool HasRosyCheeks;
    }

    /// <summary>
    /// Single source of truth for all 8 cute distinct playable & NPC Gladiator Arena characters.
    /// Each character has unique height/weight build, signature costume, facial charm, weapon, and combat cadence.
    /// </summary>
    public static class GladiatorRoster
    {
        public static readonly GladiatorCharacterSpec[] All =
        {
            new GladiatorCharacterSpec
            {
                Id = GladiatorCharacterId.Marcus,
                DisplayName = "Marcus",
                RoleTag = "Dengeli Şampiyon",
                WeaponLabel = "Kılıç & Kalkan",
                BuildLabel = "Orta Boy · Atletik",
                WeaponType = GladiatorWeaponType.SwordShield,
                MaxHealth = 110f,
                AttackDamage = 22f,
                AttackRange = 2.60f,
                AttackArcDegrees = 118f,
                WindupDuration = 0.15f,
                ActiveSwingDuration = 0.16f,
                RecoveryDuration = 0.22f,
                AttackCooldown = 0.16f,
                BlockDamageMultiplier = 0.22f,
                MoveSpeedMultiplier = 1.00f,
                HeightScale = 1.02f,
                TorsoWidthScale = 1.04f,
                BellyDepthScale = 1.02f,
                HeadScale = 0.94f,
                LegLengthScale = 1.00f,
                LimbThicknessScale = 1.04f,
                HasRoundBelly = false,
                StrideFreqMult = 1.00f,
                BounceMult = 1.00f,
                WeightSwayMult = 1.00f,
                SkinColor = ArenaPalette.SkinTone,
                HairColor = ArenaPalette.HairDark,
                PrimaryColor = ArenaPalette.HeroPrimary,
                SecondaryColor = ArenaPalette.GoldAccent,
                AccentColor = ArenaPalette.LeatherDark,
                Headgear = CharacterHeadgearStyle.RomanCrest,
                HasCape = true,
                HasPauldron = true,
                HasBeard = false,
                HasMustache = false,
                HasScarf = false,
                HasNoseBandage = false,
                HasRosyCheeks = false
            },
            new GladiatorCharacterSpec
            {
                Id = GladiatorCharacterId.Bora,
                DisplayName = "Bora",
                RoleTag = "Kuzey Balyozu",
                WeaponLabel = "Dev Balyoz",
                BuildLabel = "Çok İri · Ağır Dev",
                WeaponType = GladiatorWeaponType.WarHammer,
                MaxHealth = 145f,
                AttackDamage = 32f,
                AttackRange = 2.95f,
                AttackArcDegrees = 136f,
                WindupDuration = 0.31f,
                ActiveSwingDuration = 0.25f,
                RecoveryDuration = 0.38f,
                AttackCooldown = 0.30f,
                BlockDamageMultiplier = 0.30f,
                MoveSpeedMultiplier = 0.86f,
                HeightScale = 1.15f,
                TorsoWidthScale = 1.28f,
                BellyDepthScale = 1.24f,
                HeadScale = 0.90f,
                LegLengthScale = 0.96f,
                LimbThicknessScale = 1.24f,
                HasRoundBelly = true,
                StrideFreqMult = 0.78f,
                BounceMult = 0.85f,
                WeightSwayMult = 1.45f,
                SkinColor = ArenaPalette.SkinToneTan,
                HairColor = ArenaPalette.HairChestnut,
                PrimaryColor = ArenaPalette.CharBoraAmber,
                SecondaryColor = ArenaPalette.CharBoraFur,
                AccentColor = ArenaPalette.GoldAccent,
                Headgear = CharacterHeadgearStyle.BearFurBeard,
                HasCape = true,
                HasPauldron = true,
                HasBeard = true,
                HasMustache = true,
                HasScarf = false,
                HasNoseBandage = false,
                HasRosyCheeks = false
            },
            new GladiatorCharacterSpec
            {
                Id = GladiatorCharacterId.Lina,
                DisplayName = "Lina",
                RoleTag = "Çevik Akrobat",
                WeaponLabel = "Çift Hançer",
                BuildLabel = "Minyon · Hızlı",
                WeaponType = GladiatorWeaponType.DualBlades,
                MaxHealth = 90f,
                AttackDamage = 18f,
                AttackRange = 2.40f,
                AttackArcDegrees = 118f,
                WindupDuration = 0.08f,
                ActiveSwingDuration = 0.11f,
                RecoveryDuration = 0.13f,
                AttackCooldown = 0.08f,
                BlockDamageMultiplier = 0.44f,
                MoveSpeedMultiplier = 1.18f,
                HeightScale = 0.88f,
                TorsoWidthScale = 0.84f,
                BellyDepthScale = 0.86f,
                HeadScale = 0.98f,
                LegLengthScale = 0.98f,
                LimbThicknessScale = 0.86f,
                HasRoundBelly = false,
                StrideFreqMult = 1.22f,
                BounceMult = 1.25f,
                WeightSwayMult = 0.90f,
                SkinColor = ArenaPalette.SkinTone,
                HairColor = ArenaPalette.HairChestnut,
                PrimaryColor = ArenaPalette.CharLinaTeal,
                SecondaryColor = ArenaPalette.BandageCream,
                AccentColor = ArenaPalette.GoldAccent,
                Headgear = CharacterHeadgearStyle.TwinPigtails,
                HasCape = false,
                HasPauldron = false,
                HasBeard = false,
                HasMustache = false,
                HasScarf = true,
                HasNoseBandage = false,
                HasRosyCheeks = true
            },
            new GladiatorCharacterSpec
            {
                Id = GladiatorCharacterId.Torg,
                DisplayName = "Torg",
                RoleTag = "Demir Sopacı",
                WeaponLabel = "Çivili Savaş Sopası",
                BuildLabel = "İri Gövdeli · Ağır Kırıcı",
                WeaponType = GladiatorWeaponType.WarClub,
                MaxHealth = 136f,
                AttackDamage = 31f,
                AttackRange = 2.90f,
                AttackArcDegrees = 134f,
                WindupDuration = 0.28f,
                ActiveSwingDuration = 0.235f,
                RecoveryDuration = 0.35f,
                AttackCooldown = 0.28f,
                BlockDamageMultiplier = 0.32f,
                MoveSpeedMultiplier = 0.89f,
                HeightScale = 1.14f,
                TorsoWidthScale = 1.25f,
                BellyDepthScale = 1.16f,
                HeadScale = 0.89f,
                LegLengthScale = 0.97f,
                LimbThicknessScale = 1.24f,
                HasRoundBelly = false,
                StrideFreqMult = 0.84f,
                BounceMult = 0.88f,
                WeightSwayMult = 1.36f,
                SkinColor = ArenaPalette.SkinToneDeep,
                HairColor = ArenaPalette.HairDark,
                PrimaryColor = ArenaPalette.CharTorgRust,
                SecondaryColor = ArenaPalette.IronDark,
                AccentColor = ArenaPalette.GoldAccent,
                Headgear = CharacterHeadgearStyle.HornedCapBeard,
                HasCape = true,
                HasPauldron = true,
                HasBeard = true,
                HasMustache = true,
                HasScarf = false,
                HasNoseBandage = false,
                HasRosyCheeks = false
            },
            new GladiatorCharacterSpec
            {
                Id = GladiatorCharacterId.Bram,
                DisplayName = "Bram",
                RoleTag = "Arenanın Devi",
                WeaponLabel = "Çift Ağızlı Balta",
                BuildLabel = "Geniş Omuz · Kaslı",
                WeaponType = GladiatorWeaponType.GreatAxe,
                MaxHealth = 130f,
                AttackDamage = 29f,
                AttackRange = 2.85f,
                AttackArcDegrees = 135f,
                WindupDuration = 0.26f,
                ActiveSwingDuration = 0.225f,
                RecoveryDuration = 0.33f,
                AttackCooldown = 0.26f,
                BlockDamageMultiplier = 0.34f,
                MoveSpeedMultiplier = 0.94f,
                HeightScale = 1.12f,
                TorsoWidthScale = 1.24f,
                BellyDepthScale = 1.08f,
                HeadScale = 0.86f,
                LegLengthScale = 0.96f,
                LimbThicknessScale = 1.26f,
                HasRoundBelly = false,
                StrideFreqMult = 0.90f,
                BounceMult = 0.92f,
                WeightSwayMult = 1.22f,
                SkinColor = ArenaPalette.SkinTone,
                HairColor = ArenaPalette.HairDark,
                PrimaryColor = ArenaPalette.CrimsonTasset,
                SecondaryColor = ArenaPalette.IronArmor,
                AccentColor = ArenaPalette.IronDark,
                Headgear = CharacterHeadgearStyle.RomanCrest,
                HasCape = false,
                HasPauldron = true,
                HasBeard = false,
                HasMustache = false,
                HasScarf = false,
                HasNoseBandage = false,
                HasRosyCheeks = false
            },
            new GladiatorCharacterSpec
            {
                Id = GladiatorCharacterId.Sera,
                DisplayName = "Sera",
                RoleTag = "Güneş Muhafızı",
                WeaponLabel = "Altın Savaş Asası",
                BuildLabel = "Zarif · Uzun Bacak",
                WeaponType = GladiatorWeaponType.BattleStaff,
                MaxHealth = 98f,
                AttackDamage = 21f,
                AttackRange = 3.15f,
                AttackArcDegrees = 128f,
                WindupDuration = 0.125f,
                ActiveSwingDuration = 0.145f,
                RecoveryDuration = 0.19f,
                AttackCooldown = 0.13f,
                BlockDamageMultiplier = 0.38f,
                MoveSpeedMultiplier = 1.12f,
                HeightScale = 1.05f,
                TorsoWidthScale = 0.85f,
                BellyDepthScale = 0.85f,
                HeadScale = 0.94f,
                LegLengthScale = 1.08f,
                LimbThicknessScale = 0.88f,
                HasRoundBelly = false,
                StrideFreqMult = 1.06f,
                BounceMult = 1.15f,
                WeightSwayMult = 1.05f,
                SkinColor = ArenaPalette.SkinToneTan,
                HairColor = ArenaPalette.HairDark,
                PrimaryColor = ArenaPalette.CharSeraViolet,
                SecondaryColor = ArenaPalette.GoldAccent,
                AccentColor = ArenaPalette.BandageCream,
                Headgear = CharacterHeadgearStyle.LaurelBun,
                HasCape = true,
                HasPauldron = false,
                HasBeard = false,
                HasMustache = false,
                HasScarf = false,
                HasNoseBandage = false,
                HasRosyCheeks = true
            },
            new GladiatorCharacterSpec
            {
                Id = GladiatorCharacterId.Koda,
                DisplayName = "Koda",
                RoleTag = "Çukur Savaşçısı",
                WeaponLabel = "Dikenli Gürz",
                BuildLabel = "Atik · Sıkı Kaslı",
                WeaponType = GladiatorWeaponType.SpikedMace,
                MaxHealth = 105f,
                AttackDamage = 24f,
                AttackRange = 2.45f,
                AttackArcDegrees = 120f,
                WindupDuration = 0.20f,
                ActiveSwingDuration = 0.19f,
                RecoveryDuration = 0.27f,
                AttackCooldown = 0.21f,
                BlockDamageMultiplier = 0.32f,
                MoveSpeedMultiplier = 1.10f,
                HeightScale = 0.88f,
                TorsoWidthScale = 1.00f,
                BellyDepthScale = 0.98f,
                HeadScale = 1.02f,
                LegLengthScale = 0.90f,
                LimbThicknessScale = 1.00f,
                HasRoundBelly = false,
                StrideFreqMult = 1.22f,
                BounceMult = 1.24f,
                WeightSwayMult = 1.08f,
                SkinColor = ArenaPalette.SkinTone,
                HairColor = ArenaPalette.SpikyBlack,
                PrimaryColor = ArenaPalette.CharKodaCoral,
                SecondaryColor = ArenaPalette.IronArmor,
                AccentColor = ArenaPalette.GoldAccent,
                Headgear = CharacterHeadgearStyle.SpikyBandana,
                HasCape = false,
                HasPauldron = false,
                HasBeard = false,
                HasMustache = false,
                HasScarf = true,
                HasNoseBandage = true,
                HasRosyCheeks = false
            },
            new GladiatorCharacterSpec
            {
                Id = GladiatorCharacterId.Vex,
                DisplayName = "Vex",
                RoleTag = "Çöl Düellocusu",
                WeaponLabel = "Eğri Pala",
                BuildLabel = "Uzun · Çevik Kılıç",
                WeaponType = GladiatorWeaponType.CurvedSabre,
                MaxHealth = 104f,
                AttackDamage = 23f,
                AttackRange = 2.75f,
                AttackArcDegrees = 124f,
                WindupDuration = 0.105f,
                ActiveSwingDuration = 0.13f,
                RecoveryDuration = 0.165f,
                AttackCooldown = 0.11f,
                BlockDamageMultiplier = 0.36f,
                MoveSpeedMultiplier = 1.13f,
                HeightScale = 1.06f,
                TorsoWidthScale = 0.96f,
                BellyDepthScale = 0.94f,
                HeadScale = 0.93f,
                LegLengthScale = 1.06f,
                LimbThicknessScale = 0.96f,
                HasRoundBelly = false,
                StrideFreqMult = 1.08f,
                BounceMult = 1.05f,
                WeightSwayMult = 1.00f,
                SkinColor = ArenaPalette.SkinToneDeep,
                HairColor = ArenaPalette.HairDark,
                PrimaryColor = ArenaPalette.CharVexEmerald,
                SecondaryColor = ArenaPalette.TurbanCream,
                AccentColor = ArenaPalette.RubyGem,
                Headgear = CharacterHeadgearStyle.DesertTurban,
                HasCape = true,
                HasPauldron = false,
                HasBeard = false,
                HasMustache = true,
                HasScarf = false,
                HasNoseBandage = false,
                HasRosyCheeks = false
            },
            new GladiatorCharacterSpec
            {
                Id = GladiatorCharacterId.Kenji,
                DisplayName = "Kenji",
                RoleTag = "Gölge Samurayı",
                WeaponLabel = "Samuray Katanası",
                BuildLabel = "Çevik · Ustalaşmış",
                WeaponType = GladiatorWeaponType.Katana,
                MaxHealth = 92f,
                AttackDamage = 23f,
                AttackRange = 2.95f,
                AttackArcDegrees = 128f,
                WindupDuration = 0.095f,
                ActiveSwingDuration = 0.12f,
                RecoveryDuration = 0.15f,
                AttackCooldown = 0.095f,
                BlockDamageMultiplier = 0.34f,
                MoveSpeedMultiplier = 1.15f,
                HeightScale = 1.04f,
                TorsoWidthScale = 0.94f,
                BellyDepthScale = 0.92f,
                HeadScale = 0.93f,
                LegLengthScale = 1.06f,
                LimbThicknessScale = 0.94f,
                HasRoundBelly = false,
                StrideFreqMult = 1.12f,
                BounceMult = 1.04f,
                WeightSwayMult = 0.92f,
                SkinColor = ArenaPalette.SkinTone,
                HairColor = ArenaPalette.SpikyBlack,
                PrimaryColor = ArenaPalette.CharKenjiIndigo,
                SecondaryColor = ArenaPalette.CharKenjiCrimson,
                AccentColor = ArenaPalette.GoldAccent,
                Headgear = CharacterHeadgearStyle.SamuraiKabuto,
                HasCape = false,
                HasPauldron = true,
                HasBeard = false,
                HasMustache = false,
                HasScarf = true,
                HasNoseBandage = false,
                HasRosyCheeks = false
            },
            new GladiatorCharacterSpec
            {
                Id = GladiatorCharacterId.Ronan,
                DisplayName = "Ronan",
                RoleTag = "Kapan Avcısı",
                WeaponLabel = "Kancalı Orak",
                BuildLabel = "Sağlam · Sinsi Avcı",
                WeaponType = GladiatorWeaponType.HookSickle,
                MaxHealth = 108f,
                AttackDamage = 21f,
                AttackRange = 2.65f,
                AttackArcDegrees = 122f,
                WindupDuration = 0.14f,
                ActiveSwingDuration = 0.155f,
                RecoveryDuration = 0.21f,
                AttackCooldown = 0.15f,
                BlockDamageMultiplier = 0.38f,
                MoveSpeedMultiplier = 1.06f,
                HeightScale = 1.03f,
                TorsoWidthScale = 1.06f,
                BellyDepthScale = 1.02f,
                HeadScale = 0.94f,
                LegLengthScale = 1.01f,
                LimbThicknessScale = 1.05f,
                HasRoundBelly = false,
                StrideFreqMult = 1.02f,
                BounceMult = 1.00f,
                WeightSwayMult = 1.04f,
                SkinColor = ArenaPalette.SkinToneTan,
                HairColor = ArenaPalette.HairChestnut,
                PrimaryColor = ArenaPalette.CharRonanOlive,
                SecondaryColor = ArenaPalette.CharRonanBronze,
                AccentColor = ArenaPalette.CrimsonTasset,
                Headgear = CharacterHeadgearStyle.HunterHood,
                HasCape = false,
                HasPauldron = true,
                HasBeard = false,
                HasMustache = true,
                HasScarf = true,
                HasNoseBandage = false,
                HasRosyCheeks = false
            }
        };

        public static GladiatorCharacterSpec Get(GladiatorCharacterId id)
        {
            int idx = (int)id;
            if (idx >= 0 && idx < All.Length)
                return All[idx];
            return All[0];
        }

        public static List<GladiatorCharacterSpec> GetOtherSeven(GladiatorCharacterId excluded)
        {
            var list = new List<GladiatorCharacterSpec>(All.Length - 1);
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Id != excluded)
                    list.Add(All[i]);
            }
            return list;
        }

        public static string GetAttackSpeedLabel(GladiatorWeaponType weapon)
        {
            return weapon switch
            {
                GladiatorWeaponType.DualBlades => "Çok Hızlı",
                GladiatorWeaponType.Katana => "Çok Hızlı",
                GladiatorWeaponType.CurvedSabre => "Hızlı",
                GladiatorWeaponType.BattleStaff => "Seri",
                GladiatorWeaponType.HookSickle => "Orta-Seri",
                GladiatorWeaponType.SwordShield => "Orta",
                GladiatorWeaponType.SpikedMace => "Ağır-Orta",
                GladiatorWeaponType.GreatAxe => "Ağır",
                GladiatorWeaponType.WarClub => "Çok Ağır",
                GladiatorWeaponType.WarHammer => "Çok Ağır",
                _ => "Orta"
            };
        }

        public static string GetDescriptionLine(GladiatorCharacterSpec spec)
        {
            return $"{spec.DisplayName.ToUpperInvariant()} ({spec.RoleTag})  ·  {spec.BuildLabel}  ·  {spec.WeaponLabel} (Hız: {GetAttackSpeedLabel(spec.WeaponType)})  |  Can {Mathf.RoundToInt(spec.MaxHealth)}  |  [R] {GladiatorCombat.GetSpecialName(spec.WeaponType)}";
        }
    }
}