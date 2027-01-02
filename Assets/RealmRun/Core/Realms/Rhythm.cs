using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>
    /// The order the pieces of a road come in, so that it builds up and lets go. Every danger is met by itself before it is met again, mostly there is a
    /// crowd to mow through or a single fighter between two of them, and each stretch ends with somebody to parry and his pack behind him.
    /// </summary>
    public sealed class Rhythm
    {
        readonly double notice;
        readonly IReadOnlyList<Piece> opening,
            mows,
            mixes,
            ends;
        readonly Piece slide,
            leap,
            duel;
        readonly IReadOnlyList<Lesson> traps,
            ways;

        /// <summary>
        /// notice: seconds more than usual that a trap shows itself the first time you meet it. opening: the first
        /// pieces of all, in this order. slide and leap: they ask again for what the opening taught. traps and ways: what the
        /// hall does to you and what stands in your way, and a road has two of each. mows: nothing but a crowd, at least three of them.
        /// mixes: what the opening taught, close together, at least three of them.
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
            IReadOnlyList<Piece> mixes,
            Piece duel,
            IReadOnlyList<Piece> ends
        )
        {
            this.notice = notice;
            this.opening = opening;
            this.slide = slide;
            this.leap = leap;
            this.traps = traps;
            this.ways = ways;
            this.mows = mows;
            this.mixes = mixes;
            this.duel = duel;
            this.ends = ends;
        }

        public IEnumerable<Piece> Pieces =>
            opening
                .Concat(traps.Concat(ways).SelectMany(l => new[] { l.Taught, l.Repeated }))
                .Concat(mows)
                .Concat(mixes)
                .Concat(ends)
                .Concat(new[] { slide, leap, duel })
                .Distinct();

        /// <summary>Seconds more than usual that the traps in this piece show themselves.</summary>
        public double NoticeFor(Piece piece) => traps.Any(l => l.Taught == piece) ? notice : 0;

        /// <summary>The pieces of each of the three stretches. told: the names of the Advice you were given before. The traps you have not met come first.</summary>
        public IReadOnlyList<Piece>[] Write(Chance chance, ISet<string> told)
        {
            var trap = Shuffled(traps, chance).OrderBy(l => l.Tip != null && told.Contains(l.Tip.Name)).ToList();
            var way = Shuffled(ways, chance);
            var mow = Shuffled(mows, chance);
            var mix = Shuffled(mixes, chance);
            return new IReadOnlyList<Piece>[]
            {
                opening.Concat(new[] { mow[0], trap[0].Taught, ends[0] }).ToList(),
                new[] { way[0].Taught, mow[1], trap[0].Repeated, duel, slide, way[0].Repeated, mix[0], ends[1] },
                new[] { trap[1].Taught, leap, way[1].Taught, mix[1], duel, trap[1].Repeated, mow[2], way[1].Repeated, mix[2], ends[2] },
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
