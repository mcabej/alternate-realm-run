namespace RealmRun
{
    /// <summary>How the road through the stone hall goes at the easiest gate.</summary>
    static class StoneRhythm
    {
        const double H = Tuning.HalfWidth;

        static readonly Piece[] opening = new[]
        {
            new Piece(
                "firstCrowd",
                1,
                22,
                p =>
                {
                    p.File(1, 3.4, 0, 0.5, 1.2, 1.9, 1.2, 0.4);
                }
            ),
            new Piece(
                "firstLeap",
                1,
                28,
                p =>
                {
                    p.Pit(7, -H, H, 6);
                    p.File(18, 3, 0, 0.8, 1.6);
                }
            ),
            new Piece(
                "firstBars",
                1,
                52,
                p =>
                {
                    p.File(2, 3, 0, 0.5);
                    p.Low(8, -H, 1.6);
                    p.File(13, 3.4, 0.9, 0.5, 0, -0.5, -0.9, -0.4);
                    p.High(43, -H, H);
                    p.Rank(48, -0.7, 0.7);
                }
            ),
        };

        public static readonly Rhythm Road = new Rhythm
        {
            Notice = 0.25,
            Opening = opening,
            Traps = TrapLessons.All,
            Ways = WayLessons.All,
            Mows = MowPieces.All,
            Duel = PackPieces.Challenger,
            Ends = PackPieces.Ends,
        };
    }
}
