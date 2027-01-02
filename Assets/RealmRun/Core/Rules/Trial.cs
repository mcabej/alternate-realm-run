namespace RealmRun
{
    /// <summary>
    /// A change nobody has judged yet. The dev menu switches it off and on, to play the game with and without it. Once it is judged it goes
    /// from here, and the side that lost goes from the game.
    /// </summary>
    public sealed class Trial
    {
        public readonly string Name,
            What;
        public bool On = true;

        internal Trial(string name, string what)
        {
            Name = name;
            What = what;
        }
    }
}
