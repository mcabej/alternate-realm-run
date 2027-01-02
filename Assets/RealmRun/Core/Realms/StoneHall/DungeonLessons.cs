namespace RealmRun
{
    /// <summary>More of what the hall itself does to you: darts, a gate that comes down, fire and floors that fall away. The crowd stands along the way that is safe.</summary>
    static class DungeonLessons
    {
        const double H = Tuning.HalfWidth;

        public static readonly Lesson[] All = new[]
        {
            new Lesson(
                new Piece(
                    "oneDartWall",
                    1,
                    28,
                    p =>
                    {
                        p.File(2, 3.4, 0.6, 0);
                        p.Darts(13, 1, high: false);
                        p.Rank(19, -0.8, 0.8);
                        p.Rank(24, -0.7, 0.7);
                    }
                ),
                new Piece(
                    "lowThenHigh",
                    1,
                    52,
                    p =>
                    {
                        p.File(1, 3.4, -0.6, 0);
                        p.Darts(11, -1, high: false);
                        p.Rank(17, -0.8, 0.8);
                        p.File(21, 3.4, 0.6, 0);
                        p.Darts(37, 1, high: true);
                        p.Rank(43, -0.8, 0.8);
                        p.Rank(48, -0.7, 0.7);
                    }
                ),
                Darts.LowTip
            ),
            new Lesson(
                new Piece(
                    "oneGate",
                    1,
                    30,
                    p =>
                    {
                        p.File(2, 3.4, -0.6, 0);
                        p.Gate(16);
                        p.Rank(21, -0.8, 0.8);
                        p.Rank(26, -0.7, 0.7);
                    }
                ),
                new Piece(
                    "gateAfterGate",
                    1,
                    56,
                    p =>
                    {
                        p.File(1, 3.4, 0.6, 0);
                        p.Gate(15);
                        p.Rank(20, -0.8, 0.8);
                        p.File(24, 3.4, 0.6, 0, -0.6);
                        p.Gate(43);
                        p.Rank(48, -0.8, 0.8);
                        p.Rank(53, -0.7, 0.7);
                    }
                ),
                Portcullis.Tip
            ),
            new Lesson(
                new Piece(
                    "oneFire",
                    1,
                    28,
                    p =>
                    {
                        p.File(2, 3.4, 0.4, 0);
                        p.Fire(13, 0);
                        p.File(16, 3.4, 0, 0.5, 0, -0.5);
                    }
                ),
                new Piece(
                    "fireAfterFire",
                    1,
                    52,
                    p =>
                    {
                        p.File(2, 3.4, -0.8, -1.7);
                        p.Fire(13, -2.1);
                        p.File(16, 3.4, -2, -1.4, 0, 1.4, 2);
                        p.Fire(36, 2.1);
                        p.File(39, 3.4, 2, 1.4, 0.6, 0);
                    }
                ),
                FireJets.Tip
            ),
            new Lesson(
                new Piece(
                    "oneWeakFloor",
                    1,
                    32,
                    p =>
                    {
                        p.File(1, 3.4, 0.8, 1.8);
                        p.Weak(9, -H, 0.2, 11);
                        p.File(10, 3.6, 2, 2.1, 2, 1.8);
                        p.Rank(26, -0.4, 0.9);
                    }
                ),
                new Piece(
                    "weakAfterWeak",
                    1,
                    56,
                    p =>
                    {
                        p.File(1, 3.4, -0.8, -1.8);
                        p.Weak(9, -0.2, H, 11);
                        p.File(10, 3.6, -2, -2.1, -2);
                        p.File(24, 3.4, -0.6, 0.8);
                        p.Weak(34, -H, 0.2, 11);
                        p.File(35, 3.6, 2, 2.1, 2);
                        p.Rank(51, -0.4, 0.9);
                    }
                ),
                WeakFloor.Tip
            ),
        };
    }
}
