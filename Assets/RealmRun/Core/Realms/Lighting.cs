namespace RealmRun
{
    /// <summary>
    /// The colours a place is lit in. The order of what you see first is the point of it: what can hurt you, then people, then the way
    /// ahead, and the place itself last.
    /// </summary>
    public sealed class Lighting
    {
        public Tint Fill,
            Moon,
            Glow,
            Mist,
            Rift,
            Aura = new Tint(0.16f, 0.30f, 0.42f),
            Wrath = new Tint(0.40f, 0.07f, 0.16f); // Wrath: what the far glow turns to when the king goes wild
        public Tint Fire = new Tint(2.5f, 1.55f, 0.24f),
            Ember = new Tint(1.9f, 0.86f, 0.02f); // torchlight up close, and where it runs out

        /// <summary>The flame itself: its own orange, unless the place burns something else. And the air round it.</summary>
        public Tint Flame,
            Air = new Tint(1, 0.50f, 0.16f);
    }
}
