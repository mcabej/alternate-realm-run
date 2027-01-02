using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>
    /// Where somebody waits to fight you, others have tried it before you: what they fought with still stands in the floor along the sides, and
    /// the moon falls in on it. That is how you know from afar that you will have to stop there. A king has beaten more of them.
    /// </summary>
    sealed class LostBlades
    {
        const double Nearest = Tuning.HalfWidth + 0.3, // metres from the middle. His middle gets as far as HalfWidth, and his shoulder a hand further
            Furthest = Edges.Room - 0.24,
            Before = 2.5; // how far before the fight they begin

        // what it was, and how high its grip is when a good bit of it is in the floor
        static readonly (HeldModel Part, double Up)[] kinds =
        {
            (Parts.Greatsword, 0.95),
            (Parts.Saber, 0.88),
            (Parts.Sword, 1.0),
            (Parts.Greatsword, 0.8),
            (Parts.Cleaver, 0.52),
            (Parts.Saber, 0.95),
        };
        static readonly int[] worn = { 0xffffff, 0xcbb7a4, 0xe6e4e2, 0xb59c86 }; // steel, and the rust on it

        readonly struct Blade
        {
            public readonly HeldModel Part;
            public readonly double X,
                D,
                Up,
                Size,
                Lean,
                Tip,
                Turn;
            public readonly int Color;

            public Blade(int nth, double side, double d, double from, double grand)
            {
                double Dice(int k) => LostBlades.Dice(nth * 9 + k, from);
                var (part, up) = kinds[(int)(Dice(0) * kinds.Length)];
                Part = part;
                Size = grand * (1.15 + 0.9 * Dice(1) * Dice(7));
                Up = up * Size;
                X = side * Lerp(Nearest, Furthest, Dice(2));
                D = d;
                Lean = side * (0.12 * Dice(3) - 0.04); // a little: on one side is the wall, and on the other you
                Tip = (Dice(4) - 0.5) * 0.7;
                Turn = (Dice(5) - 0.5) * 1.6; // never with its edge straight to you, or there is next to nothing to see
                Color = worn[(int)(Dice(6) * worn.Length)];
            }
        }

        readonly Realm realm;
        readonly List<(Arena Arena, Blade[] Blades)> fights;

        public LostBlades(Course course, Realm realm)
        {
            this.realm = realm;
            fights = course.Items.OfType<Arena>().Select(a => (a, Around(a, course).ToArray())).ToList();
        }

        /// <summary>Those between a and b metres down the course.</summary>
        public void Draw(Pen pen, double a, double b, int tier)
        {
            pen.Home();
            foreach (var (arena, blades) in fights)
            {
                if (arena.D > b || arena.D + Beyond(arena) < a)
                    continue;
                pen.Put(Parts.Moonbeam, 0, 4.4, -(arena.D + 4.6), 5.6, 8.8, 1, 0, 0, -0.12, realm.Light(tier).Moon.Full.Hex, 1);
                foreach (var blade in blades)
                    Stand(pen, blade);
            }
        }

        static double Beyond(Arena arena) => arena.Boss ? 15 : 8;

        static IEnumerable<Blade> Around(Arena arena, Course course)
        {
            double apart = arena.Boss ? 0.65 : 0.85;
            int nth = 0;
            for (int side = -1; side < 2; side += 2)
            for (double d = -Before; d < Beyond(arena); d += apart)
            {
                if (Dice(++nth, arena.D + 0.5) < 0.25) // a gap here and there, or they look like a fence
                    continue;
                var blade = new Blade(nth, side, arena.D + d + Dice(nth, arena.D) * apart, arena.D, arena.Boss ? 1.35 : 1.1);
                if (course.FloorWithin(blade.X, blade.D) == 0 && !course.Solid(blade.X, blade.D))
                    yield return blade;
            }
        }

        // It went in with its point first, and broke the floor open there
        static void Stand(Pen pen, in Blade b)
        {
            pen.At(b.X, 0, b.D, b.Tip, 0, b.Lean);
            pen.Put(b.Part, 0, b.Up, 0, b.Size, b.Size, b.Size, Math.PI / 2, 0, b.Turn, b.Color);
            pen.Home();
            for (int i = 0; i < 3; i++)
            {
                double way = b.Turn * 7 + i * 2.1,
                    size = (0.06 + 0.035 * i) * b.Size,
                    off = 0.1 + 0.09 * i; // or they look like the foot of a stand
                pen.Put(
                    Parts.Rubble,
                    b.X + Math.Sin(way) * off,
                    size * 0.2,
                    -b.D + Math.Cos(way) * off,
                    size * 1.5,
                    size,
                    size * 1.2,
                    way * 0.1,
                    way,
                    0,
                    Eclipse.Stone
                );
            }
        }

        // Always the same number between 0 and 1 for these two
        static double Dice(int n, double from)
        {
            double v = Math.Sin(n * 127.1 + from * 3.117) * 43758.5453;
            return v - Math.Floor(v);
        }
    }
}
