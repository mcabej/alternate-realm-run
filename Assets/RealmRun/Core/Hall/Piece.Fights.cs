namespace RealmRun
{
    /// <summary>The stretches with real fighters in them.</summary>
    public sealed partial class Piece
    {
        static Piece[] MakeFights() =>
            new[]
            {
                new Piece(
                    "duel",
                    1,
                    34,
                    p =>
                    {
                        p.Enemy(5, -2.2);
                        p.Enemy(8, -1);
                        p.Fighter(20, 0.8);
                        p.Enemy(27, -1.4);
                        p.Enemy(30, 1.4);
                    }
                ),
                new Piece(
                    "guard",
                    1.4,
                    44,
                    p =>
                    {
                        p.Enemy(5, 2);
                        p.Blocker(12, 0);
                        p.Enemy(17, -2.6);
                        p.Enemy(21, 2.6);
                        p.Enemy(38, 0.8);
                        p.Enemy(41, -0.8);
                    }
                ),
                new Piece(
                    "pair",
                    1.4,
                    46,
                    p =>
                    {
                        p.Enemy(5, 0);
                        p.Fighter(17, -2.2);
                        p.Enemy(22, 2.4);
                        p.Fighter(34, 2.2);
                        p.Enemy(39, -1.6);
                        p.Enemy(42, 0);
                    }
                ),
                new Piece(
                    "trio",
                    2.1,
                    66,
                    p =>
                    {
                        p.Enemy(5, 1.6);
                        p.Enemy(7, -1.6);
                        p.Fighter(16, -2.2);
                        p.Fighter(32, 2.2);
                        p.Blocker(47, 0);
                        p.Enemy(28, -2.4);
                        p.Enemy(40, 2.6);
                    }
                ),
                new Piece(
                    "ring",
                    2.6,
                    72,
                    p =>
                    {
                        p.Fighter(14, 2.2);
                        p.Fighter(28, -2.2);
                        p.Fighter(42, 2.2);
                        p.Blocker(56, -0.6);
                        p.Enemy(22, 2.6);
                        p.Enemy(36, -2.6);
                        p.Enemy(50, 2.6);
                    }
                ),
            };
    }
}
