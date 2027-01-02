using System;

namespace RealmRun
{
    /// <summary>A way to walk, and how far it takes him, so that his paws stay where he puts them.</summary>
    sealed class Gait
    {
        public readonly Clip Clip;

        /// <summary>Metres to one round of it, when his Size is 1.</summary>
        public readonly double Stride;

        public Gait(Clip clip, double stride)
        {
            Clip = clip;
            Stride = stride;
        }

        /// <summary>Where in the clip he is after so many rounds.</summary>
        public double After(double rounds) => (rounds - Math.Floor(rounds)) * Clip.Length;
    }
}
