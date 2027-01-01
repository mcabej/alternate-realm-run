namespace RealmRun
{
    /// <summary>A recorded movement.</summary>
    public sealed class Clip
    {
        /// <summary>What it is called in the file it comes from.</summary>
        public readonly string Take;

        /// <summary>In seconds.</summary>
        public readonly double Length;

        /// <summary>That file, in Resources. Anything but a person has its clips in the file of its model.</summary>
        public readonly string File;

        public Clip(string take, double length, string file = "Moves/Moves")
        {
            Take = take;
            Length = length;
            File = file;
        }

        public override string ToString() => Take;
    }
}
