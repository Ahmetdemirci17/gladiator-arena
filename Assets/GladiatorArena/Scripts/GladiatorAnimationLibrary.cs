using System;
using UnityEngine;

namespace GladiatorArena
{
    [Serializable]
    public class HumanoidClipSet
    {
        public AnimationClip idleRelaxed;
        public AnimationClip combatIdle1H;
        public AnimationClip combatIdle2H;
        public AnimationClip combatIdlePolearm;

        public AnimationClip runForward;
        public AnimationClip runBackward;
        public AnimationClip strafeLeft;
        public AnimationClip strafeRight;

        public AnimationClip attack1HRight;
        public AnimationClip attack1HLeft;
        public AnimationClip attack1HAlt;
        public AnimationClip attackShield;
        public AnimationClip attack2HPrimary;
        public AnimationClip attack2HAlt;
        public AnimationClip attackPolearm;

        public AnimationClip blockLoop;
        public AnimationClip rollForward;
        public AnimationClip rollBackward;
        public AnimationClip rollLeft;
        public AnimationClip rollRight;

        public AnimationClip getHit;
        public AnimationClip stunnedLoop;
        public AnimationClip specialBuff;
    }

    /// <summary>
    /// Runtime-accessible library of curated Humanoid motion-capture clips from
    /// Kevin Iglesias (Human Melee Animations FREE) and Blink (32 RPG Animations).
    /// Stored at Resources/GladiatorAnimationLibrary.asset so it works in Editor & Builds.
    /// </summary>
    [CreateAssetMenu(menuName = "GladiatorArena/Animation Library", fileName = "GladiatorAnimationLibrary")]
    public class GladiatorAnimationLibrary : ScriptableObject
    {
        public GameObject maleRigPrefab;
        public GameObject femaleRigPrefab;

        public HumanoidClipSet maleClips = new HumanoidClipSet();
        public HumanoidClipSet femaleClips = new HumanoidClipSet();

        private static GladiatorAnimationLibrary s_Cached;

        public static GladiatorAnimationLibrary Load()
        {
            if (s_Cached == null)
                s_Cached = Resources.Load<GladiatorAnimationLibrary>("GladiatorAnimationLibrary");
            return s_Cached;
        }

        public static bool IsFemaleCharacter(GladiatorCharacterId id)
        {
            return id == GladiatorCharacterId.Lina || id == GladiatorCharacterId.Sera;
        }

        public GameObject GetRigPrefab(GladiatorCharacterId id)
        {
            return IsFemaleCharacter(id) && femaleRigPrefab != null ? femaleRigPrefab : maleRigPrefab;
        }

        public HumanoidClipSet GetClipSet(GladiatorCharacterId id)
        {
            return IsFemaleCharacter(id) && femaleClips != null && femaleClips.combatIdle1H != null
                ? femaleClips
                : maleClips;
        }
    }
}
