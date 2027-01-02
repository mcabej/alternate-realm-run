namespace RealmRun
{
    /// <summary>One danger of a hall: a piece with nothing else in it, and one that asks for the same answer again with more around it.</summary>
    public sealed class Lesson
    {
        public readonly Piece Taught,
            Repeated;

        public Lesson(Piece taught, Piece repeated)
        {
            Taught = taught;
            Repeated = repeated;
        }
    }
}
