using UnityEngine;
using UnityEngine.Serialization;

namespace EmberHook
{
    /// <summary>Every number that shapes the climb. Units are world units and seconds unless the name says meters.</summary>
    [CreateAssetMenu(menuName = "EmberHook/Climb Tuning")]
    public sealed class ClimbTuning : ScriptableObject
    {
        [Header("Shaft and hero")]
        public float metersPerUnit = 4f;
        public float shaftHalfWidth = 4.35f;
        public float heroHalfWidth = 0.4f;
        public float heroHalfHeight = 0.75f;

        [Header("Steering")]
        public float steerSpeed = 6.4f;
        public float groundAccel = 52f;
        public float airAccel = 32f;
        [Tooltip("Slowdown in the air with no steering, or when faster than steering allows. Low keeps a swing launch alive.")]
        public float airDrag = 10f;
        public float gravity = 22f;
        public float maxFallSpeed = 9.5f;

        [Header("Hook")]
        public float hookReach = 6f;
        public float hookFlightTime = 0.06f;
        public float zipSpeed = 18f;
        public float launchSpeed = 10f;
        public float missRecharge = 0.5f;
        public float missHover = 0.15f;

        [Header("Aim")]
        [Tooltip("Aim tilt from straight up at full steering, in degrees.")]
        public float maxAimAngle = 60f;
        [Tooltip("Below this, the hook takes the nearest target above.")]
        public float steerAimThreshold = 0.15f;
        [Tooltip("A new target must beat the framed one by this share. Stops flicker between near ties.")]
        [Range(0f, 0.5f)] public float switchMargin = 0.15f;
        [Tooltip("Tap control only: how long the aim lasts after the thumb lifts to tap.")]
        public float aimMemory = 0.25f;

        [Header("Swing")]
        public float swingMinHold = 0.2f;
        public float swingRadius = 1.25f;
        public float swingGrowTime = 0.12f;
        public float swingLaunchBonus = 1.25f;

        [Header("Blaze")]
        [FormerlySerializedAs("lineSpeedMeters")] public float blazeSpeedMeters = 10f;
        public float blazeSpeedPerTierMeters = 1.4f;
        [FormerlySerializedAs("lineStartGap")] public float blazeStartGap = 8f;
        [FormerlySerializedAs("lineMaxGap")] public float blazeMaxGap = 14f;
        [Tooltip("How high touching the Blaze throws the hero.")]
        public float blazeThrowHeight = 10f;
        public float blazeShove = 1.5f;
        [Tooltip("After a shove the Blaze may trail beyond its maximum gap. It wins that back at this speed.")]
        public float shoveRecovery = 0.5f;
        public int mealsPerBurp = 5;

        [Header("Health")]
        public int flames = 3;
        public float safeTime = 1.6f;

        [Header("Lantern")]
        public float sparkDamage = 1f;
        public float sparkInterval = 0.24f;
        [Tooltip("Must beat the zip speed, or the hero outruns the sparks.")]
        public float sparkSpeed = 26f;
        [Tooltip("Sparks end here, so they never hit enemies above the screen.")]
        public float sparkRange = 12f;
        public float warmFireRate = 1.15f;
        public float brightFireRate = 1.3f;

        [Header("Hooking enemies")]
        public int strikeDamage = 4;
        [Tooltip("A kill this soon after hooking the enemy still counts as a hook kill.")]
        public float hookKillTime = 1f;
        public float hurlSpeed = 12f;
        public float hurlMaxSpeed = 24f;
        public int hurlHitCoins = 5;

        [Header("Coins")]
        public int shieldCoins = 3;
        public int treasureCoins = 25;
        public float coinPickupRadius = 0.9f;
        [Range(0f, 1f)] public float fallenLanternShare = 0.25f;
        [Tooltip("The next run, then two more.")]
        public int fallenLanternRuns = 3;

        [Header("Enemies")]
        public float warningTime = 0.35f;
        public float mothSpeed = 2.2f;
        public float mothChaseSpeed = 3f;
        public float mothSight = 7f;
        public float thornSwingAngle = 50f;
        public float thornSwingTime = 3.2f;
        public float thornRopeLength = 2.2f;

        [Header("Tower")]
        public RoomSet rooms;
        [Tooltip("Height where each harder tier begins.")]
        public int[] tierStartMeters = { 0, 800, 2000 };
        [Range(0f, 1f)] public float currentTierShare = 0.7f;
        public float brazierEveryMeters = 200f;
        [Tooltip("Landing on a brazier with a shorter chain does not light it.")]
        public int brazierMinChain = 3;

        public int TierAt(float meters)
        {
            int tier = 0;
            while (tier + 1 < tierStartMeters.Length && meters >= tierStartMeters[tier + 1]) tier++;
            return tier;
        }
    }
}
