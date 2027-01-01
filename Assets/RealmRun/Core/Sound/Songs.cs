namespace RealmRun
{
    /// <summary>The music that is the same whatever realm you are in, and what a realm without music of its own plays.</summary>
    public static class Songs
    {
        const double Bar = 60 / 140.0 * 4;

        public static readonly Song Menu = new Song("menu", bars: 16, bar: 2 * Bar, lead: 2),
            Win = new Song("win"),
            Lose = new Song("lose");

        public static readonly Song Run = new Song("run_body", bars: 32, bar: Bar, lead: Bar / 2, drums: "run_drums"),
            King = new Song("king_body", bars: 32, bar: Bar, lead: Bar / 2, drums: "king_drums"),
            Last = new Song("king_last", bars: 16, bar: Bar, lead: Bar / 2, after: King);
    }
}
