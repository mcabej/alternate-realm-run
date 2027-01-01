using System;

namespace RealmRun
{
    /// <summary>Every cut: its clip, and when it winds up, lands and stops.</summary>
    public sealed partial class Look
    {
        /// <summary>A cut in a clip, in seconds: where it starts, where he is wound up, where it lands and where the blade has stopped.</summary>
        sealed class Swing
        {
            // From: 1 his right, -1 his left
            public readonly Clip Clip;
            public readonly double Starts,
                Wound,
                Lands,
                Ends;
            public readonly int From;

            // both hands on it, and where the point of it is when he is wound up: to his right, up and ahead
            public bool Two;
            public Vec Point;

            public Swing(Clip clip, int from, double starts, double wound, double lands, double ends)
            {
                Clip = clip;
                From = from;
                Starts = starts;
                Wound = wound;
                Lands = lands;
                Ends = ends;
            }

            /// <summary>at: 0 at the start, 1 wound up, 2 when it lands, 3 when the blade has stopped, and after that seconds.</summary>
            public double Time(double at) =>
                at < 1 ? Maths.Lerp(Starts, Wound, Math.Max(0, at))
                : at < 2 ? Maths.Lerp(Wound, Lands, at - 1)
                : at < 3 ? Maths.Lerp(Lands, Ends, at - 2)
                : Math.Min(Clips.LengthOf(Clip), Ends + at - 3);
        }

        static readonly Swing slashRight = new Swing(Clip.Slash, 1, 0, 0.29, 0.42, 0.54) { Point = new Vec(0.91, 2.11, 0.1) },
            slashLeft = new Swing(Clip.Slash, -1, 0.62, 0.86, 1.04, 1.12) { Point = new Vec(-0.25, 1.86, -0.43) },
            overhead = new Swing(Clip.Overhead, 1, 0, 0.42, 0.54, 0.65) { Point = new Vec(0.12, 2.39, -0.23) },
            rising = new Swing(Clip.Rising, 1, 0, 0.17, 0.25, 0.33) { Point = new Vec(0.58, 0.85, -1.03) },
            sweep = new Swing(Clip.Sweep, -1, 0, 0.17, 0.25, 0.33) { Point = new Vec(0.44, 1.04, -0.35) },
            spin = new Swing(Clip.Spin, 1, 0.1, 0.52, 0.67, 0.79) { Point = new Vec(-0.8, 1.48, 0.4) },
            slam = new Swing(Clip.Slam, 1, 0, 0.50, 0.74, 0.83) { Two = true, Point = new Vec(0.06, 2.56, -0.6) },
            leap = new Swing(Clip.Leap, 1, 0.3, 0.96, 1.25, 1.33) { Point = new Vec(-0.32, 2.3, -1.04) },
            pounce = new Swing(Clip.Leap, 1, 0.1, 0.46, 1.25, 1.33) { Point = new Vec(-0.32, 2.3, -1.04) }, // leap starts in the air, pounce on his feet
            pairRight = new Swing(Clip.Pair, 1, 0, 0.23, 0.38, 0.46) { Point = new Vec(0.1, 2.25, -0.1) },
            pairLeft = new Swing(Clip.Pair, -1, 0.42, 0.50, 0.67, 0.75) { Point = new Vec(0.13, 1.9, -0.19) },
            pairThrust = new Swing(Clip.Pair, 1, 0.8, 1.10, 1.23, 1.30) { Point = new Vec(0.3, 1.05, 0.81) },
            kesaLeft = new Swing(Clip.KesaLeft, 1, 0, 0.19, 0.56, 0.75) { Two = true, Point = new Vec(0.80, 2.23, -0.43) },
            kesaRight = new Swing(Clip.KesaRight, -1, 0, 0.02, 0.23, 0.45) { Two = true, Point = new Vec(-0.34, 2.05, -0.74) }, // down through the shoulder, to his left and to his right
            lowLeft = new Swing(Clip.LowLeft, 1, 0, 0.30, 0.66, 0.80) { Two = true, Point = new Vec(1.43, 1.11, -0.24) },
            levelRight = new Swing(Clip.LevelRight, -1, 0, 0.15, 0.45, 0.62) { Two = true, Point = new Vec(-1.32, 0.89, 0.02) },
            kiri = new Swing(Clip.Kiri, 1, 0, 0.25, 0.62, 0.79) { Two = true, Point = new Vec(0.06, 2.47, -0.32) },
            kiriage = new Swing(Clip.Kiriage, 1, 0.1, 0.45, 0.76, 0.92) { Two = true, Point = new Vec(0.84, 0.10, 0.30) },
            cross = new Swing(Clip.Cross, 1, 0, 0.33, 0.47, 0.58) { Point = new Vec(0.16, 1.8, -1.05) };
        static readonly Swing[] cutLeftward =  { slashRight, overhead },
            cutRightward =  { sweep, slashLeft },
            twoLeftward =  { kesaLeft, lowLeft },
            twoRightward =  { levelRight, kesaRight }; // his cuts to either side, taking turns. They have to stand below the swings, or they are filled before those are
    }
}
