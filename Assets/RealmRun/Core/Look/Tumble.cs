namespace RealmRun
{
    /// <summary>The fall of somebody cut on the run.</summary>
    sealed class Tumble
    {
        public readonly Clip Clip;
        readonly double from,
            pace;

        /// <summary>from: where in the clip he is when he is hit. pace: how fast it goes on from there.</summary>
        public Tumble(Clip clip, double from, double pace)
        {
            Clip = clip;
            this.from = from;
            this.pace = pace;
        }

        /// <summary>Where in the clip he is, so many seconds after he was hit.</summary>
        public double After(double seconds) => from + seconds * pace;
    }
}
