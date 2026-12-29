using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>
    /// The drawn effects, their flying bits, the camera kick, the flash and the vibration, all from the Art Bible's table.
    /// </summary>
    public sealed class EffectView : MonoBehaviour
    {
        public const int MostBits = 128;
        public const int MostPerBurst = 24;
        /// <summary>The room is dark this long before a brazier ignites.</summary>
        public const float BrazierPause = 0.1f;

        /// <summary>Seconds from lighting a brazier to the first coin in the counter. The coin run starts here too.</summary>
        public const float FirstCoinLands = BrazierPause + CoinFlight;
        private const float CoinFlight = 0.4f;
        private const float CoinEvery = 0.055f;
        private const int MostCoins = 8;
        private const float CoinArc = 1.5f;

        private const float BurstEvery = 0.15f;
        private const float ShakeFps = 14f;
        private const float FlashTime = 0.1f;
        private static readonly float[] ShakePath = { 1f, -1f, 0.5f, -0.5f };

        [Serializable]
        private struct Look
        {
            public RunEvent on;
            [Tooltip("Only for this boss. Empty for all.")]
            public string boss;
            public SpriteClip clip;
            [Tooltip("Sorting order of the drawing. The hero stays in front of most of them.")]
            public int order;
            public Vector2 offset;
            [Tooltip("Stays on the hero instead of the place where it happened.")]
            public bool followsHero;
            [Tooltip("Stays on the Blaze's surface, which drops back when it eats.")]
            public bool onBlaze;
            public float delay;

            [Header("Flying bits")]
            public Sprite[] bits;
            [Tooltip("How many bits each burst throws. Several bursts follow each other.")]
            public int[] bursts;
            public float speed;
            public float gravity;
            [Tooltip("Only upward.")]
            public bool upward;

            [Header("Camera and hand")]
            [Tooltip("Art pixels.")]
            public int shake;
            public bool sideways;
            public Buzz buzz;
            [Tooltip("A pattern of single pixels over the whole screen. Empty for no flash.")]
            public Sprite flash;
        }

        private struct Shown
        {
            public int Look;
            public Vector2 At;
            public HurledBody Body;
            public float Age;
            public int Bursts;
            public bool Begun;
        }

        private struct Bit
        {
            public Vector2 At;
            public Vector2 Velocity;
            public float Gravity;
            public float Life;
            public float Size;
            public Sprite Sprite;
        }

        private struct Pour
        {
            public Vector2 From;
            public float Age;
            public int Coins;
        }

        [SerializeField] private Look[] looks;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private WallLight wallLight;
        [SerializeField] private SpriteRenderer flash;
        [Tooltip("The coin beside the counter.")]
        [SerializeField] private RectTransform counter;

        [Header("Copied as needed")]
        [SerializeField] private SpriteRenderer effectPrefab;
        [SerializeField] private SpriteRenderer bitPrefab;
        [SerializeField] private SpriteRenderer coinPrefab;

        private readonly List<Shown> _shown = new();
        private readonly List<Pour> _pours = new();
        private readonly Bit[] _bits = new Bit[MostBits];
        private SpritePool _effects, _bitPool, _coins;
        private float _flashLeft;
        private float _shakeAge = 100f;
        private Vector2 _shake;

        /// <summary>Whole art pixels, in world units.</summary>
        public Vector2 CameraShift { get; private set; }
        public bool Flashing => _flashLeft > 0f;

        public int BitsFlying
        {
            get
            {
                int flying = 0;
                foreach (Bit bit in _bits)
                    if (bit.Life > 0f) flying++;
                return flying;
            }
        }

        private void Awake()
        {
            _effects = new SpritePool(effectPrefab);
            _bitPool = new SpritePool(bitPrefab);
            _coins = new SpritePool(coinPrefab);
        }

        public void Clear()
        {
            _shown.Clear();
            _pours.Clear();
            Array.Clear(_bits, 0, MostBits);
            _flashLeft = 0f;
            _shakeAge = 100f;
        }

        /// <param name="boss">The name of the boss that is there, or null.</param>
        public void Take(IReadOnlyList<Happening> happenings, string boss)
        {
            for (int i = 0; i < happenings.Count; i++)
            {
                Happening happening = happenings[i];
                for (int look = 0; look < looks.Length; look++)
                    if (looks[look].on == happening.What && (looks[look].boss == "" || looks[look].boss == boss))
                        _shown.Add(new Shown { Look = look, At = happening.At, Body = happening.Body, Age = -looks[look].delay });

                if (happening.What != RunEvent.BrazierLit) continue;
                wallLight.Dim(BrazierPause);
                if (happening.Count > 0) _pours.Add(new Pour { From = happening.At, Coins = Mathf.Min(happening.Count, MostCoins) });
            }
        }

        public void Draw(Vector2 hero, float blazeY)
        {
            float dt = Time.deltaTime;
            _effects.Begin();
            for (int i = _shown.Count - 1; i >= 0; i--)
            {
                Shown shown = _shown[i];
                if (DrawShown(ref shown, hero, blazeY, dt)) _shown[i] = shown;
                else _shown.RemoveAt(i);
            }
            _effects.End();
            DrawBits(dt);
            DrawPours(dt);
            StepShake(dt);
            _flashLeft -= dt;
            flash.enabled = Flashing;
            if (Flashing) flash.transform.position = PixelScreen.Snap(viewCamera.transform.position); // a hit throws the hero, and the camera follows
        }

        /// <returns>False when it is over.</returns>
        private bool DrawShown(ref Shown shown, Vector2 hero, float blazeY, float dt)
        {
            Look look = looks[shown.Look];
            Vector2 at = (look.followsHero ? hero : shown.Body?.Position ?? shown.At) + look.offset;
            if (look.onBlaze) at.y = blazeY + look.offset.y;
            if (shown.Age >= 0f)
            {
                if (!shown.Begun) Begin(look);
                shown.Begun = true;
                while (shown.Bursts < look.bursts.Length && shown.Age >= shown.Bursts * BurstEvery) Throw(look, look.bursts[shown.Bursts++], at);
                if (look.clip.frames.Length > 0 && shown.Age < look.clip.Length)
                {
                    SpriteRenderer drawing = _effects.Place(PixelScreen.Snap(at));
                    drawing.sprite = look.clip.Once(shown.Age);
                    drawing.sortingOrder = look.order;
                }
            }
            shown.Age += dt;
            bool drawn = look.clip.frames.Length > 0 && shown.Age < look.clip.Length;
            return !shown.Begun || drawn || shown.Bursts < look.bursts.Length;
        }

        private void Begin(in Look look)
        {
            if (look.shake > 0 && GameSettings.IsOn(GameSwitch.Shake))
            {
                _shake = (look.sideways ? Vector2.right : Vector2.up) * look.shake;
                _shakeAge = 0f;
            }
            if (look.buzz != Buzz.None && GameSettings.IsOn(GameSwitch.Vibration)) Vibration.Play(look.buzz);
            if (look.flash != null && !Flashing && GameSettings.IsOn(GameSwitch.Flashes)) Flash(look.flash);
        }

        private void Flash(Sprite pattern)
        {
            _flashLeft = FlashTime;
            float tall = viewCamera.orthographicSize * 2f, tile = pattern.bounds.size.x;
            flash.sprite = pattern;
            flash.size = new Vector2(Mathf.Ceil(tall * viewCamera.aspect / tile) + 1f, Mathf.Ceil(tall / tile) + 1f) * tile;
        }

        private void Throw(in Look look, int count, Vector2 from)
        {
            count = Mathf.Min(count, MostPerBurst);
            float turn = UnityEngine.Random.value;
            for (int i = 0, slot = 0; i < count; i++, slot++)
            {
                while (slot < MostBits && _bits[slot].Life > 0f) slot++;
                if (slot >= MostBits) return; // the pool is full: fewer bits, never more
                float angle = (i + turn) / count * (look.upward ? Mathf.PI : 2f * Mathf.PI);
                _bits[slot] = new Bit
                {
                    At = from,
                    Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (look.speed * UnityEngine.Random.Range(0.5f, 1f)),
                    Gravity = look.gravity,
                    Life = UnityEngine.Random.Range(0.3f, 0.6f),
                    Size = i % 2 == 0 ? 1f : 0.5f, // two pixels or one
                    Sprite = look.bits[i % look.bits.Length]
                };
            }
        }

        private void DrawBits(float dt)
        {
            _bitPool.Begin();
            for (int i = 0; i < MostBits; i++)
            {
                ref Bit bit = ref _bits[i];
                if (bit.Life <= 0f) continue;
                SpriteRenderer drawn = _bitPool.Place(PixelScreen.Snap(bit.At));
                drawn.sprite = bit.Sprite;
                drawn.transform.localScale = Vector3.one * bit.Size;
                bit.Life -= dt;
                bit.Velocity.y -= bit.Gravity * dt;
                bit.At += bit.Velocity * dt;
            }
            _bitPool.End();
        }

        /// <summary>From the brazier up into the counter, one after the other.</summary>
        private void DrawPours(float dt)
        {
            _coins.Begin();
            for (int i = _pours.Count - 1; i >= 0; i--)
            {
                Pour pour = _pours[i];
                Vector2 to = viewCamera.ScreenToWorldPoint(counter.TransformPoint(counter.rect.center));
                for (int coin = 0; coin < pour.Coins; coin++)
                {
                    float along = (pour.Age - BrazierPause - coin * CoinEvery) / CoinFlight;
                    if (along is < 0f or > 1f) continue;
                    Vector2 arc = Vector2.right * (Mathf.Sin(along * Mathf.PI) * CoinArc * (coin % 2 == 0 ? 1f : 0.4f));
                    _coins.Place(PixelScreen.Snap(Vector2.Lerp(pour.From, to, along * along) + arc));
                }
                pour.Age += dt;
                if (pour.Age > FirstCoinLands + pour.Coins * CoinEvery) _pours.RemoveAt(i);
                else _pours[i] = pour;
            }
            _coins.End();
        }

        private void StepShake(float dt)
        {
            int beat = (int)(_shakeAge * ShakeFps);
            CameraShift = beat < ShakePath.Length ? PixelScreen.Snap(_shake * ShakePath[beat] / PixelScreen.PixelsPerUnit) : Vector2.zero;
            _shakeAge += dt;
        }
    }
}
