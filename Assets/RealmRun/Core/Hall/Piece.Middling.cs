namespace RealmRun
{
    /// <summary>Levels 1.5 to 2.5: two things at once, and some that ask you to choose a side.</summary>
    public sealed partial class Piece
    {
        static Piece[] Middling() =>
            new[]
            {
                new Piece(
                    "lancers",
                    1.5,
                    32,
                    p =>
                    {
                        p.Lancer(18, -1.5);
                        p.Enemy(9, 2.2);
                        p.Enemy(12, -2.2);
                        p.Lancer(27, 1.5);
                        p.Enemy(20, 0);
                    }
                ),
                new Piece(
                    "ledge",
                    1.5,
                    30,
                    p =>
                    {
                        p.Pit(6, -H, 0.9, 18);
                        p.Shield(15, 2.2);
                        p.Climber(11, -1);
                        p.Climber(15, -1);
                        p.Climber(19, -1);
                    }
                ),
                new Piece(
                    "saws",
                    1.5,
                    32,
                    p =>
                    {
                        p.Saw(8, 0, 2.4);
                        p.Saw(16, 0, 2.4);
                        p.Saw(24, 0, 2.4);
                        p.Enemy(12, -2.6);
                        p.Enemy(12, 0);
                        p.Enemy(20, 2.6);
                        p.Enemy(20, 0);
                    }
                ),
                new Piece(
                    "islands",
                    1.5,
                    34,
                    p =>
                    {
                        p.Pit(5, -H, H, 6.5);
                        p.Enemy(14.5, -1.8);
                        p.Enemy(14.5, 1.8);
                        p.Pit(18, -H, H, 6.5);
                        p.Shield(30, 0);
                        p.Enemy(32, 0);
                    }
                ),
                new Piece(
                    "crowd",
                    1.5,
                    28,
                    p =>
                    {
                        p.Tall(8, -0.6, 0.6, 14);
                        p.Enemy(9, -1.5);
                        p.Enemy(12, -2.7);
                        p.Enemy(15, -1.5);
                        p.Enemy(18, -2.7);
                        p.Shield(20.5, -2.1);
                        p.Low(15, 0.6, H);
                    }
                ),
                new Piece(
                    "corridor",
                    2,
                    34,
                    p =>
                    {
                        p.Tall(9, -H, -1.3, 9);
                        p.Tall(9, 1.3, H, 9);
                        p.Lancer(24, 0);
                        p.Enemy(14, 0);
                        p.Enemy(28, -2);
                        p.Enemy(28, 2);
                    }
                ),
                new Piece(
                    "highRoad",
                    2,
                    42,
                    p =>
                    {
                        p.Deck(4, -H, -0.8, 13, 1.9);
                        p.Deck(18, 0.8, H, 16, 1.9, true);
                        p.Pit(12, -0.8, H, 5);
                        p.Enemy(11, -2, 1.9);
                        p.Enemy(25, 2, 1.9);
                        p.Enemy(28, 2, 1.9);
                        p.Enemy(31, 2, 1.9);
                        p.Shield(24, -1.6);
                        p.Saw(31, -1.7, 1.2);
                    }
                ),
                new Piece(
                    "gauntlet",
                    2,
                    40,
                    p =>
                    {
                        p.Shield(7, -2.2);
                        p.Shield(7, 0);
                        p.Enemy(10, -2.2);
                        p.Enemy(10, 0);
                        p.High(16, -H, 0.8);
                        p.Low(16, 0.8, H);
                        p.Lancer(30, 0);
                        p.Enemy(22, -2.6);
                        p.Enemy(25, 2.6);
                    }
                ),
                new Piece(
                    "bigChasm",
                    2.5,
                    46,
                    p =>
                    {
                        p.Pit(6, -H, H, 34);
                        p.Climber(11, -1);
                        p.Climber(15, -1);
                        p.Climber(27, 1);
                        p.Climber(31, 1);
                        p.Deck(20.5, -1.2, 1.2, 5, 0.2, true);
                    }
                ),
                new Piece(
                    "sawDeck",
                    2.5,
                    38,
                    p =>
                    {
                        p.Deck(5, 0.4, H, 24, 1.9);
                        p.Saw(17, 1.9, 1, 1.9);
                        p.Enemy(13, 1.9, 1.9);
                        p.Enemy(21, 1.9, 1.9);
                        p.Enemy(25, 1.9, 1.9);
                        p.Lancer(27, -1.5);
                        p.Low(12, -H, 0.4);
                        p.Enemy(19, -2.4);
                    }
                ),
            };
    }
}
