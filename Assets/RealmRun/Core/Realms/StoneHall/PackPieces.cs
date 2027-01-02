namespace RealmRun
{
    /// <summary>Real fighters, each with his pack close behind him: answer him and the pack is yours.</summary>
    static class PackPieces
    {
        public static readonly Piece Challenger = new Piece(
            "challenger",
            1,
            36,
            p =>
            {
                p.Crowd(1, 3, -1.4, -0.6);
                p.Fighter(22, 0.6);
                p.Crowd(28, 0, -0.7, 0.7);
                p.Crowd(32, 0, -0.9, 0.9);
            }
        );

        public static readonly Piece[] Ends = new[]
        {
            Challenger,
            new Piece(
                "gatekeeper",
                1,
                48,
                p =>
                {
                    p.Crowd(1, 3, 1.4, 0.7);
                    p.Blocker(12, 0);
                    p.Crowd(39, 0, -0.7, 0.7);
                    p.Crowd(43, 0, -1.2, 0, 1.2);
                }
            ),
            new Piece(
                "champions",
                1,
                54,
                p =>
                {
                    p.Crowd(1, 3, -1, 0);
                    p.Fighter(20, -2);
                    p.Fighter(36, 2);
                    p.Crowd(44, 0, -0.7, 0.7);
                    p.Crowd(47.5, 0, -1.2, 0, 1.2);
                    p.Crowd(51, 0, -0.8, 0.8);
                }
            ),
        };
    }
}
