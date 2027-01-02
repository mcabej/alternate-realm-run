namespace RealmRun
{
    /// <summary>How somebody you beat goes down and is gone.</summary>
    sealed class Downfall
    {
        public Clip Clip;
        public double From, // seconds into the clip
            Pace = 1,
            Ease;
        public double Drift, // how fast he is thrown back, off his feet, and to the side the blade went
            Up,
            Aside;
        public double Lands, // seconds until he lies flat, once he is no longer in the air, until he crumbles into light, and how long that takes
            Stays,
            Fades;
        public bool Heavy; // the hall feels it

        /// <summary>Knocked flat on his back.</summary>
        public static readonly Downfall Flat = new Downfall
        {
            Clip = Clips.Fall,
            From = 0.1,
            Pace = 1.25,
            Ease = 0.08,
            Drift = 4.5,
            Lands = 0.42,
            Stays = 0.75,
            Fades = 0.6,
        };

        /// <summary>The same, but the blow takes him off his feet.</summary>
        public static readonly Downfall Flung = new Downfall
        {
            Clip = Clips.Fall,
            From = 0.1,
            Pace = 1.25,
            Ease = 0.08,
            Drift = 8,
            Up = 2.8,
            Aside = 4.5,
            Lands = 0.1,
            Stays = 0.75,
            Fades = 0.6,
        };
    }
}
