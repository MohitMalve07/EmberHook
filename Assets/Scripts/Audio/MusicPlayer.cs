using System;
using UnityEngine;

namespace EmberHook
{
    public enum Song { Menu, Kitchens, Boss }

    /// <summary>
    /// The songs. The Kitchens have four layers that start on the same sample and never stop during a climb.
    /// Heat only changes how loud each one is, so they cannot drift apart.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        private const float Loudness = 0.6f;
        private const float DuckedTo = 0.35f;
        private const float DuckTime = 0.1f;
        private const float BackTime = 0.6f;
        private const float RiseTime = 0.35f;
        private const float FallTime = 0.8f;
        private const double StartDelay = 0.1; // all four must be ready before the first one sounds
        private const float Whisper = 0.0001f; // Unity may park a silent source, and a parked layer could come back late

        [SerializeField] private SoundSet set;

        private readonly float[] _levels = new float[6];
        private AudioSource _menu, _boss;
        private AudioSource[] _layers;
        private float _duckLeft;
        private float _loud = 1f;

        /// <summary>Nothing until the first song starts.</summary>
        public Song? Playing { get; private set; }
        public Heat Heat { get; set; }
        /// <summary>A pause or a result keeps the music in the background.</summary>
        public bool Quiet { get; set; }

        private void Awake()
        {
            _menu = Track(set.menu);
            _boss = Track(set.boss);
            _layers = Array.ConvertAll(set.kitchens, Track);
        }

        private AudioSource Track(AudioClip clip)
        {
            AudioSource source = SoundPlayer.NewSource(gameObject);
            source.clip = clip;
            source.loop = true;
            source.priority = 0;
            source.volume = 0f;
            return source;
        }

        /// <summary>From its first bar. The song before it fades out.</summary>
        public void Play(Song song)
        {
            Playing = song;
            if (song == Song.Menu) _menu.Play();
            else if (song == Song.Boss) _boss.Play();
            else
            {
                double start = AudioSettings.dspTime + StartDelay;
                foreach (AudioSource layer in _layers)
                {
                    layer.Stop();
                    layer.PlayScheduled(start);
                }
            }
        }

        /// <summary>After the boss: the Kitchens never stopped, so they only get louder again.</summary>
        public void BackToKitchens() => Playing = Song.Kitchens;

        public void Duck(float seconds) => _duckLeft = Mathf.Max(_duckLeft, seconds);

        /// <summary>How loud a layer is, from 0 to 1, before ducking.</summary>
        public float LayerLevel(Heat layer) => _levels[2 + (int)layer];

        /// <summary>Where a layer is, in samples.</summary>
        public int LayerPosition(Heat layer) => _layers[(int)layer].timeSamples;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _duckLeft -= dt;
            bool ducked = Quiet || _duckLeft > 0f;
            _loud = Mathf.MoveTowards(_loud, ducked ? DuckedTo : 1f, dt / (ducked ? DuckTime : BackTime));

            Step(_menu, 0, Playing == Song.Menu, dt);
            Step(_boss, 1, Playing == Song.Boss, dt);
            for (int i = 0; i < _layers.Length; i++) Step(_layers[i], 2 + i, Playing == Song.Kitchens && i <= (int)Heat, dt);
        }

        private void Step(AudioSource source, int index, bool heard, float dt)
        {
            _levels[index] = Mathf.MoveTowards(_levels[index], heard ? 1f : 0f, dt / (heard ? RiseTime : FallTime));
            source.volume = Mathf.Max(Whisper, _levels[index] * _loud * Loudness);
            bool layer = index >= 2;
            if (_levels[index] <= 0f && source.isPlaying && (!layer || Playing == Song.Menu)) source.Stop();
        }
    }
}
