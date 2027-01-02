namespace RealmRun
{
    /// <summary>Nothing in them but a crowd that stands along a line you can follow, to let go after something hard.</summary>
    static class MowPieces
    {
        public static readonly Piece[] All = new[]
        {
            new Piece("river", 1, 26, p => p.Crowd(1, 3.4, 0, 1, 1.8, 2.2, 1.6, 0.6, -0.4)),
            new Piece(
                "wedge",
                1,
                20,
                p =>
                {
                    p.Crowd(1, 0, 0);
                    p.Crowd(5, 0, -0.8, 0.8);
                    p.Crowd(9, 0, -1.2, 0, 1.2);
                    p.Crowd(13, 0, -0.8, 0.8);
                    p.Crowd(17, 0, 0);
                }
            ),
            new Piece(
                "doubleFile",
                1,
                22,
                p =>
                {
                    p.Crowd(1, 5, -0.9, -0.3, 0.3, 0.9);
                    p.Crowd(1.6, 5, 0.9, 1.5, 2.1, 2.7);
                }
            ),
            new Piece(
                "banks",
                1,
                28,
                p =>
                {
                    p.Crowd(1, 3, -2.2, -2.4, -1.6);
                    p.Crowd(11, 3, 0, 1, 1.9);
                    p.Crowd(21, 3, 2.3, 1.8);
                }
            ),
            new Piece(
                "twoHerds",
                1,
                26,
                p =>
                {
                    p.Crowd(2, 0, -2.3, -1);
                    p.Rusher(6, -1.5);
                    p.Crowd(10, 0, -2.3, -1);
                    p.Crowd(5, 4, 2.3, 2.3);
                    p.Crowd(16, 3.4, -0.4, 0.6, 1.4);
                }
            ),
            new Piece(
                "braid",
                1,
                24,
                p =>
                {
                    p.Crowd(1, 4, -1.9, -1, 0, 1, 1.9);
                    p.Crowd(5, 8, 1.9, -0.9);
                }
            ),
        };
    }
}
