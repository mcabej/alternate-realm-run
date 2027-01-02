namespace RealmRun
{
    /// <summary>A jump, a leap, a slide and a fighter, close enough together that one runs into the next.</summary>
    static class MixPieces
    {
        const double H = Tuning.HalfWidth;

        public static readonly Piece[] All = new[]
        {
            new Piece(
                "overAndUnder",
                1,
                38,
                p =>
                {
                    p.Crowd(2, 3, 0.6, 0);
                    p.Low(11, -H, H);
                    p.High(22, -H, H);
                    p.Low(33, -H, H);
                    p.Crowd(36, 0, -0.8, 0.8);
                }
            ),
            new Piece(
                "stepStones",
                1,
                44,
                p =>
                {
                    p.Crowd(2, 3, -0.6, 0);
                    p.Pit(10, -H, H, 5);
                    p.Pit(23, -H, H, 5);
                    p.High(38, -H, H);
                    p.Crowd(42, 0, -0.8, 0.8);
                }
            ),
            new Piece(
                "guardedGap",
                1,
                46,
                p =>
                {
                    p.Crowd(2, 3, 0.8, 0);
                    p.Pit(10, -H, H, 6);
                    p.Fighter(31, 0);
                    p.High(41, -H, H);
                    p.Crowd(44.5, 0, -0.8, 0.8);
                }
            ),
            new Piece(
                "chooseASide",
                1,
                40,
                p =>
                {
                    p.Crowd(2, 3, -1.6, -1.6);
                    p.Low(12, -H, 0);
                    p.Tall(12, 0, H, 3);
                    p.High(25, 0, H);
                    p.Tall(25, -H, 0, 3);
                    p.Crowd(33, 3, 1.4, 0.8, 0.2);
                }
            ),
        };
    }
}
