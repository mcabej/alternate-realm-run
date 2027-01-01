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

        // Pieces that have a file of their own, one line each. New ones go at the end: the order is part of chance, so the same seed gives
        // the same hall only while it stays. docs/HALLS.md says how to write one.
        static Piece[] New() => new Piece[] { };

        public static readonly Piece[] All = Gentle().Concat(Middling()).Concat(Hard()).Concat(New()).ToArray();

        public static Piece Named(string name) => All.First(p => p.Name == name);
    }
}
