using System;
using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>What a realm gives CourseBuilder to build with.</summary>
    public sealed class Kit
    {
        public readonly IReadOnlyList<Piece> Pieces;

        /// <summary>Who waits where you stop to fight, by level.</summary>
        public IReadOnlyList<Garrison> Garrisons { get; private set; }
        public readonly FoeMaker King;

        /// <summary>The king of the easiest gate.</summary>
        public readonly FoeMaker FirstKing;

        /// <summary>The highest level a stretch can reach, however far you go.</summary>
        public readonly double Nastiest;

        /// <summary>The first ones of the easiest gate, in this order.</summary>
        public readonly IReadOnlyList<Piece> Opening;

        /// <summary>The ones with real fighters in them, by level. Without any, only the crowd hides some.</summary>
        public readonly IReadOnlyList<Piece> Duels;

        /// <summary>How the road goes at the easiest gate. Without one, chance alone picks the pieces there too.</summary>
        public readonly Rhythm Rhythm;

        public IEnumerable<Piece> AllPieces => Pieces.Concat(Duels).Concat(Rhythm?.Pieces ?? Enumerable.Empty<Piece>());

        public Kit(
            IReadOnlyList<Piece> pieces,
            IReadOnlyList<Garrison> garrisons,
            FoeMaker king,
            double nastiest,
            IReadOnlyList<Piece> opening = null,
            IReadOnlyList<Piece> duels = null,
            FoeMaker firstKing = null,
            Rhythm rhythm = null
        )
        {
            Pieces = pieces;
            Garrisons = garrisons;
            King = king;
            FirstKing = firstKing ?? king;
            Nastiest = nastiest;
            Opening = opening ?? Array.Empty<Piece>();
            Duels = duels ?? Array.Empty<Piece>();
            Rhythm = rhythm;
        }

        /// <summary>The same, with others waiting where you stop to fight.</summary>
        public Kit HeldBy(IReadOnlyList<Garrison> garrisons)
        {
            var held = (Kit)MemberwiseClone();
            held.Garrisons = garrisons;
            return held;
        }
    }
}
