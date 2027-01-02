using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What a realm gives CourseBuilder to build with.</summary>
    public sealed class Kit
    {
        public readonly IReadOnlyList<Piece> Pieces;

        /// <summary>Who waits where you stop to fight, by level.</summary>
        public readonly IReadOnlyList<Garrison> Garrisons;
        public readonly FoeMaker King;

        /// <summary>The king of the easiest gate.</summary>
        public readonly FoeMaker FirstKing;

        /// <summary>The highest level a stretch can reach, however far you go.</summary>
        public readonly double Nastiest;

        /// <summary>The first ones of the easiest gate, in this order.</summary>
        public readonly IReadOnlyList<Piece> Opening;

        /// <summary>The ones with real fighters in them, by level. Without any, only the crowd hides some.</summary>
        public readonly IReadOnlyList<Piece> Duels;

        public Kit(
            IReadOnlyList<Piece> pieces,
            IReadOnlyList<Garrison> garrisons,
            FoeMaker king,
            double nastiest,
            IReadOnlyList<Piece> opening = null,
            IReadOnlyList<Piece> duels = null,
            FoeMaker firstKing = null
        )
        {
            Pieces = pieces;
            Garrisons = garrisons;
            King = king;
            FirstKing = firstKing ?? king;
            Nastiest = nastiest;
            Opening = opening ?? Array.Empty<Piece>();
            Duels = duels ?? Array.Empty<Piece>();
        }
    }
}
