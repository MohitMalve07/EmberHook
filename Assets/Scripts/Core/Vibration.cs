#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace EmberHook
{
    /// <summary>In the order of the Art Bible: a strike, a brazier, an injury.</summary>
    public enum Buzz { None, Light, Medium, Heavy }

    /// <summary>Short vibrations on Android. Silent everywhere else.</summary>
    public static class Vibration
    {
        public static int Milliseconds(Buzz buzz) => buzz switch { Buzz.Light => 14, Buzz.Medium => 26, Buzz.Heavy => 48, _ => 0 };

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static AndroidJavaClass _effects;

        // Hell Fall's strengths, from 1 to 255.
        private static int Strength(Buzz buzz) => buzz switch { Buzz.Light => 70, Buzz.Medium => 145, _ => 220 };

        public static void Play(Buzz buzz)
        {
            if (buzz == Buzz.None) return;
            if (_vibrator == null)
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                _effects = new AndroidJavaClass("android.os.VibrationEffect"); // Android 8, the oldest we support
            }
            using var effect = _effects.CallStatic<AndroidJavaObject>("createOneShot", (long)Milliseconds(buzz), Strength(buzz));
            _vibrator.Call("vibrate", effect);
        }

        /// <summary>Never called. Unity adds the VIBRATE permission to the app only when it finds this call in the code.</summary>
        [UnityEngine.Scripting.Preserve]
        private static void AskForPermission() => Handheld.Vibrate();
#else
        public static void Play(Buzz buzz) { }
#endif
    }
}
