namespace RealmRun
{
    /// <summary>Level 3 and up: no time between one thing and the next.</summary>
    public sealed partial class Piece
    {
        static Piece[] Hard() =>
            new[]
            {
                new Piece(
                    "zigzag",
                    3.1,
                    42,
                    p =>
                    {
                        p.Tall(7, -H, 0.4, 6);
                        p.Enemy(10, 2);
                        p.Tall(29, -0.4, H, 6);
                        p.Enemy(21, 0);
                        p.Enemy(32, -2);
                        p.High(40, -H, H);
                    }
                ),
                new Piece(
                    "twinSaws",
                    3.5,
                    42,
                    p =>
                    {
                        p.Saw(8, -1.9, 1.3);
                        p.Saw(8, 1.9, 1.3);
                        p.Enemy(13, 0);
                        p.Low(22, -H, H);
                        p.Enemy(29, -2);
                        p.Enemy(29, 2);
                        p.Saw(37, -1.9, 1.3);
                        p.Saw(37, 1.9, 1.3);
                    }
                ),
                new Piece(
                    "rhythm",
                    4,
                    60,
                    p =>
                    {
                        p.Low(8, -H, H);
                        p.Enemy(17, 0);
                        p.High(26, -H, H);
                        p.Shield(35, -1.6);
                        p.Low(44, -H, H);
                        p.Enemy(50, 1.6);
                        p.High(59, -H, H);
                    }
                ),
                new Piece(
                    "volley",
                    4,
                    44,
                    p =>
                    {
                        p.Shield(9, 0);
                        p.Lancer(20, -2.2);
                        p.Lancer(26, 0);
                        p.Lancer(32, 2.2);
                        p.Enemy(14, 2.4);
                        p.Low(41, -H, H);
                    }
                ),
                new Piece(
                    "stepping",
                    4.5,
                    50,
                    p =>
                    {
                        p.Pit(6, -H, 0.3, 14);
                        p.Shield(15, 1.9);
                        p.Pit(30, -0.3, H, 14);
                        p.Enemy(25, 0);
                        p.Shield(39, -1.9);
                        p.Climber(12, -1);
                        p.Climber(36, 1);
                    }
                ),
                new Piece(
                    "grinder",
                    5,
                    54,
                    p =>
                    {
                        p.Saw(8, 0, 2.4);
                        p.Saw(15, 0, 2.4);
                        p.Saw(22, 0, 2.4);
                        p.Enemy(18, -2);
                        p.Low(33, -H, 0.5);
                        p.High(33, 0.5, H);
                        p.Lancer(46, 0);
                        p.Saw(50, 0, 2.4);
                    }
                ),
                new Piece(
                    "longDrop",
                    5,
                    62,
                    p =>
                    {
                        p.Pit(6, -H, H, 19);
                        p.Climber(11, 1);
                        p.Climber(16, 1);
                        p.Climber(21, 1);
                        p.High(40, -H, H);
                        p.Pit(50, -H, H, 6.5);
                    }
                ),
                new Piece(
                    "storm",
                    3,
                    42,
                    p =>
                    {
                        p.Lancer(20, -2);
                        p.Lancer(24, 2);
                        p.Saw(12, 0, 2.4);
                        p.Low(28, -H, H);
                        p.Lancer(38, 0);
                        p.Enemy(16, 0);
                        p.Enemy(33, -2.2);
                        p.Enemy(33, 2.2);
                    }
                ),
            };
    }
}
