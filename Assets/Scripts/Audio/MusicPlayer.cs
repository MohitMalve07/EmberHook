using System;
using UnityEngine;

namespace EmberHook
{
    public enum Song { Menu, Floor, Boss }

    /// <summary>
    /// The songs. Each floor has four layers that start on the same sample and never stop while he is on it.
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

        private sealed class Track
        {
            public AudioSource Source;
            public float Level;
        }

        [SerializeField] private SoundSet set;

        private Track _menu;
        private Track[] _bosses;
        private Track[][] _floors;
        private float _duckLeft;
        private float _loud = 1f;

        /// <summary>Nothing until the first song starts.</summary>
        public Song? Playing { get; private set; }
        /// <summary>The floor of the song, in the order of the SoundSet.</summary>
        public int Floor { get; private set; }
        public Heat Heat { get; set; }
        /// <summary>A pause or a result keeps the music in the background.</summary>
        public bool Quiet { get; set; }

        private void Awake()
        {
            _menu = NewTrack(set.menu);
            _bosses = Array.ConvertAll(set.floors, f => NewTrack(f.boss));
            _floors = Array.ConvertAll(set.floors, f => Array.ConvertAll(f.layers, NewTrack));
        }

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += PlayAgain;

        private void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= PlayAgain;

        /// <summary>A headset that comes or goes can stop every source, and Unity starts none of them again.</summary>
        private void PlayAgain(bool deviceChanged)
        {
            Song? before = Playing;
            if (before == Song.Menu) PlayMenu();
            else if (before != null) PlayFloor(Floor);
            if (before == Song.Boss) PlayBoss();
        }

        private Track NewTrack(AudioClip clip)
        {
            AudioSource source = SoundPlayer.NewSource(gameObject);
            source.clip = clip;
            source.loop = true;
            source.priority = 0;
            source.volume = 0f;
            return new Track { Source = source };
        }

        /// <summary>From its first bar, like the other two. The song before it fades out.</summary>
        public void PlayMenu()
        {
            Playing = Song.Menu;
            _menu.Source.Play();
        }

        public void PlayFloor(int floor)
        {
            Playing = Song.Floor;
            Floor = floor;
            double start = AudioSettings.dspTime + StartDelay;
            foreach (Track layer in _floors[floor])
            {
                layer.Source.Stop();
                layer.Source.PlayScheduled(start);
            }
        }

        /// <summary>The boss of the floor he is on.</summary>
        public void PlayBoss()
        {
            Playing = Song.Boss;
            _bosses[Floor].Source.Play();
        }

        /// <summary>After the boss: the floor's song never stopped, so it only gets louder again.</summary>
        public void BackToFloor() => Playing = Song.Floor;

        public void Duck(float seconds) => _duckLeft = Mathf.Max(_duckLeft, seconds);

        /// <summary>How loud a layer of this floor's song is, from 0 to 1, before ducking.</summary>
        public float LayerLevel(Heat layer) => _floors[Floor][(int)layer].Level;

        /// <summary>Where a layer is, in samples.</summary>
        public int LayerPosition(Heat layer) => _floors[Floor][(int)layer].Source.timeSamples;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _duckLeft -= dt;
            bool ducked = Quiet || _duckLeft > 0f;
            _loud = Mathf.MoveTowards(_loud, ducked ? DuckedTo : 1f, dt / (ducked ? DuckTime : BackTime));

            Step(_menu, Playing == Song.Menu, false, dt);
            for (int f = 0; f < _floors.Length; f++)
            {
                Step(_bosses[f], Playing == Song.Boss && f == Floor, false, dt);
                bool here = f == Floor && Playing != Song.Menu;
                for (int i = 0; i < _floors[f].Length; i++) Step(_floors[f][i], here && Playing == Song.Floor && i <= (int)Heat, here, dt);
            }
        }

        /// <param name="runs">It goes on in silence, so it cannot fall behind the other layers.</param>
        private void Step(Track track, bool heard, bool runs, float dt)
        {
            track.Level = Mathf.MoveTowards(track.Level, heard ? 1f : 0f, dt / (heard ? RiseTime : FallTime));
            track.Source.volume = Mathf.Max(Whisper, track.Level * _loud * Loudness);
            if (track.Level <= 0f && !runs && !heard && track.Source.isPlaying) track.Source.Stop();
        }
    }
}
