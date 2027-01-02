namespace RealmRun
{
    /// <summary>A real fighter on the run, from one frame to the next.</summary>
    sealed class DuelStance : Walker
    {
        // Clash: seconds since your blades met, or -1. Settling: seconds until he is drawn just where the rules have him again. X, Ahead: where he is drawn, across the hall and in front of you. Up: how high
        public double Winding,
            Clash = -1,
            Settling,
            X,
            Ahead,
            Up;

        // Beaten, Bounced: last frame's, to see when it starts. Caught: he stopped your cut, instead of you his
        public bool Beaten,
            Bounced,
            Rang,
            Clean,
            Caught;
    }
}
