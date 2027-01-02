namespace RealmRun
{
    /// <summary>More of what the hall does to you: darts, fire, gates that come down and floors that fall away. From level 1 up, like TrapPieces.</summary>
    public static class DungeonPieces
    {
        const double H = Tuning.HalfWidth,
            Aside = 2.3; // where a gap along the wall has its middle

        public static readonly Piece[] All = new[]
        {
            new Piece(
                "darts",
                1,
                38,
                p =>
                {
                    p.Darts(9, 1, high: false);
                    p.Enemy(15, -1.6);
                    p.Enemy(18, 0);
                    p.Darts(27, -1, high: true);
                    p.Enemy(33, 1.6);
                    p.Enemy(36, 0);
                }
            ),
            new Piece(
                "portcullis",
                1,
                36,
                p =>
                {
                    p.Enemy(4, 1.5);
                    p.Gate(17);
                    p.Enemy(24, -1.5);
                    p.Enemy(27, 0);
                    p.Enemy(31, 1.5);
                }
            ),
            new Piece(
                "fire",
                1.5,
                40,
                p =>
                {
                    p.Fire(9, -Aside);
                    p.Enemy(13, -2.2);
                    p.Enemy(17, -0.6);
                    p.Fire(27, Aside);
                    p.Enemy(31, 2.2);
                    p.Enemy(35, 0.6);
                }
            ),
            new Piece(
                "weakFloor",
                1.5,
                46,
                p =>
                {
                    p.Weak(7, -H, 0.4, 12);
                    p.Enemy(11, 2.2);
                    p.Enemy(15, 2.2);
                    p.Enemy(23, 0);
                    p.Weak(28, -0.4, H, 12);
                    p.Enemy(33, -2.2);
                    p.Enemy(38, -2.2);
                }
            ),
            new Piece(
                "dartAlley",
                2,
                56,
                p =>
                {
                    p.Darts(9, 1, high: true);
                    p.Enemy(15, 0);
                    p.Darts(25, -1, high: false);
                    p.Enemy(31, 1.5);
                    p.Darts(41, 1, high: true);
                    p.Enemy(47, 0);
                    p.Enemy(51, -1.5);
                }
            ),
            new Piece(
                "winding",
                2.5,
                64,
                p =>
                {
                    p.Weak(6, -1, H, 11);
                    p.Enemy(12, -2.3);
                    p.Weak(26, -H, 1, 11);
                    p.Enemy(32, 2.3);
                    p.Weak(46, -1, H, 11);
                    p.Enemy(52, -2.3);
                    p.Enemy(61, 0);
                }
            ),
            new Piece(
                "furnace",
                2.5,
                54,
                p =>
                {
                    p.Fire(9, Aside);
                    p.Enemy(14, 2);
                    p.Fire(25, 0);
                    p.Enemy(30, 0);
                    p.Fire(41, -Aside);
                    p.Enemy(46, -2);
                    p.Enemy(50, 0);
                }
            ),
            new Piece(
                "gatehouse",
                3.1,
                74,
                p =>
                {
                    p.Gate(16);
                    p.Enemy(23, 0);
                    p.Spikes(34, -H, H, 2);
                    p.Enemy(43, 1.5);
                    p.Gate(62);
                    p.Enemy(69, -1.5);
                }
            ),
            new Piece(
                "oldKeep",
                3.5,
                78,
                p =>
                {
                    p.Darts(9, -1, high: false);
                    p.Enemy(15, 0);
                    p.Fire(25, -Aside);
                    p.Enemy(30, -2);
                    p.Weak(37, -1, H, 12);
                    p.Enemy(43, -2.3);
                    p.Enemy(54, 0);
                    p.Gate(67);
                    p.Enemy(74, 0);
                }
            ),
            new Piece(
                "deepDungeon",
                4.5,
                92,
                p =>
                {
                    p.Darts(9, 1, high: true);
                    p.Fire(26, Aside);
                    p.Enemy(31, 2);
                    p.Ram(43, 1);
                    p.Enemy(48, -2);
                    p.Darts(60, -1, high: false);
                    p.Shield(68, 0);
                    p.Gate(85);
                }
            ),
        };
    }
}
