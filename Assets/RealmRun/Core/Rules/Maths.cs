using System;

namespace RealmRun
{
    /// <summary>Small sums shared by the rules and the drawing.</summary>
    public static class Maths
    {
        public static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));

        public static double Lerp(double a, double b, double k) => a + (b - a) * k;

        public static double Ease(double v, double to, double rate, double dt) => v + (to - v) * (1 - Math.Exp(-rate * dt));

        public static double Smooth(double k)
        {
            k = Clamp(k, 0, 1);
            return k * k * (3 - 2 * k);
        }

        public static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);

        public static double Hypot(double x, double y, double z) => Math.Sqrt(x * x + y * y + z * z);
    }
}
