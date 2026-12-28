using UnityEditor;

namespace EmberHook.Tests
{
    internal static class TestTuning
    {
        /// <summary>The same numbers the game plays with.</summary>
        public static ClimbTuning Load() => AssetDatabase.LoadAssetAtPath<ClimbTuning>("Assets/Data/ClimbTuning.asset");
    }
}
