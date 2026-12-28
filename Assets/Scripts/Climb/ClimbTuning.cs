using UnityEngine;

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

        [Header("Rising line")]
        public float lineSpeedMeters = 10f;
        public float lineStartGap = 8f;
        public float lineMaxGap = 14f;

        [Header("Tower")]
        public float ringRiseMin = 2.6f;
        public float ringRiseMax = 4.4f;
        public float ringLinkMax = 5.5f;
        public float ringWallMargin = 1f;
        [Range(0f, 1f)] public float forkChance = 0.45f;
        public int ledgeEveryMin = 3;
        public int ledgeEveryMax = 5;
        public float ledgeHalfWidthMin = 1.1f;
        public float ledgeHalfWidthMax = 1.5f;
    }
}
