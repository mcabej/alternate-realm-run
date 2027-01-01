namespace RealmRun
{
    /// <summary>Each hall has the colour its gate has on the menu (GateRoom.ranks). The dark hides who is coming, and never that somebody is.</summary>
    static class StoneLights
    {
        public static readonly Lighting[] ByTier =
        {
            new Lighting // D: a cold, wet hall. Only the torches are warm
            {
                Fill = new Tint(0.05f, 0.085f, 0.165f),
                Moon = new Tint(0.115f, 0.19f, 0.33f),
                Glow = new Tint(0.17f, 0.26f, 0.38f),
                Mist = new Tint(0.022f, 0.033f, 0.072f),
                Rift = new Tint(0.45f, 0.62f, 1.25f),
            },
            new Lighting // C: something rots down here
            {
                Fill = new Tint(0.022f, 0.092f, 0.110f),
                Moon = new Tint(0.045f, 0.205f, 0.225f),
                Glow = new Tint(0.07f, 0.38f, 0.31f),
                Mist = new Tint(0.010f, 0.046f, 0.052f),
                Rift = new Tint(0.35f, 1.20f, 0.45f),
                Ember = new Tint(1.75f, 0.62f, 0.10f),
            },
            new Lighting // B: frozen through, and even the fire is cold
            {
                Fill = new Tint(0.040f, 0.060f, 0.150f),
                Moon = new Tint(0.085f, 0.130f, 0.29f),
                Glow = new Tint(0.10f, 0.22f, 0.58f),
                Mist = new Tint(0.012f, 0.022f, 0.090f),
                Rift = new Tint(0.35f, 0.95f, 1.40f),
                Fire = new Tint(1.45f, 1.95f, 2.5f),
                Ember = new Tint(0.42f, 0.80f, 1.55f),
                Flame = new Tint(0.55f, 1.05f, 1.6f, 0.92f),
                Air = new Tint(0.22f, 0.55f, 1),
            },
            new Lighting // A: the shadow folk's own colour
            {
                Fill = new Tint(0.085f, 0.050f, 0.175f),
                Moon = new Tint(0.185f, 0.115f, 0.36f),
                Glow = new Tint(0.34f, 0.17f, 0.58f),
                Mist = new Tint(0.042f, 0.020f, 0.090f),
                Rift = new Tint(0.85f, 0.40f, 1.45f),
            },
            new Lighting // S: a red gate. Red is what hurts, so the stone stays grey under white fire, and only the far end and the pits are red
            {
                Fill = new Tint(0.070f, 0.070f, 0.085f),
                Moon = new Tint(0.165f, 0.165f, 0.20f),
                Glow = new Tint(0.38f, 0.050f, 0.045f),
                Mist = new Tint(0.050f, 0.010f, 0.016f),
                Rift = new Tint(1.40f, 0.42f, 0.12f),
                Fire = new Tint(1.9f, 1.75f, 1.5f),
                Ember = new Tint(1.0f, 0.92f, 0.86f),
                Flame = new Tint(1.45f, 1.35f, 1.20f, 0.92f),
                Air = new Tint(0.75f, 0.68f, 0.60f),
                Wrath = new Tint(0.80f, 0.17f, 0.05f),
            },
            new Lighting // Legendary: a dead king's gold
            {
                Fill = new Tint(0.050f, 0.046f, 0.105f),
                Moon = new Tint(0.115f, 0.105f, 0.20f),
                Glow = new Tint(0.62f, 0.40f, 0.12f),
                Mist = new Tint(0.040f, 0.027f, 0.030f),
                Rift = new Tint(1.35f, 0.85f, 0.18f),
                Fire = new Tint(2.8f, 2.05f, 0.95f),
                Ember = new Tint(1.75f, 0.98f, 0.34f),
            },
            new Lighting // Mythical: nothing here is of this world
            {
                Fill = new Tint(0.115f, 0.040f, 0.140f),
                Moon = new Tint(0.25f, 0.085f, 0.28f),
                Glow = new Tint(0.58f, 0.15f, 0.47f),
                Mist = new Tint(0.060f, 0.014f, 0.075f),
                Rift = new Tint(0.20f, 1.15f, 1.25f),
                Fire = new Tint(0.55f, 2.2f, 2.3f),
                Ember = new Tint(0.04f, 1.05f, 1.25f),
                Flame = new Tint(0.50f, 1.40f, 1.45f, 0.92f),
                Air = new Tint(0.16f, 0.80f, 0.85f),
            },
        };
    }
}
