using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>
    /// How you see where a blow will pass that you cannot parry. The weapon has gone black and drinks the light, and whatever is loose in its
    /// way goes with it: threads of light, and the stones on the floor. Traps shake those loose as well. There is never a mark painted on anything.
    /// </summary>
    static class Eclipse
    {
        const double Flow = 1.9, // how many times a second a thread is drawn in
            Apart = 0.36, // metres from one stone to the next
            Soft = 0.5; // metres in which the dark on the floor runs out

        public const int Stone = 0x66656a;

        /// <summary>Light all through it runs together at this spot.</summary>
        public static void DrawInto(Look look, Swath way, Vec mouth, int threads, double time, double strength)
        {
            for (int i = 0; i < threads; i++)
            {
                var from = Start(way, i, time, out double t);
                Thread(look, from, mouth, t, strength);
            }
        }

        /// <summary>Light all through it runs this way, side by side.</summary>
        public static void DrawAlong(Look look, Swath way, Vec flow, int threads, double time, double strength)
        {
            for (int i = 0; i < threads; i++)
            {
                var from = Start(way, i, time, out double t);
                Thread(look, from, from + flow, t, strength);
            }
        }

        /// <summary>The stones in it come off the floor, and the floor goes dark. part: 0 they lie there, 1 it is about to land.</summary>
        public static void Lift(Look look, Swath way, double part, double time)
        {
            double far = Length(way.Along),
                wide = Length(way.Across);
            look.Pen.Put(
                Parts.Shade,
                way.Middle.X,
                way.Middle.Y + 0.05,
                way.Middle.Z,
                wide + Soft * 2,
                far + Soft * 2,
                1,
                -Math.PI / 2,
                -Math.Atan2(way.Along.X, -way.Along.Z),
                0,
                0,
                Math.Min(1, part * 3)
            );
            // every stone has its own place on the floor, so they do not slide along when he aims somewhere else
            double x = way.Middle.X,
                z = way.Middle.Z,
                reachX = (Math.Abs(way.Along.X) + Math.Abs(way.Across.X)) / 2,
                reachZ = (Math.Abs(way.Along.Z) + Math.Abs(way.Across.Z)) / 2;
            for (int i = Cell(x - reachX); i <= Cell(x + reachX); i++)
            for (int j = Cell(z - reachZ); j <= Cell(z + reachZ); j++)
            {
                if (Dice(i, j) < 0.3)
                    continue;
                var spot = new Vec((i + Dice(i, j + 0.1)) * Apart, way.Middle.Y, (j + Dice(i, j + 0.2)) * Apart);
                double inside = Math.Min(
                    far / 2 - Math.Abs(Vec.Dot(spot - way.Middle, way.Along)) / far,
                    wide / 2 - Math.Abs(Vec.Dot(spot - way.Middle, way.Across)) / wide
                );
                if (inside > 0)
                    Rise(look, spot, Dice(i, j + 0.3), part * Math.Min(1, inside / 0.15), time);
            }
        }

        // light: from 0 to 1. The light ones go first, and furthest
        static void Rise(Look look, Vec at, double light, double part, double time)
        {
            double up = Smooth(Clamp(part * 1.5 - (1 - light) * 0.5, 0, 1)) * (0.25 + 0.85 * light),
                size = 0.07 + 0.3 * (1 - light) * (1 - light),
                spin = (time * (1.2 + 2.6 * light) + light * 40) * Math.Min(1, up * 4);
            look.Pen.Put(
                Parts.Rubble,
                at.X,
                at.Y + 0.06 + up + Math.Sin(spin * 1.9) * 0.03 * up,
                at.Z,
                size,
                size * 0.7,
                size,
                spin * 0.6,
                light * 6 + spin * 0.4,
                spin,
                Stone
            );
        }

        static int Cell(double metres) => (int)Math.Floor(metres / Apart);

        // Where a thread sets out from, somewhere else each time. t: how far it has got, from 0 to 1
        static Vec Start(Swath way, int i, double time, out double t)
        {
            double turns = time * Flow + Dice(i, 3);
            int turn = (int)Math.Floor(turns);
            t = turns - turn;
            return way.At(Dice(i, turn * 3 + 4) - 0.5, Dice(i, turn * 3 + 5) - 0.5, Dice(i, turn * 3 + 6) - 0.5);
        }

        // It is pulled harder the nearer it gets, and it is gone before it is there
        static void Thread(Look look, Vec from, Vec to, double t, double strength)
        {
            double head = Math.Pow(t, 1.8) * 0.92,
                tail = Math.Pow(Math.Max(0, t - 0.22), 1.8) * 0.92;
            look.Needle(from + (to - from) * tail, from + (to - from) * head, 0.15, Palette.Corona, strength * Math.Sin(t * Math.PI));
        }

        static double Length(Vec v) => Math.Sqrt(Vec.Dot(v, v));

        // Always the same number between 0 and 1 for these two, so nothing moves while the game is paused
        static double Dice(int i, double n)
        {
            double v = Math.Sin(i * 127.1 + n * 311.7) * 43758.5453;
            return v - Math.Floor(v);
        }
    }
}
