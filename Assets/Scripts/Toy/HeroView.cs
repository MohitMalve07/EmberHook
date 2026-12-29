using UnityEngine;

namespace EmberHook
{
    /// <summary>In the order of the clips in HeroView.</summary>
    public enum HeroAction { Stand, Throw, Zip, Rise, Fall, Swing, Land, Hurt, Out }

    /// <summary>The lamplighter in layers: body, hook arm, scarf and lantern. Reads the run and never changes it.</summary>
    public sealed class HeroView : MonoBehaviour
    {
        private const float Pixel = 1f / PixelScreen.PixelsPerUnit;
        private const float BlinkRate = 12f;
        private const float ScaredBelow = 3.5f; // his eyes widen when the Blaze is this close to his feet
        private const float DriftRate = 9f;     // scarf and lantern follow one beat late
        private const float ScarfStill = 1.5f;
        private const float LanternStill = 2.5f;
        private const float ScarfFps = 8f;
        private const int ColdOutFrame = 6;     // from here on his own colors have gone cold
        private static readonly Vector2 ScarfKnot = new(-3f * Pixel, 0f);
        private static readonly Vector2 Shoulder = new(4f * Pixel, -2f * Pixel);
        private const float ArmLength = 11f * Pixel;

        /// <summary>The middle of the lantern's glass. The wall light shines from here.</summary>
        public static readonly Vector2 LanternHand = new(9f * Pixel, -3f * Pixel);
        private static readonly Vector2 LanternHandle = LanternHand + new Vector2(0f, 7f * Pixel);

        [SerializeField] private GameObject body;
        [SerializeField] private SpriteRenderer figure;
        [SerializeField] private SpriteRenderer arm;
        [SerializeField] private SpriteRenderer scarf;
        [SerializeField] private SpriteRenderer lantern;
        [SerializeField] private SpriteClip[] actions;
        [Tooltip("The first six actions again, with wide eyes.")]
        [SerializeField] private SpriteClip[] scared;
        [SerializeField] private Sprite[] arms;
        [SerializeField] private Sprite[] scarves;
        [Tooltip("Three tilts for each Heat, then three without a flame.")]
        [SerializeField] private Sprite[] lanterns;

        private Vector2 _drift;
        private int _hurts;
        private bool _grounded;
        private float _sinceHurt;
        private float _sinceLanding;
        private float _sinceEnd;

        /// <summary>Where the rope leaves the hand.</summary>
        public Vector2 Hand { get; private set; }

        public void Begin(ClimbRun run)
        {
            _drift = run.Hero.Velocity;
            _hurts = run.Stats.Hurts;
            _grounded = true;
            _sinceHurt = _sinceLanding = 100f;
            _sinceEnd = 0f;
        }

        public void Draw(ClimbRun run, Vector2 at)
        {
            Climber climber = run.Hero;
            // From changes in state, because a slow frame can hold several steps.
            _sinceHurt = run.Stats.Hurts > _hurts ? 0f : _sinceHurt + Time.deltaTime;
            _sinceLanding = climber.Grounded && !_grounded ? 0f : _sinceLanding + Time.deltaTime;
            _sinceEnd = run.Ended ? _sinceEnd + Time.deltaTime : 0f;
            _hurts = run.Stats.Hurts;
            _grounded = climber.Grounded;
            _drift = Vector2.Lerp(_drift, climber.Velocity, 1f - Mathf.Exp(-DriftRate * Time.deltaTime));

            at = PixelScreen.Snap(at);
            transform.position = at;
            bool hurt = _sinceHurt < actions[(int)HeroAction.Hurt].Length;
            body.SetActive(!run.Safe || run.Ended || hurt || Mathf.Repeat(run.Seconds * BlinkRate, 2f) < 1f);

            HeroAction action = Choose(run.Ended, hurt, climber.State, climber.Grounded,
                _sinceLanding < actions[(int)HeroAction.Land].Length, climber.Velocity.y);
            Vector2 rope = climber.Hooked != null ? (climber.Hooked.Position - at).normalized : Vector2.up;
            bool afraid = climber.FeetY - run.Blaze.Y < ScaredBelow && (int)action < scared.Length;
            SpriteClip clip = (afraid ? scared : actions)[(int)action];
            figure.sprite = action switch
            {
                HeroAction.Swing => clip.frames[SwingFrame(rope)],
                HeroAction.Throw => clip.frames[climber.ThrowProgress < 0.5f ? 0 : 1],
                HeroAction.Land => clip.Once(_sinceLanding),
                HeroAction.Hurt => clip.Once(_sinceHurt),
                HeroAction.Out => clip.Once(_sinceEnd),
                _ => clip.Loop(run.Seconds)
            };

            DrawArm(climber.Hooked != null && !run.Ended, rope, at);
            bool cold = run.Ended && (int)(_sinceEnd * clip.fps) >= ColdOutFrame;
            scarf.enabled = !cold;
            scarf.sprite = scarves[ScarfDirection(_drift) * 2 + (int)Mathf.Repeat(run.Seconds * ScarfFps, 2f)];
            scarf.transform.localPosition = ScarfKnot;
            int tilt = _drift.x > LanternStill ? 2 : _drift.x < -LanternStill ? 0 : 1;
            lantern.sprite = lanterns[(run.Ended ? 4 : (int)run.Heat) * 3 + tilt];
            lantern.transform.localPosition = LanternHandle;
        }

        private void DrawArm(bool hooking, Vector2 rope, Vector2 at)
        {
            arm.enabled = hooking;
            Vector2 shoulder = new(rope.x < 0f ? -Shoulder.x : Shoulder.x, Shoulder.y);
            arm.transform.localPosition = shoulder;
            arm.sprite = arms[ArmFrame(rope)];
            Hand = at + shoulder + rope * ArmLength;
        }

        public static HeroAction Choose(bool ended, bool hurt, HookState state, bool grounded, bool landing, float speedUp)
        {
            if (ended) return HeroAction.Out;
            if (hurt) return HeroAction.Hurt;
            return state switch
            {
                HookState.Flying => HeroAction.Throw,
                HookState.Zipping => HeroAction.Zip,
                HookState.Swinging => HeroAction.Swing,
                _ when grounded => landing ? HeroAction.Land : HeroAction.Stand,
                _ => speedUp > 0f ? HeroAction.Rise : HeroAction.Fall
            };
        }

        /// <summary>16 frames, counterclockwise from pointing right.</summary>
        public static int ArmFrame(Vector2 rope) => Turn(rope, 16);

        /// <summary>5 frames. His legs hang away from the rope: first to the left, last to the right.</summary>
        public static int SwingFrame(Vector2 rope) => 2 - Mathf.RoundToInt(Mathf.Clamp(rope.x, -1f, 1f) * 2f);

        /// <summary>8 directions, counterclockwise from right. It trails behind, and hangs down to the left when he is still.</summary>
        public static int ScarfDirection(Vector2 drift) => drift.magnitude < ScarfStill ? 5 : Turn(-drift, 8);

        private static int Turn(Vector2 direction, int steps) =>
            (Mathf.RoundToInt(Mathf.Atan2(direction.y, direction.x) / (2f * Mathf.PI) * steps) + steps) % steps;
    }
}
