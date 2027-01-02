namespace RealmRun
{
    /// <summary>The seconds that pass in one frame.</summary>
    readonly struct FrameTime
    {
        /// <summary>By the clock on the wall.</summary>
        public readonly double Real;

        /// <summary>At the pace the game is going.</summary>
        public readonly double Beat;

        /// <summary>The same, but nothing while a blow lands and everyone holds still.</summary>
        public readonly double Tick;

        public FrameTime(double real, double pace, bool still)
        {
            Real = real;
            Beat = real * pace;
            Tick = still ? 0 : Beat;
        }
    }
}
