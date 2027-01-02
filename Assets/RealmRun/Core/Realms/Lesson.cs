namespace RealmRun
{
    /// <summary>One danger of a hall: a piece with nothing else in it, and one that asks for the same answer again with more around it.</summary>
    public sealed class Lesson
    {
        public readonly Piece Taught,
            Repeated;

        /// <summary>What you are told when you meet it, or nothing if the road does not care whether you have.</summary>
        public readonly Advice Tip;

        public Lesson(Piece taught, Piece repeated, Advice tip = null)
        {
            Taught = taught;
            Repeated = repeated;
            Tip = tip;
        }
    }
}
