using System.Text;

namespace RealmRun
{
    /// <summary>A short sound, in one or more takes, and how it is played. Whoever needs a new one makes it.</summary>
    public sealed class Cue
    {
        /// <summary>KingRoar is king_roar_1, king_roar_2 and so on in Resources/Sounds.</summary>
        public readonly string Name;
        readonly string file;

        public Bus Bus;
        public int Takes;
        public double Volume,
            Vary = 1.2; // decibels, and how much louder or quieter a take may come out
        public double Bend = 0.6; // how far a take may be pitched up or down, in semitones
        public double Gap = 0.05; // least seconds between two
        public double Duck,
            DuckTime = 0.3; // how far everything less important drops, in decibels, and how long it takes to come back
        public double Peak; // where its loudest moment is, in seconds. That is the moment the blow lands

        public Cue(string name)
        {
            Name = name;
            var b = new StringBuilder();
            foreach (char c in name)
            {
                if (char.IsUpper(c) && b.Length > 0)
                    b.Append('_');
                b.Append(char.ToLowerInvariant(c));
            }
            file = b.ToString();
        }

        /// <summary>The file a take is in, without its ending. Takes count from 0.</summary>
        public string File(int take) => file + "_" + (take + 1);

        public override string ToString() => Name;
    }
}
