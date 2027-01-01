using System;
using System.Linq;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>
    /// The pieces a hall is made of. The crowded line builds your chain and first strike, the other one is safer.
    /// HalfWidth of them come out mirrored.
    /// </summary>
    public sealed class Piece
    {
        public string Name;
        public double Level,
            Length;
        public Action<Layer> Make;

        Piece(string name, double level, double length, Action<Layer> make)
        {
            Name = name;
            Level = level;
            Length = length;
            Make = make;
        }

        const double H = HalfWidth;

        /// <summary>Written for 20 metres a second, and stretched to fit the gate's speed.</summary>
        public static readonly Piece[] Fights =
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

        public static readonly Piece[] All =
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

        public static Piece Named(string name) => All.First(p => p.Name == name);
    }
}
