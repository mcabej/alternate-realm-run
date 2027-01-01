using System;

namespace RealmRun
{
    /// <summary>A lane worn deep into the floor of an old wood: a bank on either side, trees on top of it, and wisps that hang over the way.</summary>
    sealed class ForestScenery : Scenery
    {
        const double Long = 5; // metres to a bank

        static readonly ItemLooks things = new ItemLooks(
            new BarrierLook(ForestParts.Log),
            new BeamLook(ForestParts.Bough, ForestParts.Stake),
            new ForestSawLook(),
            new ForestSlabLook(),
            new WolfLook()
        );

        static readonly (Model Trunk, Model Crown)[] trees =
        {
            (ForestParts.TreeA, null),
            (ForestParts.TreeB, ForestParts.CrownB),
            (ForestParts.TreeC, null),
            (ForestParts.TreeD, ForestParts.CrownD),
        };

        readonly Paving paving;
        internal override ItemLooks Things => things;

        public ForestScenery(Course course)
            : base(course)
        {
            paving = new Paving(course, ForestParts.Floor, ForestParts.Depths, ForestParts.Rock, ForestParts.Brink);
        }

        public override void Draw(Pen pen, double a, double b, double time)
        {
            paving.Floor(pen, a, b);
            paving.Steps(pen, a, b);
            for (int side = -1; side < 2; side += 2)
            {
                for (int n = (int)Math.Ceiling(a / Long - 0.5); n * Long < b + Long / 2; n++)
                    Side(pen, side, n);
                Wisps(pen, side, a, b, time);
            }
        }

        // The same every time he comes by, and no two alike
        static double Any(int side, int n, double k)
        {
            double s = Math.Sin(n * 12.9898 + side * 4.1414 + k * 78.233) * 43758.5453;
            return s - Math.Floor(s);
        }

        void Side(Pen pen, int side, int n)
        {
            double Some(double k) => Any(side, n, k);
            double x = side * Edges.Room,
                d = n * Long,
                turn = side > 0 ? 0 : Math.PI;
            pen.Put(Some(1) < 0.5 ? ForestParts.BankA : ForestParts.BankB, x, 0, -d, 1, 1, 1, 0, turn);
            if (Some(2) < 0.4)
                pen.Put(Some(3) < 0.5 ? ForestParts.RootsA : ForestParts.RootsB, x, 0, -d, 1, 1, 1, 0, turn);
            var (trunk, crown) = trees[(int)(Some(4) * trees.Length)];
            double tx = x + side * (2.2 + Some(5) * 2.2),
                td = d + (Some(6) - 0.5) * 3,
                spin = Some(7) * Math.PI * 2,
                tall = 0.9 + Some(8) * 0.35;
            pen.Put(trunk, tx, 3.7, -td, tall, tall, tall, 0, spin);
            if (crown != null)
                pen.Put(crown, tx, 3.7, -td, tall, tall, tall, 0, spin);
            pen.Put(ForestParts.Fern, x + side * (0.5 + Some(9)), 3.75, -(d + 1), 1.3, 1.3, 1.3, 0, spin);
            Undergrowth(pen, side, d - 1 + Some(10), Some(11), spin);
            Undergrowth(pen, side, d + 1 + Some(12), Some(13), spin + 2);
        }

        // At the foot of the bank, where there is ground to grow on
        void Undergrowth(Pen pen, int side, double d, double kind, double spin)
        {
            double x = side * (Edges.Room - 0.28);
            if (!paving.Ground.Across(d).Exists(g => g.From < x && g.To > x))
                return;
            var plant =
                kind < 0.45 ? ForestParts.Fern
                : kind < 0.6 ? ForestParts.Reed
                : kind < 0.8 ? ForestParts.Shrooms
                : null;
            if (plant != null)
                pen.Put(plant, x, 0, -d, 0.8, 0.8, 0.8, 0, spin);
        }

        static void Wisps(Pen pen, int side, double a, double b, double time)
        {
            for (int n = (int)Math.Floor(a / Torches.Apart) - 1; Torches.At(side, n) < b; n++)
            {
                double t = time + n * 2.1 + side,
                    breath = 1 + Math.Sin(t * 2.3) * 0.12;
                pen.Put(
                    Parts.Flame,
                    side * Torches.Out + Math.Sin(t * 0.9) * 0.15,
                    Torches.Up - 0.5 + Math.Sin(t * 1.4) * 0.18,
                    -Torches.At(side, n),
                    1.2 * breath,
                    1.1 * breath,
                    1.2 * breath,
                    0,
                    time + n,
                    0,
                    0xffffff,
                    1
                );
            }
        }
    }
}
