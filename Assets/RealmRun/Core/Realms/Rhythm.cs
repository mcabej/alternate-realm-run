using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>
    /// The order the pieces of a road come in, so that it builds up and lets go. Every danger is met by itself before it is met again, there is a
    /// crowd to mow through between two of them, and each stretch ends with somebody to parry and his pack behind him.
    /// </summary>
    public sealed class Rhythm
    {
        /// <summary>Seconds more than usual that a trap shows itself.</summary>
        public double Notice;

        /// <summary>The first pieces of all, in this order.</summary>
        public IReadOnlyList<Piece> Opening;

        /// <summary>The dangers: what the hall does to you, and what stands in your way. A road has two of each.</summary>
        public IReadOnlyList<Lesson> Traps,
            Ways;

        /// <summary>Nothing but a crowd. Five of them come by on a road.</summary>
        public IReadOnlyList<Piece> Mows;

        /// <summary>A real fighter halfway down a stretch, and the ones that end each stretch.</summary>
        public Piece Duel;
        public IReadOnlyList<Piece> Ends;

        public IEnumerable<Piece> Pieces =>
            Opening
                .Concat(Traps.Concat(Ways).SelectMany(l => new[] { l.Taught, l.Repeated }))
                .Concat(Mows)
                .Concat(Ends)
                .Append(Duel)
                .Distinct();

        /// <summary>The pieces of each of the three stretches.</summary>
        public IReadOnlyList<Piece>[] Write(Chance chance)
        {
            var traps = Shuffled(Traps, chance);
            var ways = Shuffled(Ways, chance);
            var mows = Shuffled(Mows, chance);
            return new IReadOnlyList<Piece>[]
            {
                Opening.Concat(new[] { mows[0], traps[0].Taught, Ends[0] }).ToList(),
                new[] { ways[0].Taught, mows[1], traps[0].Repeated, Duel, ways[0].Repeated, mows[2], Ends[1] },
                new[] { traps[1].Taught, mows[3], ways[1].Taught, Duel, traps[1].Repeated, mows[4], ways[1].Repeated, Ends[2] },
            };
        }

        static List<T> Shuffled<T>(IReadOnlyList<T> all, Chance chance)
        {
            var left = all.ToList();
            var mixed = new List<T>();
            while (left.Count > 0)
            {
                var next = chance.Pick(left);
                left.Remove(next);
                mixed.Add(next);
            }
            return mixed;
        }
    }
}
