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
        [Tooltip("Tilt this close to the center does nothing, in degrees.")]
        public float tiltDeadZone = 2.5f;
        [Tooltip("Tilt for full steering, in degrees. One for each sensitivity the player can choose, lowest first.")]
        public float[] tiltFull = { 32f, 25f, 18f, 13f, 9f };
        [Tooltip("Seconds the tilt takes to settle. Less answers faster, more hides the shake of a tap.")]
        public float tiltSmoothing = 0.06f;
        public float groundAccel = 52f;
        public float airAccel = 32f;
        [Tooltip("Slowdown in the air with no steering, or when faster than steering allows. Low keeps a swing launch alive.")]
        public float airDrag = 10f;
        public float gravity = 22f;
        public float maxFallSpeed = 9.5f;

        [Header("Hook")]
        public float hookReach = 6f;
        [Tooltip("The hook takes the nearest target within this many degrees of straight up. Wider asks for less steering, and lets spam climb.")]
        [FormerlySerializedAs("maxAimError")] public float hookAngle = 30f;
        [Tooltip("Falling faster than this with nothing in that angle, the hook takes the nearest target at any side above him. Lower lets taps without steering climb.")]
        public float rescueFallSpeed = 2f;
        public float hookFlightTime = 0.06f;
        public float zipSpeed = 18f;
        public float launchSpeed = 10f;
        [Tooltip("The empty hand after a miss. Tapping again in the air starts it over, see Longest Wait.")]
        public float missRecharge = 0.55f;
        [Tooltip("Shorter after a tap too early on the rope, because one slip is not spam.")]
        public float slipRecharge = 0.3f;
        public float missHover = 0.15f;
        [Tooltip("In the air, a tap during such a wait starts it over, but this long after the miss the hand is full again. Less lets spam climb, more locks out a player in panic.")]
        public float longestWait = 1.75f;
        [Tooltip("The same in a boss fight, where there is often nothing to hook.")]
        public float fightLongestWait = 1.1f;
        [Tooltip("Taps closer together than this are mashing. While climbing, the hand stays empty until it stops.")]
        public float mashGap = 0.27f;
        [Tooltip("A tap this long after the frame went away still hooks that target. Longer lets spam climb.")]
        public float frameMemory = 0.06f;
        [Tooltip("The same in a boss fight, where a part can shut just before his thumb is down.")]
        public float fightFrameMemory = 0.12f;

        [Header("Launch")]
        [Tooltip("Sideways launch speed at full steering. More than the steering speed, so a launch is a real choice.")]
        public float launchSideSpeed = 8f;
        [Tooltip("With no steering, this share of the rope's sideways pull goes into the launch.")]
        [Range(0f, 1f)] public float ropeCarry = 0.35f;
        [Tooltip("A tap this long before he reaches the target is a clean catch. Earlier, he lets go of the rope.")]
        public float catchEarly = 0.1f;
        [Tooltip("A tap this long after the launch still counts as a clean catch.")]
        public float catchLate = 0.08f;
        [Tooltip("Each clean catch in a row speeds up the rope and the launch by this share.")]
        public float momentumStep = 0.08f;
        public int momentumMost = 3;

        [Tooltip("A new target must beat the framed one by this share. Stops flicker between near ties.")]
        [Range(0f, 0.5f)] public float switchMargin = 0.15f;

        [Header("Swing")]
        [Tooltip("Steering stronger than this turns the swing to that side.")]
        [FormerlySerializedAs("steerAimThreshold")] public float swingSteer = 0.15f;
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
        [Tooltip("A small candle that gives one flame back hangs in the tower about this often. 0 for none.")]
        public float candleEveryMeters = 600f;
        [Tooltip("The first one is no lower than this.")]
        public float firstCandleMeters = 220f;
        public float candlePickupRadius = 1.1f;
        [Tooltip("What it pays when he has all his flames.")]
        public int candleCoins = 5;

        [Header("Ad rewards")]
        [Tooltip("In the order of the AdPlace enum. 0 is no daily limit: the Second Wind comes once per run.")]
        public int[] adsPerDay = { 0, 5, 3, 2, 1 };
        public int crateCoins = 150;
        [Tooltip("So far the Blaze drops back when he goes on.")]
        public float secondWindDrop = 10f;
        [Tooltip("The least he rises when he goes on.")]
        public float secondWindHop = 3f;

        [Header("Lantern")]
        public float sparkDamage = 1f;
        [Tooltip("In the order of the LanternKind enum.")]
        public LanternNumbers[] lanterns =
        {
            new(0, 0, 1f, 0.24f), new(200, 250, 1f, 0.52f), new(600, 700, 1.7f, 0.64f), new(1600, 1800, 1f, 0.36f), new(3200, 4000, 0.35f, 0.08f)
        };
        [Tooltip("Each mastery step makes a lantern fire faster by this share. Speed and not damage, because small steps of damage vanish: a foe needs whole sparks.")]
        public float masteryHaste = 0.05f;
        [Tooltip("Foes that the sparks of one lantern must defeat before each step of its mastery is for sale. All runs together, counted from the first one.")]
        public int[] masteryFoes = { 30, 120, 300 };
        [Tooltip("As many as Mastery Foes. The same for each lantern.")]
        public int[] masteryPrices = { 250, 600, 1400 };
        [Tooltip("Degrees between two sparks of the Fan.")]
        public float fanAngle = 14f;
        [Tooltip("Degrees from straight up. Wide enough to reach a wall from the middle of the shaft and come back.")]
        public float prismAngle = 40f;
        [Tooltip("Seconds between the sparks of one Firework row.")]
        public float fireworkGap = 0.065f;
        [Tooltip("A lantern the player does not own hangs somewhere between these two heights of every floor. Farther apart, and it could pop up on the screen.")]
        public float lentFromMeters = 100f;
        public float lentToMeters = 160f;
        [Tooltip("Must beat the zip speed, or the hero outruns the sparks.")]
        public float sparkSpeed = 26f;
        [Tooltip("Sparks end here, so they never hit enemies above the screen.")]
        public float sparkRange = 12f;
        public float warmFireRate = 1.15f;
        public float brightFireRate = 1.3f;

        [Header("Upgrades")]
        [Tooltip("In the order of the UpgradeKind enum. The first prices are the GDD's, the later ones rise by how much a level helps. Never fewer prices than before: a save keeps the level.")]
        public UpgradeNumbers[] upgrades =
        {
            new(0.45f, 0, 60, 110, 300, 700), new(0.08f, 0, 90, 180, 360, 720, 1450), new(1f, 0, 150, 600, 3000), new(0.3f, 5, 100, 200, 600, 1400),
            new(1f, 10, 100, 200, 600, 1400), new(0.5f, 3, 120, 240, 480, 950), new(0.08f, 3, 130, 270, 800, 1900, 3500), new(3f, 1, 4000)
        };
        [Tooltip("Share added to every pot. Only the Deep Pot raises it.")]
        public float potBonus;
        [Tooltip("Units past the pickup radius from which coins fly to him. Only the Coin Magnet raises it.")]
        public float coinMagnet;
        [Tooltip("The chain a run begins with. Only the Warm Start raises it.")]
        public int startChain;

        [Header("Avatars")]
        [Tooltip("What unlocks each, in the order of the AvatarKind enum: nothing, meters in all, bosses, coins in all, runs past the first floor, bosses, coins in all, meters in one run.")]
        public int[] avatarNeeds = { 0, 5000, 1, 6000, 20, 50, 45000, 4000 };

        [Header("Windows and daily tasks")]
        [Tooltip("Coins for lighting a window, one number for each floor of the tower on the menu. To be set again when real income is known.")]
        public int[] windowCoins = { 20, 40, 60, 100 };
        [Tooltip("Easy, medium and hard. The GDD allows 300 in all, a little more than one regular run.")]
        public int[] dailyCoins = { 60, 90, 150 };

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
        [Tooltip("A chest that enemies guard.")]
        public int guardedChestCoins = 40;
        public float coinPickupRadius = 0.9f;
        [Range(0f, 1f)] public float fallenLanternShare = 0.25f;
        [Tooltip("The next run, then two more.")]
        public int fallenLanternRuns = 3;

        [Header("Topple")]
        public float toppleMaxSpeed = 22f;
        [Tooltip("Into the pot. The first enemy crushed pays this, the second twice this, and so on.")]
        public int toppleCoins = 3;

        [Header("Near misses and slow motion")]
        public float singedGap = 0.5f;
        public int singedCoins = 3;
        public float singedEvery = 2f;
        public float singedSlow = 0.08f;
        [Tooltip("Strikes and injuries.")]
        public float hitSlow = 0.05f;
        [Range(0f, 1f)] public float slowRate = 0.15f;

        [Header("Wicks")]
        public float firstWickMeters = 300f;
        [Tooltip("How far above the hero a row starts to sink.")]
        public float wickSight = 12f;
        public float wickSinkSpeed = 1.6f;
        public float longRopeReach = 1.5f;
        public float doubleKnotReach = 3.5f;
        public float badTasteShove = 2f;
        public int warmHeartEvery = 3;
        [Tooltip("Added to the launch speed.")]
        public float springCoilLaunch = 1f;
        public float magnetReach = 3f;
        [Tooltip("Must beat the fastest rope, or the coins trail behind him.")]
        public float magnetSpeed = 30f;
        public int looseChangeCoins = 3;
        public float glassLampDamage = 1.5f;
        [Tooltip("A falling topple drops burning oil each time it has fallen this far.")]
        public float oilEvery = 0.75f;
        public float oilDamage = 2f;
        public float oilTime = 1.5f;
        public float oilSpread = 1.5f;
        [Tooltip("The flames rise. A trail that hung where it fell stayed below the hero and burned almost nothing.")]
        public float oilRise = 8f;

        [Header("Fusions")]
        [Tooltip("Gold Fishing pulls coins and treasure from this far.")]
        public float goldFishingReach = 9f;
        [Tooltip("Added to the Wrecking Ball's radius with each hit. Whole or half units keep its pixels even.")]
        public float wreckingBallGrowth = 0.5f;
        public float wreckingBallMost = 1.5f;
        [Tooltip("Lighthouse: seconds for the beam to swing from one side to the other.")]
        public float beamSweepTime = 0.8f;
        [Tooltip("Degrees from straight up.")]
        public float beamWidest = 75f;
        [Tooltip("As many sparks at once, one time for each swing.")]
        public float beamDamage = 2f;

        [Header("Floors and bosses")]
        [Tooltip("Wicks and the boss come back at the same heights on every floor.")]
        public float floorMeters = 1600f;
        public float theftMeters = 500f;
        [Tooltip("The special room starts somewhere between these two heights of its floor, after the thief and before the boss.")]
        public float specialFromMeters = 800f;
        public float specialToMeters = 1000f;
        public int theftCoins = 10;
        public float bossMeters = 1100f;
        [Tooltip("The Stockpot's.")]
        public float bossHealth = 60f;
        public float bossOpenTime = 5f;
        public float bossShutTime = 1.5f;
        [Tooltip("How far a boss moves, as a share of the room it has. 0 keeps it still.")]
        [Range(0f, 1f)] public float bossDrift = 1f;
        [Tooltip("About the seconds it takes to get there. Higher is lazier.")]
        public float bossDriftTime = 0.3f;
        [Range(0f, 1f)] public float bossAngryShare = 0.45f;
        [Tooltip("Speeds up everything, warnings too. No warning may end up shorter than the warning time.")]
        public float bossAngrySpeed = 1.25f;
        public float bossAttackEvery = 2.4f;
        public float bossLobWarning = 0.6f;
        [Tooltip("Falling soup cannot hurt him while his rope is on the lid or the soup, nor for this long after.")]
        public float bossSoupShelter = 0.1f;
        public float bossSlamWarning = 0.7f;
        public float bossSlamTime = 0.45f;
        public float bossBoilWarning = 0.9f;
        public float bossBoilTime = 1f;
        [Tooltip("A wooden ledge is gone this long after he first lands on it.")]
        public float ledgeBurnTime = 1.2f;

        [Header("The Overdue")]
        public float overdueHealth = 48f;
        public float overduePageWarning = 0.6f;
        public float overduePageSpeed = 4f;
        public float overdueDiveWarning = 0.8f;
        public float overdueDiveTime = 0.7f;
        public float overdueStormWarning = 0.9f;
        public float overdueStormTime = 1f;

        [Header("The Clockwork")]
        [Tooltip("Rings ride this far from the middle of their gear. RoomTests shows how far it may grow.")]
        public float gearRadius = 0.7f;
        public float gearTurnTime = 2.2f;

        [Header("The Regulator")]
        public float regulatorHealth = 44f;
        [Tooltip("The hands of the clock meet this often.")]
        public float regulatorLineUpEvery = 4f;
        [Tooltip("The gear in its chest is open this long, half before and half after the hands meet.")]
        public float regulatorOpenTime = 1.4f;
        public float regulatorWeightWarning = 0.8f;
        public float regulatorWeightEvery = 0.6f;
        public float regulatorWeightSpeed = 14f;
        public float regulatorSwingWarning = 0.8f;
        public float regulatorSwingTime = 1.2f;
        public float regulatorFeatherWarning = 0.7f;
        public float regulatorFeatherSpeed = 8f;

        [Header("Enemies")]
        public float warningTime = 0.35f;
        public float mothSpeed = 2.2f;
        public float mothChaseSpeed = 3f;
        public float mothSight = 7f;
        public float thornSwingAngle = 50f;
        public float thornSwingTime = 3.2f;
        public float thornRopeLength = 2.2f;
        [Tooltip("No farther than the shortest screen shows, so nothing fires from out of sight.")]
        public float impSight = 7f;
        public float impRest = 0.5f;
        [Tooltip("The bellows swells this long before it fires.")]
        public float impWarning = 0.6f;
        public float fireballSpeed = 6f;
        public float falseRingBlinkEvery = 1.5f;
        [Tooltip("How long each blink lasts.")]
        public float falseRingBlinkTime = 0.35f;
        [Tooltip("The blink is heard from this near.")]
        public float falseRingHeard = 7f;

        [Header("Tower")]
        public RoomSet rooms;
        [Tooltip("How many first runs use the fixed opening.")]
        public int openingRuns = 2;
        [Tooltip("Height where each harder tier begins.")]
        public int[] tierStartMeters = { 0, 800, 2000 };
        [Range(0f, 1f)] public float currentTierShare = 0.7f;
        [Tooltip("How often only the floor's own rooms may come. The rest of the time they are mixed with the shared ones.")]
        [Range(0f, 1f)] public float ownRoomChance = 0.45f;
        public float brazierEveryMeters = 200f;
        [Tooltip("Landing on a brazier with a shorter chain does not light it.")]
        public int brazierMinChain = 3;

        /// <summary>How many whole floors are below this height.</summary>
        public int FloorNumber(float meters) => Mathf.Max(0, Mathf.FloorToInt(meters / floorMeters));

        public Floor FloorAt(float meters) => rooms.floors[FloorNumber(meters) % rooms.floors.Length];

        public int TierAt(float meters)
        {
            int tier = 0;
            while (tier + 1 < tierStartMeters.Length && meters >= tierStartMeters[tier + 1]) tier++;
            return tier;
        }
    }
}
