using System;

namespace RealmRun
{
    /// <summary>One moment of a clip, that he stays in and breathes.</summary>
    sealed class Sway
    {
        public readonly Clip Clip;
        readonly double at,
            by,
            quick;

        /// <summary>at: seconds into the clip. by: how far he goes to both sides of it. quick: how fast, in radians a second.</summary>
        public Sway(Clip clip, double at, double by, double quick)
        {
            Clip = clip;
            clip.Within(at - Math.Abs(by));
            clip.Within(at + Math.Abs(by));
            this.at = at;
            this.by = by;
            this.quick = quick;
        }

        /// <summary>Where in the clip he is, so many seconds after he got there.</summary>
        public double After(double seconds) => at + Math.Sin(seconds * quick) * by;
    }
}
