namespace RealmRun
{
    static class ForestPieces
    {
        const double H = Tuning.HalfWidth;

        public static readonly Piece[] All = new[]
        {
            new Piece(
                "stray",
                1,
                34,
                p =>
                {
                    p.Enemy(6, -1.8);
                    p.Enemy(10, 1.5);
                    p.Put(28, new Wolf { X = 0.5 });
                }
            ),
            new Piece(
                "brook",
                1,
                34,
                p =>
                {
                    p.Enemy(3, 1.4);
                    p.Pit(6, -H, H, 6.5);
                    p.Enemy(17, -1.6);
                    p.Put(30, new Wolf { X = 1 });
                }
            ),
            new Piece(
                "windfall",
                1,
                40,
                p =>
                {
                    p.Low(8, -H, H);
                    p.Enemy(14, 1.2);
                    p.High(21, -H, H);
                    p.Enemy(26, -1.2);
                    p.Put(37, new Wolf { X = -1 });
                }
            ),
            new Piece(
                "wolves",
                1.5,
                46,
                p =>
                {
                    p.Put(16, new Wolf { X = -1.8 });
                    p.Put(29, new Wolf { X = 1.8 });
                    p.Put(42, new Wolf { X = 0 });
                }
            ),
            new Piece(
                "crossing",
                1.5,
                32,
                p =>
                {
                    p.Tall(7, -0.7, 0.7, 10);
                    p.Enemy(10, -2);
                    p.Enemy(14, -2.3);
                    p.Put(28, new Wolf { X = -2 });
                    p.High(12, 0.7, H);
                }
            ),
            new Piece(
                "brambles",
                1.5,
                38,
                p =>
                {
                    p.Saw(8, 0, 2.3);
                    p.Enemy(13, -2.4);
                    p.Enemy(13, 2.4);
                    p.Saw(18, 0, 2.3);
                    p.Enemy(23, 0);
                    p.Put(35, new Wolf { X = 1.5 });
                }
            ),
            new Piece(
                "ridge",
                2,
                40,
                p =>
                {
                    p.Deck(5, -H, -0.5, 22, 1.9);
                    p.Enemy(13, -2, 1.9);
                    p.Enemy(17, -2, 1.9);
                    p.Enemy(21, -2, 1.9);
                    p.Low(13, -0.5, H);
                    p.Put(36, new Wolf { X = 2 });
                }
            ),
            new Piece(
                "ravine",
                2.5,
                44,
                p =>
                {
                    p.Pit(6, -H, H, 19);
                    p.Climber(11, 1);
                    p.Climber(16, 1);
                    p.Climber(21, 1);
                    p.Put(41, new Wolf { X = -1 });
                }
            ),
            new Piece(
                "thicket",
                3,
                46,
                p =>
                {
                    p.Low(8, -H, 0.3);
                    p.High(8, 0.3, H);
                    p.Enemy(14, -1.5);
                    p.Saw(21, 0, 2.3);
                    p.Put(33, new Wolf { X = 2 });
                    p.Put(43, new Wolf { X = -2 });
                }
            ),
            new Piece(
                "den",
                3.5,
                52,
                p =>
                {
                    p.Tall(7, -H, 0.3, 6);
                    p.Enemy(10, 2);
                    p.Put(23, new Wolf { X = 0 });
                    p.Tall(30, -0.3, H, 6);
                    p.Enemy(33, -2);
                    p.Put(48, new Wolf { X = -1 });
                }
            ),
            new Piece(
                "fords",
                4,
                58,
                p =>
                {
                    p.Pit(6, -H, H, 6.5);
                    p.Enemy(16, 1.5);
                    p.Put(27, new Wolf { X = 0 });
                    p.Pit(34, -H, H, 6.5);
                    p.Shield(46, 0);
                    p.Put(55, new Wolf { X = 1.5 });
                }
            ),
            new Piece(
                "snares",
                4.5,
                60,
                p =>
                {
                    p.High(8, -H, H);
                    p.Saw(18, 0, 2.3);
                    p.Put(29, new Wolf { X = 1.5 });
                    p.Low(38, -H, H);
                    p.Enemy(44, 0);
                    p.Put(56, new Wolf { X = -1.5 });
                }
            ),
            new Piece(
                "wildHunt",
                5,
                64,
                p =>
                {
                    p.Put(14, new Wolf { X = 0 });
                    p.Put(24, new Wolf { X = -2 });
                    p.Enemy(28, 2);
                    p.Low(36, -H, H);
                    p.Put(46, new Wolf { X = 2 });
                    p.Saw(52, 0, 2.3);
                    p.Put(61, new Wolf { X = 0 });
                }
            ),
            new Piece(
                "deepwood",
                5,
                62,
                p =>
                {
                    p.Tall(7, 0.2, H, 8);
                    p.Enemy(10, -2);
                    p.Enemy(13, -1.6);
                    p.Put(27, new Wolf { X = 1 });
                    p.High(35, -H, 0.4);
                    p.Low(35, 0.4, H);
                    p.Enemy(41, 0);
                    p.Put(53, new Wolf { X = -1 });
                    p.Enemy(58, 2);
                }
            ),
        };
    }
}
