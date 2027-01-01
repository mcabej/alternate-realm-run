using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Luck that can be had again: the same seed always gives the same row of it.</summary>
    public sealed class Chance
    {
        uint seed;

        public Chance(uint seed) => this.seed = seed;

        /// <summary>The same luck from here on, without using up any of this.</summary>
        public Chance Copy() => new Chance(seed);

        /// <summary>From 0 up to, but never, 1.</summary>
        public double Next()
        {
            seed = unchecked(seed * 1664525u + 1013904223u);
            return seed / 4294967296.0;
        }

        public double Between(double a, double b) => a + Next() * (b - a);

        public T Pick<T>(IReadOnlyList<T> list) => list[(int)Math.Floor(Next() * list.Count)];
    }
}
