namespace RealmRun
{
    /// <summary>What to do about something, said the first times you meet it.</summary>
    public sealed class Advice
    {
        /// <summary>What the save calls it, so it is never said too often.</summary>
        public readonly string Name;
        public readonly string Words;

        public Advice(string name, string words)
        {
            Name = name;
            Words = words;
        }
    }
}
