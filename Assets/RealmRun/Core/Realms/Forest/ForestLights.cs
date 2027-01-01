namespace RealmRun
{
    /// <summary>Moonlight through leaves, and wisps along the way. The further the gate, the less natural the wood.</summary>
    static class ForestLights
    {
        static readonly Lighting[] moods =
        {
            new Lighting // a clear night
            {
                Fill = new Tint(0.045f, 0.095f, 0.115f),
                Moon = new Tint(0.15f, 0.27f, 0.30f),
                Glow = new Tint(0.22f, 0.40f, 0.42f),
                Mist = new Tint(0.018f, 0.045f, 0.055f),
                Rift = new Tint(0.35f, 0.85f, 0.95f),
                Fire = new Tint(1.55f, 2.3f, 1.05f),
                Ember = new Tint(0.55f, 1.25f, 0.45f),
                Flame = new Tint(0.85f, 1.55f, 0.55f, 0.92f),
                Air = new Tint(0.45f, 1, 0.35f),
                Wet = 0.3f,
            },
            new Lighting // the last light of an autumn that never ends
            {
                Fill = new Tint(0.095f, 0.070f, 0.120f),
                Moon = new Tint(0.26f, 0.19f, 0.22f),
                Glow = new Tint(0.60f, 0.34f, 0.16f),
                Mist = new Tint(0.050f, 0.030f, 0.045f),
                Rift = new Tint(0.55f, 0.70f, 1.20f),
                Fire = new Tint(2.5f, 1.6f, 0.5f),
                Ember = new Tint(1.6f, 0.75f, 0.15f),
                Flame = new Tint(1.5f, 0.95f, 0.35f, 0.92f),
                Wet = 0.3f,
            },
            new Lighting // nothing here grows by the sun
            {
                Fill = new Tint(0.075f, 0.045f, 0.145f),
                Moon = new Tint(0.19f, 0.13f, 0.34f),
                Glow = new Tint(0.45f, 0.18f, 0.55f),
                Mist = new Tint(0.040f, 0.016f, 0.075f),
                Rift = new Tint(0.20f, 1.15f, 1.25f),
                Fire = new Tint(0.55f, 2.2f, 2.3f),
                Ember = new Tint(0.05f, 1.05f, 1.25f),
                Flame = new Tint(0.50f, 1.40f, 1.45f, 0.92f),
                Air = new Tint(0.16f, 0.80f, 0.85f),
                Wet = 0.4f,
            },
        };

        public static Lighting Behind(int tier) => moods[tier * moods.Length / Tuning.Gates.Length];
    }
}
