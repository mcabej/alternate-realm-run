using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The light a blade leaves through whoever it cut: it runs along the cut, and then the cut closes behind it.</summary>
    sealed class CutLight
    {
        const double Lasts = 0.2;

        Vec from,
            to;
        double age = Lasts,
            along,
            wide;
        int color;

        public void Clear() => age = Lasts;

        /// <summary>middle: where it went through him. way: where it went, of length 1. Of two you see the longest, and every cut gets shorter as it closes.</summary>
        public void Cut(Vec middle, Vec way, double length, double along, int color)
        {
            double left = Hypot(to.X - from.X, to.Y - from.Y, to.Z - from.Z) * Math.Max(0, 1 - age / Lasts);
            if (length <= left)
                return;
            from = middle - way * (length * 0.5);
            to = middle + way * (length * 0.5);
            wide = 0.09 + length * 0.035;
            this.along = along;
            this.color = color;
            age = 0;
        }

        public void Draw(Pen pen, FrameTime time)
        {
            double t = age / Lasts;
            if (t >= 1)
                return;
            age += time.Real;
            from.Z -= along * time.Tick;
            to.Z -= along * time.Tick;
            var half = (to - from) * (0.5 * Math.Min(1, 0.55 + t * 3));
            var middle = from + (to - from) * Lerp(0.4, 0.6, t);
            double thin = 1 - t * t;
            Side(pen, middle, half, thin);
            Side(pen, middle, half * -1, thin);
        }

        // Brightest in the middle, and both ends run out into nothing
        void Side(Pen pen, Vec middle, Vec half, double thin)
        {
            var past = middle - half * 0.06;
            pen.Needle(middle + half, past, wide * 2 * thin, color, thin);
            pen.Needle(middle + half * 0.9, past, wide * 0.7 * thin, 0xffffff, 1);
        }
    }
}
