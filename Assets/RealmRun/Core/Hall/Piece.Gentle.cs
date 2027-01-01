namespace RealmRun
{
    /// <summary>Level 1: one thing to deal with at a time. They drop out of the hard halls.</summary>
    public sealed partial class Piece
    {
        static Piece[] Gentle() =>
            new[]
            {
                new Piece(
                    "pack",
                    1,
                    24,
                    p =>
                    {
                        p.Enemy(4, -2.4);
                        p.Enemy(7, -1.2);
                        p.Enemy(10, 0);
                        p.Enemy(13, 1.2);
                        p.Enemy(16, 2.4);
                        p.Shield(19, 2.6);
                        p.Enemy(21, -1);
                    }
                ),
                new Piece(
                    "shieldWall",
                    1,
                    22,
                    p =>
                    {
                        p.Shield(9, -2);
                        p.Shield(9, 0);
                        p.Shield(9, 2);
                        p.Enemy(12.5, -2);
                        p.Enemy(12.5, 0);
                        p.Enemy(12.5, 2);
                        p.Enemy(17, 0);
                    }
                ),
                new Piece(
                    "leap",
                    1,
                    26,
                    p =>
                    {
                        p.Enemy(3, -1.6);
                        p.Pit(6, -H, H, 6.5);
                        p.Enemy(16, 1.8);
                        p.Enemy(18, 0.6);
                        p.Enemy(20, -0.6);
                    }
                ),
                new Piece(
                    "chasm",
                    1,
                    30,
                    p =>
                    {
                        p.Pit(6, -H, H, 19);
                        p.Climber(11, 1);
                        p.Climber(16, 1);
                        p.Climber(21, 1);
                    }
                ),
                new Piece(
                    "fork",
                    1,
                    28,
                    p =>
                    {
                        p.Tall(7, -0.7, 0.7, 12);
                        p.Lancer(22, -2);
                        p.Enemy(10, -2);
                        p.Enemy(14, -2.4);
                        p.Enemy(17, -2);
                        p.High(12, 0.7, H);
                    }
                ),
                new Piece(
                    "deck",
                    1,
                    32,
                    p =>
                    {
                        p.Deck(5, -H, -0.5, 20, 1.9);
                        p.Enemy(12, -2, 1.9);
                        p.Enemy(15, -2, 1.9);
                        p.Enemy(18, -2, 1.9);
                        p.Enemy(21, -2, 1.9);
                        p.Low(12, -0.5, H);
                        p.High(20, -0.5, H);
                        p.Enemy(16, 1.6);
                    }
                ),
                new Piece(
                    "hurdles",
                    1,
                    32,
                    p =>
                    {
                        p.Low(7, -H, H);
                        p.Enemy(13, -1.5);
                        p.Enemy(15, 1.5);
                        p.High(21, -H, H);
                        p.Enemy(26, 1);
                        p.Enemy(28, -1);
                    }
                ),
            };
    }
}
