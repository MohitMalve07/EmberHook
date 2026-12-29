using UnityEngine;

namespace EmberHook
{
    /// <summary>
    /// From Hell Fall. Sits beside the AudioListener and keeps the whole mix below the point where it would distort.
    /// Quiet audio passes through untouched.
    /// </summary>
    public sealed class MasterLimiter : MonoBehaviour
    {
        public const float Ceiling = 0.89f; // about -1 dB
        private const float ReleaseTime = 0.1f;

        private float _gain = 1f;
        private float _release = 1f / (48000f * ReleaseTime);

        private void Awake() => _release = 1f / (AudioSettings.outputSampleRate * ReleaseTime);

        // Runs on the audio thread: no allocations and no Unity calls in here.
        private void OnAudioFilterRead(float[] data, int channels) => Process(data, channels);

        /// <summary>All channels share one gain, so the stereo picture holds still.</summary>
        public void Process(float[] data, int channels)
        {
            for (int i = 0; i + channels <= data.Length; i += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++) peak = Mathf.Max(peak, Mathf.Abs(data[i + c]));
                _gain += (1f - _gain) * _release;
                if (peak * _gain > Ceiling) _gain = Ceiling / peak;
                for (int c = 0; c < channels; c++) data[i + c] *= _gain;
            }
        }
    }
}
