using System;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>
    /// The sides of a course as they are drawn. The rules let his middle reach HalfWidth. The sides stand further out, so all of him fits,
    /// and whatever reaches HalfWidth is drawn up to them.
    /// </summary>
    public static class Edges
    {
        internal const double Spare = 0.7;
        public const double Room = HalfWidth + Spare;

        /// <summary>Beyond the side of a floor that just ends there.</summary>
        internal static bool Past(Realm realm, double x) => !realm.Walled && Math.Abs(x) > Room;

        internal static bool AtSide(double x) => Math.Abs(x) > HalfWidth - 0.01;

        /// <summary>No further out than somebody can lie.</summary>
        internal static double Within(double x) => Maths.Clamp(x, -Room + 0.3, Room - 0.3);

        internal static double ToSide(double x) => AtSide(x) ? Math.Sign(x) * Room : x;

        internal static void Sides(double from, double to, out double w, out double x)
        {
            double m = ToSide(from),
                n = ToSide(to);
            w = n - m;
            x = (m + n) / 2;
        }
    }
}
