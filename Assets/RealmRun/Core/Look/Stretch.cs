using System;

namespace RealmRun
{
    /// <summary>A stretch of a clip that shows one thing, such as a flinch, and holds its last moment.</summary>
    sealed class Stretch
    {
        public readonly Clip Clip;
        readonly double from,
            to,
            pace;

        /// <summary>from, to: seconds into the clip, and it can go back. pace: how fast it goes.</summary>
        public Stretch(Clip clip, double from, double to, double pace)
        {
            Clip = clip;
            this.from = clip.Within(from);
            this.to = clip.Within(to);
            this.pace = pace;
        }

        /// <summary>Where in the clip he is, so many seconds after it began.</summary>
        public double After(double seconds) => from <= to ? Math.Min(to, from + seconds * pace) : Math.Max(to, from - seconds * pace);
    }
}
