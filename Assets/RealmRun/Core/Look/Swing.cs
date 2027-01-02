using System;

namespace RealmRun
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

        /// <summary>Where the point of his weapon is when he is wound up: to his right, up and ahead, when his Size is 1.</summary>
        public readonly Vec Point;

        /// <summary>Both hands on it.</summary>
        public bool Two;

        /// <summary>He is in the air until it lands, as long as the rules keep him there.</summary>
        public bool Springs;

        /// <summary>Metres he throws himself at you with it, whatever his Size is.</summary>
        public double Reach = 0.35;

        public Swing(Clip clip, int from, double starts, double wound, double lands, double ends, Vec point)
        {
            Clip = clip;
            From = from;
            Starts = clip.Within(starts);
            Wound = clip.Within(wound);
            Lands = clip.Within(lands);
            Ends = clip.Within(ends);
            Point = point;
        }

        /// <summary>at: 0 at the start, 1 wound up, 2 when it lands, 3 when the blade has stopped, and after that seconds.</summary>
        public double Time(double at) =>
            at < 1 ? Maths.Lerp(Starts, Wound, Math.Max(0, at))
            : at < 2 ? Maths.Lerp(Wound, Lands, at - 1)
            : at < 3 ? Maths.Lerp(Lands, Ends, at - 2)
            : Math.Min(Clip.Length, Ends + at - 3);

        /// <summary>From a point in a swing on to where the blade has stopped, fast at first, and then back up at the clip's own speed. takes: seconds until it has stopped.</summary>
        public static double Along(double from, double seconds, double takes)
        {
            double k = Math.Min(1, seconds / takes);
            return seconds < takes ? Maths.Lerp(from, 3, 1 - (1 - k) * (1 - k)) : 3 + (seconds - takes);
        }
    }
}
