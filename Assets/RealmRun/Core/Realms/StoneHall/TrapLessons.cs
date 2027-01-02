namespace RealmRun
{
    /// <summary>What the hall itself does to you. The crowd stands along the way that is safe.</summary>
    static class TrapLessons
    {
        const double H = Tuning.HalfWidth;

        public static readonly Lesson[] All = new[]
        {
            new Lesson(
                new Piece(
                    "oneSpikeBed",
                    1,
                    26,
                    p =>
                    {
                        p.File(3, 3.2, 0, 0.6);
                        p.Spikes(10, -H, 1.6, 1.6);
                        p.Rank(16, -0.7, 0.7);
                        p.Rank(21, -0.9, 0.9);
                    }
                ),
                new Piece(
                    "spikeRoad",
                    1,
                    42,
                    p =>
                    {
                        p.File(1, 3.2, 0, 0.6);
                        p.Spikes(8, -H, 1.9, 2);
                        p.File(14, 3.4, 0.6, 1.2, 1.8);
                        p.Spikes(29, -H, 0.4, 5);
                        p.File(26, 3.4, 2.1, 2.1, 2.1, 1.4);
                    }
                ),
                Spikes.Tip
            ),
            new Lesson(
                new Piece(
                    "oneBoulder",
                    1,
                    30,
                    p =>
                    {
                        p.Boulder(2, -0.9, 27);
                        p.File(6, 3.4, 1.6, 2.1, 2.5, 2.1, 1.7, 2.1);
                    }
                ),
                new Piece(
                    "boulderAfterBoulder",
                    1,
                    52,
                    p =>
                    {
                        p.Boulder(2, -1.9, 24);
                        p.File(5, 3.4, 1, 1.6, 2, 1.4);
                        p.Boulder(25, 1.9, 24);
                        p.File(28, 3.4, -1, -1.6, -2, -1.6, -1, -0.4);
                    }
                ),
                Boulder.Tip
            ),
            new Lesson(
                new Piece(
                    "oneBall",
                    1,
                    24,
                    p =>
                    {
                        p.Ball(8);
                        p.Rank(13, -1.9, 1.9);
                        p.Rank(17, -1, 1);
                        p.Rank(21, 0);
                    }
                ),
                new Piece(
                    "ballAfterBall",
                    1,
                    56,
                    p =>
                    {
                        p.Ball(7);
                        p.Rank(13, -0.8, 0.8);
                        p.Rusher(17, 0);
                        p.Ball(26);
                        p.Rank(32, -0.8, 0.8);
                        p.Rusher(36, 0);
                        p.Ball(45);
                        p.Rank(51, -0.8, 0.8);
                    }
                ),
                WreckingBall.Tip
            ),
            new Lesson(
                new Piece(
                    "oneRam",
                    1,
                    26,
                    p =>
                    {
                        p.Ram(11, -1);
                        p.File(3, 3.4, 1, 1.8, 2.1, 2.1, 1.7, 0.8);
                    }
                ),
                new Piece(
                    "ramAfterRam",
                    1,
                    44,
                    p =>
                    {
                        p.Ram(9, 1);
                        p.File(3, 3.4, -1, -1.9, -2.1, -1.5);
                        p.Ram(29, -1);
                        p.File(20, 3.4, 0, 1.3, 2.1, 2.1, 1.4);
                    }
                ),
                Ram.Tip
            ),
        };
    }
}
