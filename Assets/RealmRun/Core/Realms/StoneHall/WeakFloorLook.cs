using System;

namespace RealmRun
{
    /// <summary>The cracked slabs of a weak floor, and how they drop into the pit.</summary>
    sealed class WeakFloorLook : ItemLook<WeakFloor>
    {
        const double Pull = 24,
            Bottom = -6, // below this the pit hides them
            Spread = 0.28; // seconds between the first slab that goes and the last

        protected override void Draw(Cast cast, Pen pen, Run s, WeakFloor floor)
        {
            pen.Home();
            Edges.Sides(floor.From, floor.To, out double w, out double x);
            int across = Math.Max(1, (int)Math.Round(w)),
                along = Math.Max(1, (int)Math.Round(floor.Len));
            double wide = w / across,
                deep = floor.Len / along;
            if (floor.Warns)
                Eclipse.Lift(pen, Swath.Floor(x, 0, floor.D, w, floor.Len), 0.6 * floor.Warning, s.Time);
            for (int j = 0; j < along; j++)
            for (int i = 0; i < across; i++)
            {
                double odd = Odd(i, j, floor.D),
                    falls = floor.Falling - Spread * odd,
                    y =
                        -0.03 * floor.Warning * odd
                        + (floor.Warns ? Math.Sin(s.Time * (38 + 20 * odd) + odd * 40) * 0.022 * floor.Warning : 0),
                    lean = 0;
                if (falls > 0)
                {
                    y -= Pull * falls * falls / 2;
                    lean = (odd - 0.5) * 5 * falls;
                }
                if (y > Bottom)
                    pen.Put(
                        TrapParts.WeakSlab,
                        x - w / 2 + (i + 0.5) * wide,
                        y,
                        -(floor.D + (j + 0.5) * deep),
                        wide,
                        1,
                        deep,
                        lean,
                        (int)(odd * 4) * Math.PI / 2,
                        lean * 0.6,
                        0xffffff,
                        floor.Warning
                    );
            }
        }

        // Always the same number from 0 to 1 for one slab
        static double Odd(int i, int j, double d)
        {
            double v = Math.Sin(i * 127.1 + j * 311.7 + Math.Floor(d) * 7.3) * 43758.5453;
            return v - Math.Floor(v);
        }

        protected override void Stir(Cast cast, Debris debris, CameraWork camera, Run s, WeakFloor floor)
        {
            if (!floor.Warns)
                return;
            double k = s.Time * 3.7 % 1;
            debris.Trail(
                floor.From + (floor.To - floor.From) * k,
                0,
                floor.D + floor.Len * (s.Time * 2.3 % 1),
                aSecond: 45,
                tick: cast.Time.Tick,
                up: 2.5,
                back: 0,
                size: 0.16
            );
        }

        protected override void Sprung(Debris debris, CameraWork camera, WeakFloor floor, GameEvent e)
        {
            // here and there, or it stands in rows
            int puffs = (int)((floor.To - floor.From) * floor.Len / 3);
            for (int n = 0; n < puffs; n++)
                debris.Dust(
                    floor.From + (floor.To - floor.From) * Odd(n, 0, floor.D),
                    0,
                    floor.D + floor.Len * (n + Odd(n, 1, floor.D)) / puffs,
                    2,
                    2.5,
                    0,
                    0.24
                );
            camera.Shake(0.28);
        }
    }
}
