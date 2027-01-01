namespace RealmRun
{
    /// <summary>Something a Pen can put down. Whoever needs a new one makes it, so there is no list of them all.</summary>
    public abstract class Part
    {
        public readonly string Name;

        private protected Part(string name) => Name = name;

        public override string ToString() => Name;
    }
}
