using System;
using System.Linq;

namespace RealmRun
{
    /// <summary>The stone hall: its floor, walls, pillars, platforms and fire.</summary>
    sealed class StoneScenery : Scenery
    {
        const double FlameOut = 0.318,
            FlameUp = 0.44,
            PillarTop = 5.9,
            PillarTall = 8.8;

        static readonly ItemLooks things = new ItemLooks(
            new BarrierLook(StoneParts.Barrier),
            new BeamLook(StoneParts.Beam, StoneParts.Post),
            new StoneSawLook(),
            new StoneSlabLook(),
            new BoulderLook(),
            new WreckingBallLook(),
            new RamLook(),
            new SpikesLook(),
            new DartsLook(),
            new FireJetsLook(),
            new PortcullisLook(),
            new WeakFloorLook()
        );

        readonly Paving paving;
        readonly (int Side, double D)[] frames; // what stands out from a wall, as high as a RamFrame
        readonly double[] rails;
        internal override ItemLooks Things => things;

        public StoneScenery(Course course)
            : base(course)
        {
            paving = new Paving(course, StoneParts.Ground, StoneParts.Void, StoneParts.Dressed, StoneParts.Lip);
            frames = course
                .Items.OfType<Ram>()
                .Select(r => (r.Side, r.D))
                .Concat(course.Items.OfType<Darts>().Select(t => (t.Side, t.D + t.Len / 2)))
                .ToArray();
            rails = course.Items.OfType<Portcullis>().Select(g => g.D).ToArray();
        }

        public override void Draw(Pen pen, double a, double b, double time)
        {
            paving.Floor(pen, a, b);
            Walls(pen, a, b, time);
            paving.Steps(pen, a, b);
        }

        static double Every(double from, double step) => Math.Ceiling(from / step) * step;

        // Over a ram or a slab with darts it stands on the frame, so that nothing comes out through it, and the rail of a gate takes its place. Gives back where it stands along the hall, or nothing if there is none
        double? Pillar(Pen pen, int side, double d, double turn)
        {
            double foot = 0,
                tall = 1;
            foreach (double rail in rails)
                if (Math.Abs(rail - d) < PortcullisLook.Ledge)
                    return null;
            foreach (var frame in frames)
                if (frame.Side == side && Math.Abs(frame.D - d) < RamLook.Ledge * 2)
                {
                    d = Maths.Clamp(d, frame.D - RamLook.Ledge, frame.D + RamLook.Ledge);
                    tall = (PillarTop - RamLook.Top) / PillarTall;
                    foot = PillarTop * (1 - tall);
                }
            pen.Put(StoneParts.Pillar, side * Edges.Room, foot, -d, 1, tall, 1, 0, turn);
            return d;
        }

        void Walls(Pen pen, double a, double b, double time)
        {
            for (int k = -1; k < 2; k += 2)
            {
                double x = k * Edges.Room,
                    turn = k > 0 ? 0 : Math.PI;
                for (double d = Every(a - 2.5, 5); d < b + 2.5; d += 5)
                {
                    int n = (int)Math.Round(d / 5);
                    pen.Put(StoneParts.Wall, x, 0, -d, 1, 1, 1, 0, turn);
                    pen.Put(StoneParts.Cornice, x, 0, -d, 1, 1, 1, 0, turn);
                    double? post = Pillar(pen, k, d + 2.5, turn);
                    var open = paving.Ground.Across(d);
                    if (open.Count > 0 && (k < 0 ? open[0].From < -Edges.Room + 0.1 : open[open.Count - 1].To > Edges.Room - 0.1))
                        pen.Put(StoneParts.Skirting, x, 0, -d, 1, 1, 1, 0, turn);
                    bool torch = (n + (k > 0 ? 1 : 0)) % 2 == 0;
                    if (torch && post is double at)
                    {
                        double flick = 1 + Math.Sin(time * 13 + n * 2.1) * 0.10 + Math.Sin(time * 21 + n) * 0.06;
                        pen.Put(StoneParts.Torch, x - k * 0.18, 3.3, -at, 1, 1, 1, 0, turn);
                        pen.Put(
                            Parts.Flame,
                            x - k * (0.18 + FlameOut),
                            3.3 + FlameUp,
                            -at,
                            1.05,
                            flick * 1.1,
                            1.05,
                            0,
                            time * 2 + n,
                            0,
                            0xffffff,
                            1
                        );
                    }
                    else if (!torch && n % 4 != 0)
                        pen.Put(StoneParts.Banner, x, 4.7, -d, 1, 1, 1, 0, turn);
                    if ((n + (k > 0 ? 3 : 0)) % 6 == 0)
                        pen.Put(StoneParts.Beast, k * (Edges.Room + 0.42), 5.9, -d, 0.75, 0.75, 0.75, 0, k * -0.5);
                }
            }
        }
    }
}
