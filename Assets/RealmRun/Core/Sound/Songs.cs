namespace RealmRun
{
    /// <summary>The music that is the same whatever realm you are in, and what a realm without music of its own plays.</summary>
    public static class Songs
    {
        const double Bar = 60 / 140.0 * 4;

        public static readonly Song Menu = new Song("menu")
            {
                Length = 2 + 16 * 2 * Bar,
                Lead = 2,
                Bar = 2 * Bar,
            },
            Win = new Song("win") { Loops = false },
            Lose = new Song("lose") { Loops = false };

        public static readonly Song Run = new Song("run_body", "run_drums")
            {
                Length = 32.5 * Bar,
                Lead = Bar / 2,
                Bar = Bar,
            },
            King = new Song("king_body", "king_drums")
            {
                Length = 32.5 * Bar,
                Lead = Bar / 2,
                Bar = Bar,
            },
            Last = new Song("king_last")
            {
                Length = 16.5 * Bar,
                Lead = Bar / 2,
                Bar = Bar,
                After = King,
            };
    }
}
