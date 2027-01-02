using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>
    /// The order the pieces of a road come in, so that it builds up and lets go. Every danger is met by itself before it is met again, there is a
    /// crowd to mow through or a single fighter between two of them, and each stretch ends with somebody to parry and his pack behind him.
    /// </summary>
    public sealed class Rhythm
    {
        /// <summary>Seconds more than usual that a trap shows itself.</summary>
        public readonly double Notice;
        readonly IReadOnlyList<Piece> opening,
            mows,
            ends;
        readonly Piece slide,
            leap,
            duel;
        readonly IReadOnlyList<Lesson> traps,
            ways;

        /// <summary>
        /// opening: the first pieces of all, in this order. slide and leap: they ask again for what the opening taught. traps and ways: what the
        /// hall does to you and what stands in your way, and a road has two of each. mows: nothing but a crowd, at least three of them.
        /// duel: a real fighter halfway down a stretch. ends: what each stretch ends with.
        /// </summary>
        public Rhythm(
            double notice,
            IReadOnlyList<Piece> opening,
            Piece slide,
            Piece leap,
            IReadOnlyList<Lesson> traps,
            IReadOnlyList<Lesson> ways,
            IReadOnlyList<Piece> mows,
            Piece duel,
            IReadOnlyList<Piece> ends
        )
        {
            Notice = notice;
            this.opening = opening;
            this.slide = slide;
            this.leap = leap;
            this.traps = traps;
            this.ways = ways;
            this.mows = mows;
            this.duel = duel;
            this.ends = ends;
        }

        public IEnumerable<Piece> Pieces =>
            opening
                .Concat(traps.Concat(ways).SelectMany(l => new[] { l.Taught, l.Repeated }))
                .Concat(mows)
                .Concat(ends)
                .Concat(new[] { slide, leap, duel })
                .Distinct();

        /// <summary>The pieces of each of the three stretches. told: the names of the Advice you were given before. The traps you have not met come first.</summary>
        public IReadOnlyList<Piece>[] Write(Chance chance, ISet<string> told)
        {
            var trap = Shuffled(traps, chance).OrderBy(l => l.Tip != null && told.Contains(l.Tip.Name)).ToList();
            var way = Shuffled(ways, chance);
            var mow = Shuffled(mows, chance);
            return new IReadOnlyList<Piece>[]
            {
                opening.Concat(new[] { mow[0], trap[0].Taught, ends[0] }).ToList(),
                new[] { way[0].Taught, mow[1], trap[0].Repeated, duel, way[0].Repeated, slide, ends[1] },
                new[] { trap[1].Taught, leap, way[1].Taught, duel, trap[1].Repeated, mow[2], way[1].Repeated, ends[2] },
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
