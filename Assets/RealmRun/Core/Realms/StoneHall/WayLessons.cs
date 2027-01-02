namespace RealmRun
{
    /// <summary>What stands in your way. The crowd stands along the way past it.</summary>
    static class WayLessons
    {
        const double H = Tuning.HalfWidth;

        public static readonly Lesson[] All = new[]
        {
            new Lesson(
                new Piece(
                    "oneSaw",
                    1,
                    26,
                    p =>
                    {
                        p.Saw(11, -1.5, 1.4);
                        p.File(3, 3.4, 1, 2, 2.4, 2.4, 1.8, 0.8);
                    }
                ),
                new Piece(
                    "sawAfterSaw",
                    1,
                    48,
                    p =>
                    {
                        p.Saw(11, 1.5, 1.4);
                        p.File(3, 3.4, -1, -2, -2.4, -2.4, -1.8);
                        p.Saw(34, -1.5, 1.4);
                        p.File(25, 3.4, 0.4, 1.8, 2.4, 2.4, 1.6, 0.6);
                    }
                )
            ),
            new Lesson(
                new Piece(
                    "oneLancer",
                    1,
                    32,
                    p =>
                    {
                        p.Lancer(24, -1.5);
                        p.File(2, 3.4, -1.5, -0.6, 0.8, 1.9, 1.9);
                        p.Rank(28, -0.7, 0.7);
                    }
                ),
                new Piece(
                    "lancerAfterLancer",
                    1,
                    56,
                    p =>
                    {
                        p.Lancer(24, 1.5);
                        p.File(2, 3.4, 1.5, 0.6, -0.8, -1.9, -1.9);
                        p.Lancer(44, -1.5);
                        p.File(23, 3.4, -1.2, 0.2, 1.6, 2.1, 1.4);
                        p.Rank(48, -0.9, 0.9);
                        p.Rank(52, -0.9, 0.9);
                    }
                )
            ),
            new Lesson(
                new Piece(
                    "oneBlackBlade",
                    1,
                    24,
                    p =>
                    {
                        p.Striker(11, 0);
                        p.File(3, 3.4, 0.8, 1.1);
                        p.File(14, 3.2, 1.1, 0.7, 0);
                    }
                ),
                new Piece(
                    "blackBlades",
                    1,
                    48,
                    p =>
                    {
                        p.File(2, 3.2, 0, 0);
                        p.Striker(9, -1.1);
                        p.Rusher(13, 0);
                        p.Striker(19, 1.1);
                        p.Rusher(23, 0);
                        p.Striker(29, -1.1);
                        p.Rusher(33, 0);
                        p.Striker(39, 1.1);
                        p.File(43, 3, 0, 0);
                    }
                )
            ),
            new Lesson(
                new Piece(
                    "shieldRow",
                    1,
                    24,
                    p =>
                    {
                        p.Shield(9, -2);
                        p.Shield(9, 0);
                        p.Shield(9, 2);
                        p.Rank(12.5, -0.8, 0.8);
                        p.Rank(17, -1.1, 0, 1.1);
                    }
                ),
                new Piece(
                    "shieldRows",
                    1,
                    46,
                    p =>
                    {
                        p.Shield(8, -2);
                        p.Shield(8, 0);
                        p.Shield(8, 2);
                        p.Rank(11.5, -0.8, 0.8);
                        p.Rusher(16, 0);
                        p.Shield(30, -1);
                        p.Shield(30, 1);
                        p.Shield(30, 3);
                        p.Rank(33.5, 0, 1.6);
                        p.Rank(38, -0.8, 0.8);
                        p.Rusher(42, 0);
                    }
                )
            ),
            new Lesson(
                new Piece(
                    "climbers",
                    1,
                    32,
                    p =>
                    {
                        p.Pit(6, -H, H, 18);
                        p.Climber(10, 1);
                        p.Climber(14, 1);
                        p.Climber(18, 1);
                        p.Climber(22, 1);
                        p.File(28, 3, 1.4, 0.4);
                    }
                ),
                new Piece(
                    "brokenRoad",
                    1,
                    40,
                    p =>
                    {
                        p.Pit(6, -H, 0.7, 24);
                        p.File(8, 4, 2, 2.2, 2, 2.2, 2);
                        p.Climber(10, -1);
                        p.Climber(15, -1);
                        p.Climber(20, -1);
                        p.Climber(26, -1);
                        p.File(33, 3, 1.2, 0.2);
                    }
                )
            ),
            new Lesson(
                new Piece(
                    "upperDeck",
                    1,
                    30,
                    p =>
                    {
                        p.Deck(4, -H, -0.3, 20, 1.9);
                        p.Above(1.9, 9.5, 3.2, -1.5, -2.2, -1.5, -2.2);
                        p.Low(14, -0.3, 2);
                        p.Rusher(20, 1.8);
                        p.File(27, 2, -1, 0);
                    }
                ),
                new Piece(
                    "deckToDeck",
                    1,
                    46,
                    p =>
                    {
                        p.Deck(3, -H, -0.3, 16, 1.9);
                        p.Above(1.9, 8.5, 3, -1.9, -1.9, -1.9);
                        p.Low(13, -0.3, 2);
                        p.Deck(23, 0.3, H, 18, 1.9);
                        p.Above(1.9, 28.5, 3.2, 1.9, 1.9, 1.9, 1.9);
                        p.Low(33, -2, 0.3);
                        p.Rusher(24, -1.4);
                        p.Rusher(43, 0.8);
                    }
                )
            ),
            new Lesson(
                new Piece(
                    "oneWall",
                    1,
                    26,
                    p =>
                    {
                        p.Tall(8, -0.7, 0.7, 12);
                        p.File(2, 3.4, 1.3, 1.9, 2.2, 1.8, 2.2, 1.6);
                        p.Rusher(14, -2);
                    }
                ),
                new Piece(
                    "wallAfterWall",
                    1,
                    50,
                    p =>
                    {
                        p.Tall(7, -H, 0.3, 11);
                        p.File(2, 3.4, 1.2, 1.9, 2.2, 1.8, 2.2);
                        p.Tall(31, -0.3, H, 11);
                        p.File(25, 3.2, -0.6, -1.7, -2.2, -1.8, -2.2, -1.2);
                    }
                )
            ),
        };
    }
}
