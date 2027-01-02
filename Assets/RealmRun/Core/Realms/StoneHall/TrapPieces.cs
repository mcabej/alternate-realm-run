namespace RealmRun
{
    /// <summary>What the hall itself does to you: boulders, wrecking balls, rams in the walls and spikes in the floor. From level 1 up, so every gate has some.</summary>
    public static class TrapPieces
    {
        const double H = Tuning.HalfWidth;

        public static readonly Piece[] All = new[]
        {
            new Piece(
                "spikeBeds",
                1,
                36,
                p =>
                {
                    p.Spikes(8, -H, H, 2);
                    p.Enemy(18, -1.6);
                    p.Enemy(20, 0);
                    p.Spikes(28, -H, 0.4, 4);
                    p.Enemy(30, 2);
                    p.Enemy(34, 0);
                }
            ),
            new Piece(
                "boulder",
                1.5,
                32,
                p =>
                {
                    p.Boulder(3, 0, 28);
                    p.Enemy(9, 2.6);
                    p.Enemy(13, -2.6);
                    p.Enemy(17, 2.6);
                    p.Enemy(22, -2.6);
                }
            ),
            new Piece(
                "wreckingBall",
                1.5,
                34,
                p =>
                {
                    p.Ball(9);
                    p.Enemy(14, -2);
                    p.Enemy(14, 2);
                    p.Ball(23);
                    p.Enemy(29, -1);
                    p.Enemy(31, 1);
                }
            ),
            new Piece(
                "rams",
                1.5,
                36,
                p =>
                {
                    p.Ram(9, -1);
                    p.Enemy(12, 2.2);
                    p.Enemy(15, 1);
                    p.Ram(25, 1);
                    p.Enemy(28, -2.2);
                    p.Enemy(31, -1);
                }
            ),
            new Piece(
                "twoBoulders",
                2,
                58,
                p =>
                {
                    p.Boulder(3, -2, 28);
                    p.Enemy(12, 1.4);
                    p.Enemy(16, 2.4);
                    p.Boulder(28, 2, 28);
                    p.Enemy(36, -1.4);
                    p.Enemy(41, -2.4);
                    p.Enemy(46, -1.4);
                }
            ),
            new Piece(
                "ramAlley",
                2,
                50,
                p =>
                {
                    p.Ram(9, 1);
                    p.Enemy(13, -2);
                    p.Ram(23, -1);
                    p.Enemy(27, 2);
                    p.Ram(37, 1);
                    p.Enemy(41, -2);
                    p.Shield(46, 0);
                }
            ),
            new Piece(
                "trapRow",
                2.5,
                52,
                p =>
                {
                    p.Ball(8);
                    p.Enemy(13, 0);
                    p.Spikes(22, -H, H, 3);
                    p.Enemy(32, 1.6);
                    p.Enemy(34, 2.6);
                    p.Ram(43, -1);
                    p.Enemy(46, 2);
                }
            ),
            new Piece(
                "avalanche",
                3.1,
                82,
                p =>
                {
                    p.Boulder(3, 0, 28);
                    p.Enemy(14, 2.6);
                    p.Boulder(27, -2, 28);
                    p.Enemy(36, 1.6);
                    p.Enemy(40, 2.6);
                    p.Boulder(51, 2, 28);
                    p.Enemy(62, -1.6);
                    p.Enemy(66, -2.6);
                }
            ),
            new Piece(
                "pendulums",
                3.5,
                58,
                p =>
                {
                    p.Ball(8);
                    p.Enemy(15, -1.6);
                    p.Ball(24);
                    p.Enemy(31, 1.6);
                    p.Ball(40);
                    p.Enemy(46, 0);
                    p.Spikes(54, -H, H, 2);
                }
            ),
            new Piece(
                "machine",
                4.5,
                74,
                p =>
                {
                    p.Ram(9, -1);
                    p.Enemy(14, 2);
                    p.Ram(27, 1);
                    p.Enemy(32, -2);
                    p.Spikes(44, -H, H, 3);
                    p.Shield(57, 0);
                    p.Ram(70, -1);
                }
            ),
        };
    }
}
