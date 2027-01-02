using System.Linq;

namespace RealmRun
{
    /// <summary>How the road through the stone hall goes at the easiest gate.</summary>
    static class StoneRhythm
    {
        const double H = Tuning.HalfWidth;

        static readonly Piece[] opening = new[]
        {
            new Piece("firstCrowd", 1, 30, p => p.File(1, 3.4, 0, 0.5, 1.2, 1.9, 1.2, 0.5, 0, -0.5)),
            new Piece(
                "firstJump",
                1,
                26,
                p =>
                {
                    p.Rusher(3, 0.5);
                    p.Low(12, -H, 1.6);
                    p.File(17, 3.4, 0.9, 0.5, 0);
                }
            ),
            new Piece(
                "firstLeap",
                1,
                28,
                p =>
                {
                    p.Pit(7, -H, H, 6);
                    p.File(18, 3, 0, 0.8, 1.6);
                }
            ),
            new Piece(
                "firstSlide",
                1,
                26,
                p =>
                {
                    p.File(2, 3.4, 0.5, 0);
                    p.High(14, -H, H);
                    p.Rank(19, -0.7, 0.7);
                    p.Rusher(23, 0);
                }
            ),
        };

        static readonly Piece underTheBars = new Piece(
            "underTheBars",
            1,
            38,
            p =>
            {
                p.File(1, 3.4, -0.6, 0);
                p.High(10, -H, H);
                p.Rank(15, -0.8, 0.8);
                p.File(19, 3, 0.6, 0);
                p.High(30, -H, H);
                p.Rank(35, -0.8, 0.8);
            }
        );

        static readonly Piece overTheGap = new Piece(
            "overTheGap",
            1,
            30,
            p =>
            {
                p.File(1, 3.2, -0.8, 0);
                p.Pit(11, -H, H, 5);
                p.Crowd(20, 0, -1.2, 1.2);
                p.Crowd(23.5, 0, -0.5, 0.7);
                p.Crowd(27, 0, -1.2, 1.2);
            }
        );

        public static readonly Rhythm Road = new Rhythm(
            notice: 0.25,
            opening: opening,
            slide: underTheBars,
            leap: overTheGap,
            traps: TrapLessons.All.Concat(DungeonLessons.All).ToArray(),
            ways: WayLessons.All,
            mows: MowPieces.All,
            mixes: MixPieces.All,
            duel: PackPieces.Challenger,
            ends: PackPieces.Ends
        );
    }
}
