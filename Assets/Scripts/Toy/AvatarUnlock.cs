using System;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace EmberHook
{
    /// <summary>
    /// Shows him a new avatar the way the Art Bible wants a reward: build, pause, burst.
    /// The figure stands there cold, shakes three times with rising notes, and then his lamp catches.
    /// </summary>
    public sealed class AvatarUnlock : MonoBehaviour
    {
        private const float KnockEvery = 0.22f;
        private const int Knocks = 3;
        private const float ShakeTime = 0.1f;
        private const float BurstAt = 1f;     // the last knock and then a short silence
        private const float FlashTime = 1f / 14f;
        private const float ButtonsAt = 1.4f; // a panic tap must not skip it
        private const float RayFps = 4f;
        private const float BitSpeed = 110f;
        private const float BitFall = 170f;
        private const float BitLife = 0.8f;

        [SerializeField] private HeroLooks heroes;
        [SerializeField] private SoundPlayer sounds;
        [SerializeField] private HeroPortrait portrait;
        [SerializeField] private Image stage;
        [SerializeField] private Sprite lit;
        [SerializeField] private Sprite dark;
        [SerializeField] private Image rays;
        [SerializeField] private Sprite[] rayFrames;
        [SerializeField] private Image flash;
        [SerializeField] private RectTransform[] bits;
        [Tooltip("What shows only after the burst.")]
        [SerializeField] private GameObject words;
        [SerializeField] private Text nameText;
        [SerializeField] private Text lineText;
        [SerializeField] private GameObject buttons;
        [SerializeField] private Button wearButton;
        [SerializeField] private Button laterButton;

        private readonly Vector2[] _speeds = new Vector2[32];
        private AvatarKind _kind;
        private Vector2 _home;
        private float _age = float.MaxValue;

        /// <summary>He saw it. True when he puts it on at once.</summary>
        public event Action<bool> Closed;

        /// <summary>The show is over and his choice counts.</summary>
        private bool Ready => buttons.activeSelf;

        private void Awake()
        {
            _home = ((RectTransform)portrait.transform).anchoredPosition;
            wearButton.onClick.AddListener(() => Close(true));
            laterButton.onClick.AddListener(() => Close(false));
        }

        public void Begin(AvatarKind kind)
        {
            _kind = kind;
            _age = 0f;
            nameText.text = AvatarWords.Name(kind);
            lineText.text = AvatarWords.Line(kind);
            stage.sprite = dark;
            portrait.Show(heroes.looks[(int)kind], true);
            words.SetActive(false);
            buttons.SetActive(false);
            rays.enabled = flash.enabled = false;
            foreach (RectTransform bit in bits) bit.gameObject.SetActive(false);
        }

        public void Close(bool wear)
        {
            if (!Ready) return;
            _age = float.MaxValue;
            Closed?.Invoke(wear);
        }

        private void Update()
        {
            if (_age == float.MaxValue) return;
            float before = _age;
            _age += Mathf.Min(Time.unscaledDeltaTime, 0.1f); // a slow frame while it opens must not swallow a knock

            float shake = 0f;
            for (int knock = 0; knock < Knocks; knock++)
            {
                float at = (knock + 1) * KnockEvery;
                if (before < at && _age >= at)
                {
                    sounds.Play(SoundId.HookHit, SoundRules.HookPitch(knock * 2 + 1));
                    Buzzes(Buzz.Light);
                }
                if (_age >= at && _age < at + ShakeTime) shake = (int)((_age - at) * 60f) % 4 < 2 ? 1f : -1f;
            }
            ((RectTransform)portrait.transform).anchoredPosition = _home + new Vector2(shake, 0f);

            if (before < BurstAt && _age >= BurstAt) Burst();
            if (_age < BurstAt) return;
            float since = _age - BurstAt;
            flash.enabled = since < FlashTime && GameSettings.IsOn(GameSwitch.Flashes);
            rays.sprite = rayFrames[(int)(since * RayFps) % rayFrames.Length];
            for (int i = 0; i < bits.Length; i++)
            {
                bits[i].gameObject.SetActive(since < BitLife * (0.6f + 0.4f * i / bits.Length));
                Vector2 at = _home + _speeds[i] * since + new Vector2(0f, -BitFall * since * since / 2f);
                bits[i].anchoredPosition = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));
            }
            if (_age >= ButtonsAt && !Ready) buttons.SetActive(true);
        }

        private void Burst()
        {
            sounds.Play(SoundId.Brazier);
            sounds.Play(SoundId.CoinRun, 1f, 0.15f);
            Buzzes(Buzz.Medium);
            stage.sprite = lit;
            portrait.Show(heroes.looks[(int)_kind], false);
            rays.enabled = true;
            words.SetActive(true);
            for (int i = 0; i < bits.Length; i++)
            {
                float angle = (i + Random.value) / bits.Length * 2f * Mathf.PI;
                _speeds[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) + 0.4f) * (BitSpeed * Random.Range(0.5f, 1f));
            }
        }

        private static void Buzzes(Buzz buzz)
        {
            if (GameSettings.IsOn(GameSwitch.Vibration)) Vibration.Play(buzz);
        }
    }
}
