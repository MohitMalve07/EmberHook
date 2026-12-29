using UnityEngine;

namespace EmberHook
{
    /// <summary>Plays the short sounds on a fixed number of voices. When all are busy, the least important one gives way.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        private const int Voices = 16;

        private struct Voice
        {
            public AudioSource Source;
            public SoundId Id;
            public int Rank;
            public int Frame;
        }

        [SerializeField] private SoundSet set;
        [SerializeField] private MusicPlayer music;

        private readonly Voice[] _voices = new Voice[Voices];
        private bool _held;

        /// <summary>Voices in use, for tests.</summary>
        public int Playing
        {
            get
            {
                int playing = 0;
                foreach (Voice voice in _voices)
                    if (voice.Source.isPlaying) playing++;
                return playing;
            }
        }

        private void Awake()
        {
            for (int i = 0; i < Voices; i++) _voices[i].Source = NewSource(gameObject);
        }

        public static AudioSource NewSource(GameObject on)
        {
            var source = on.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        public void Play(SoundId id, float pitch = 1f, float delay = 0f)
        {
            SoundSet.Sound sound = set.sounds[(int)id];
            int chosen = Choose(id, sound, out int playing);
            if (chosen < 0) return;

            ref Voice voice = ref _voices[chosen];
            voice.Id = id;
            voice.Rank = sound.rank;
            voice.Frame = Time.frameCount;
            voice.Source.Stop();
            voice.Source.clip = sound.clip;
            voice.Source.priority = 255 - sound.rank; // Unity counts the other way: 0 matters most
            voice.Source.volume = sound.loudness * SoundRules.Softened(playing);
            voice.Source.pitch = pitch * (1f + Random.Range(-sound.randomPitch, sound.randomPitch));
            voice.Source.PlayDelayed(delay);
            if (sound.duck > 0f) music.Duck(sound.duck);
        }

        /// <returns>The voice to use, or -1 when this sound has to stay silent.</returns>
        private int Choose(SoundId id, in SoundSet.Sound sound, out int playing)
        {
            int free = -1, oldestSame = -1, weakest = -1, same = 0;
            playing = 0;
            for (int i = 0; i < Voices; i++)
            {
                Voice voice = _voices[i];
                if (!voice.Source.isPlaying && !(_held && voice.Source.time > 0f)) // a held one goes on after the pause
                {
                    if (free < 0) free = i;
                    continue;
                }
                playing++;
                if (voice.Id == id)
                {
                    if (voice.Frame == Time.frameCount) return -1; // twice in one frame is only louder
                    same++;
                    if (oldestSame < 0 || voice.Frame < _voices[oldestSame].Frame) oldestSame = i;
                }
                if (voice.Rank > sound.rank) continue;
                if (weakest < 0 || voice.Rank < _voices[weakest].Rank || voice.Rank == _voices[weakest].Rank && voice.Frame < _voices[weakest].Frame) weakest = i;
            }
            return same >= sound.most ? oldestSame : free >= 0 ? free : weakest;
        }

        /// <summary>A pause: everything stops where it is and goes on later.</summary>
        public void Hold(bool held)
        {
            if (held == _held) return;
            _held = held;
            foreach (Voice voice in _voices)
            {
                if (held) voice.Source.Pause();
                else voice.Source.UnPause();
            }
        }

        public void StopAll()
        {
            Hold(false);
            foreach (Voice voice in _voices) voice.Source.Stop();
        }
    }
}
