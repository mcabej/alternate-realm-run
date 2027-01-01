using System;

namespace RealmRun
{
    /// <summary>How loud everything is against everything else.</summary>
    public static class Mixer
    {
        /// <summary>Everything, and what loops, in decibels. A whole run comes out near -18 LUFS, which is right for a phone, with room left for the loudest blow.</summary>
        public const double Master = -2.5,
            LoopMix = -2.5;

        /// <summary>How loud each bus is, in decibels.</summary>
        public static readonly double[] Mix = { 0, 0, -1, -2, -1, 0 };

        /// <summary>How much of a duck each bus takes. Blows and threats never move: you play by them.</summary>
        public static readonly double[] Gives = { 0, 0, 0.25, 0.7, 1, 0 };

        /// <summary>The same for the music, and for what loops.</summary>
        public const double MusicGives = 0.55,
            LoopsGive = 1;

        public static double Gain(double decibels) => Math.Pow(10, decibels / 20);
    }
}
