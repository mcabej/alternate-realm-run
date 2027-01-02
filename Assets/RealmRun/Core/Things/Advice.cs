namespace RealmRun
{
    /// <summary>What to do about something, said the first times you meet it.</summary>
    public sealed class Advice
    {
        /// <summary>What the save calls it, so it is never said too often.</summary>
        public readonly string Name;
        public readonly string Words;

        /// <summary>When more than one thing is new at once, the one with the lowest turn is said first.</summary>
        public readonly int Turn;

        /// <summary>There is no hurry: it stays up longer, and time does not slow down for it.</summary>
        public readonly bool Gentle;

        /// <summary>turn: leave it out and it comes after all those that have one, when no fight is on, and not about what is behind you.</summary>
        public Advice(string name, string words, int turn = int.MaxValue, bool gentle = false)
        {
            Name = name;
            Words = words;
            Turn = turn;
            Gentle = gentle;
        }

        /// <summary>It is not worth saying in the middle of a fight, or about what you have passed.</summary>
        internal bool CanWait => Turn == int.MaxValue;
    }
}
