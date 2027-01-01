namespace RealmRun
{
    /// <summary>A recorded movement.</summary>
    public sealed class Clip
    {
        /// <summary>What it is called in the file it comes from.</summary>
        public readonly string Take;

        /// <summary>In seconds, as far as it is played.</summary>
        public readonly double Length;

        /// <summary>That file, in Resources. Anything but a person has its clips in the file of its model.</summary>
        public readonly string File;

        /// <summary>Seconds at the end of the take that are never played.</summary>
        public readonly double Spare;

        public Clip(string take, double length, string file = "Moves/Moves", double spare = 0)
        {
            Take = take;
            Length = length;
            File = file;
            Spare = spare;
        }

        public override string ToString() => Take;
    }
}
