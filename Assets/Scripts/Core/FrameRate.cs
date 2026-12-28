using UnityEngine;

namespace EmberHook
{
    internal static class FrameRate
    {
        // Phones default to 30 fps without this.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply() => Application.targetFrameRate = 60;
    }
}
