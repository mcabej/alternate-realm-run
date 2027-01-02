using System;

namespace RealmRun
{
    /// <summary>Chance for the picture only, so it never touches the run's own.</summary>
    sealed class Luck
    {
        readonly Func<double> next;

        public Luck(Func<double> next) => this.next = next;

        /// <summary>From 0 to 1.</summary>
        public double Next() => next();

        /// <summary>Up to half of this to either side.</summary>
        public double Off(double by) => (next() - 0.5) * by;
    }
}
