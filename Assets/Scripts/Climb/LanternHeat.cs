namespace EmberHook
{
    public enum Heat { Cold, Warm, Bright, White }

    public static class LanternHeat
    {
        public static Heat At(int chain) =>
            chain >= 10 ? Heat.White : chain >= 6 ? Heat.Bright : chain >= 3 ? Heat.Warm : Heat.Cold;

        /// <returns>The shortest chain of one level lower.</returns>
        public static int Cooled(int chain) => At(chain) switch { Heat.White => 6, Heat.Bright => 3, _ => 0 };
    }
}
