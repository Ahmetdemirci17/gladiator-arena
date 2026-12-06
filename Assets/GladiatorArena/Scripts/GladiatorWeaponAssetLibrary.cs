using System;
using UnityEngine;

namespace GladiatorArena
{
    [Serializable]
    public class MountedWeaponEntry
    {
        public GameObject prefab;
        public Vector3 localPosition;
        public Vector3 localEulerAngles;
        public Vector3 localScale = Vector3.one;

        public bool IsValid => prefab != null;
    }

    /// <summary>
    /// Runtime-accessible library of curated 3D Medieval Weaponry prefabs and hand/guard
    /// calibration transforms. Stored at Resources/GladiatorWeaponAssetLibrary.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "GladiatorArena/Weapon Asset Library", fileName = "GladiatorWeaponAssetLibrary")]
    public class GladiatorWeaponAssetLibrary : ScriptableObject
    {
        [Header("Gladiator Shield & Weapon Overrides")]
        public MountedWeaponEntry marcusSword = new MountedWeaponEntry();
        public MountedWeaponEntry marcusShield = new MountedWeaponEntry();
        public MountedWeaponEntry kodaShield = new MountedWeaponEntry();
        public MountedWeaponEntry vexSabre = new MountedWeaponEntry();
        public MountedWeaponEntry linaBladeRight = new MountedWeaponEntry();
        public MountedWeaponEntry linaBladeLeft = new MountedWeaponEntry();

        [Header("Colosseum Armory Wall Trophies (all 4 shields + spears + swords)")]
        public MountedWeaponEntry[] arenaTrophyShields;
        public MountedWeaponEntry[] arenaTrophySpears;
        public MountedWeaponEntry[] arenaTrophySwords;

        private static GladiatorWeaponAssetLibrary s_Cached;

        public static GladiatorWeaponAssetLibrary Load()
        {
            if (s_Cached == null)
                s_Cached = Resources.Load<GladiatorWeaponAssetLibrary>("GladiatorWeaponAssetLibrary");
            return s_Cached;
        }
    }
}
