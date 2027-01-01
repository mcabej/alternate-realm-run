using System;
using System.Linq;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>
    /// The pieces a hall is made of. The crowded line builds your chain and first strike, the other one is safer.
    /// Half of them come out mirrored.
    /// </summary>
    public sealed partial class Piece
    {
        public string Name;
        public double Level,
            Length;
        public Action<Layer> Make;

        Piece(string name, double level, double length, Action<Layer> make)
        {
            Name = name;
            Level = level;
            Length = length;
            Make = make;
        }

        const double H = HalfWidth;

        /// <summary>Written for 20 metres a second, and stretched to fit the gate's speed.</summary>
        public static readonly Piece[] Fights = MakeFights();

        // Pieces that have a file of their own, one line each, by the alphabet. docs/HALLS.md says how to write one.
        static Piece[] New() =>
            new Piece[]
            {
                // SawAlley(),
            };

        /// <summary>The ones the prototype has too. Prototype/parity plays halls made of these, so nothing new goes in here.</summary>
        public static readonly Piece[] Old = Gentle().Concat(Middling()).Concat(Hard()).ToArray();

        public static readonly Piece[] All = Old.Concat(New()).ToArray();

        public static Piece Named(string name) => All.First(p => p.Name == name);
    }
}
