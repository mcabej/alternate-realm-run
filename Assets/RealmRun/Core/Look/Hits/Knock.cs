using System;

namespace RealmRun
{
    /// <summary>A hit knocks the camera out of its place, and it springs back before the next one matters.</summary>
    sealed class Knock
    {
        const double Stiff = 900,
            Damped = 27; // it swings past once, and is still within a quarter of a second

        double side,
            up,
            roll,
            zoom; // metres, metres, radians, degrees
        double sideGoes,
            upGoes,
            rollGoes,
            zoomGoes; // how fast each changes

        /// <summary>To its own right.</summary>
        public double Side => side;
        public double Up => up;

        /// <summary>Radians.</summary>
        public double Roll => roll;

        /// <summary>Degrees it sees less of the hall.</summary>
        public double Zoom => zoom;

        public void Clear() => side = up = roll = zoom = sideGoes = upGoes = rollGoes = zoomGoes = 0;

        /// <summary>Of two at once it feels the hardest.</summary>
        public void Hit(double side, double up, double roll, double zoom)
        {
            this.side = Hardest(this.side, side);
            this.up = Hardest(this.up, up);
            this.roll = Hardest(this.roll, roll);
            this.zoom = Hardest(this.zoom, zoom);
            sideGoes = upGoes = rollGoes = zoomGoes = 0;
        }

        static double Hardest(double a, double b) => Math.Abs(a) > Math.Abs(b) ? a : b;

        public void Settle(FrameTime time)
        {
            double left = time.Tick > 0 ? time.Real : time.Real * 0.15; // while everything holds still it hangs there
            while (left > 1e-9)
            {
                double dt = Math.Min(left, 1 / 120.0);
                left -= dt;
                Spring(ref side, ref sideGoes, dt);
                Spring(ref up, ref upGoes, dt);
                Spring(ref roll, ref rollGoes, dt);
                Spring(ref zoom, ref zoomGoes, dt);
            }
        }

        static void Spring(ref double off, ref double goes, double dt)
        {
            goes -= (off * Stiff + goes * Damped) * dt;
            off += goes * dt;
        }
    }
}
