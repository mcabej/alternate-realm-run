using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What a realm gives CourseBuilder to build with.</summary>
    public sealed class Kit
    {
        public IReadOnlyList<Piece> Pieces;

        /// <summary>The first ones of the easiest gate, in this order.</summary>
        public IReadOnlyList<Piece> Opening;

        /// <summary>The ones with real fighters in them, by level. Without any, nobody duels you on the run.</summary>
        public IReadOnlyList<Piece> Duels = Array.Empty<Piece>();

        /// <summary>Who waits where you stop to fight, by level.</summary>
        public IReadOnlyList<Garrison> Garrisons;
        public FoeKind King;

        /// <summary>The highest level a stretch can reach, however far you go.</summary>
        public double Nastiest;

        /// <summary>The crowd only stands there.</summary>
        public bool Asleep;
    }
}
