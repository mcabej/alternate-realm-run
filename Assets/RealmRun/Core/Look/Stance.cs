using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Somebody on his feet, from one frame to the next.</summary>
    class Stance
    {
        // Pace: how fast he goes about. Steps: strides taken. MovedX, MovedD: how far he went this frame
        public double LastX = double.NaN,
            LastD = double.NaN,
            Sway,
            Pace,
            Steps,
            MovedX,
            MovedD;
        public readonly Moves Moves = new Moves();

        /// <summary>Metres to a stride. k: how big he is.</summary>
        public double Stride(double k) => Math.Max(1.7 * k, Pace * 0.55);

        public void GoTo(double x, double d, double k, double dt)
        {
            if (dt <= 0) // everything stands still for a hit, and he goes on the same way after it
                return;
            MovedX = double.IsNaN(LastX) ? 0 : x - LastX;
            MovedD = double.IsNaN(LastD) ? 0 : d - LastD;
            double far = Hypot(MovedX, MovedD);
            Pace = Ease(Pace, Math.Min(12, far / dt), 16, dt);
            Steps += far / Stride(k);
            Sway = Ease(Sway, Clamp(MovedX / dt * 0.03, -0.18, 0.18), 14, dt);
            LastX = x;
            LastD = d;
        }

        /// <summary>Whichever way he goes, he keeps facing you.</summary>
        public void Walk(Figure f)
        {
            bool aside = Math.Abs(MovedX) > Math.Abs(MovedD) * 1.4;
            var way = aside
                ? MovedX > 0
                    ? Clip.StrafeLeft
                    : Clip.StrafeRight
                : MovedD > 0
                    ? Clip.Back
                    : Clip.Jog;
            f.Play(way, (Steps - Math.Floor(Steps)) * Clips.LengthOf(way), 0.18);
            f.Planted = false;
        }
    }
}
