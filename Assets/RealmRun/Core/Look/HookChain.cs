using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The hook on its chain, for the moment it flies out to whoever it caught.</summary>
    sealed class HookChain
    {
        double left;
        Vec caught;

        /// <summary>It is out, and not in his hand.</summary>
        public bool Out => left > 0;

        public void Clear() => left = 0;

        /// <summary>at: metres across, up and down the hall.</summary>
        public void Throw(Vec at)
        {
            left = 0.12;
            caught = at;
        }

        public void Pass(double dt) => left = Math.Max(0, left - dt);

        /// <summary>f: he who threw it. The pen has to be where he stands.</summary>
        public void Draw(Pen pen, Runner you, Person f)
        {
            var way = new Vec(caught.X - you.X, 0, -(caught.Z - you.D));
            double n = Math.Max(0.5, Hypot(way.X, way.Z));
            f.AimRight = way * (1 / n);
            f.HandRight = pen.Base.Apply(0.28, 1.25, -0.42);
            f.EdgeRight = f.Body.Turn(new Vec(0, -1, 0));
            f.HoldRight = 1;
            f.Near = false;
            f.Right = null;
            f.TrailRight = false;
            pen.Home();
            double turn = Math.Atan2(way.X, way.Z),
                reach = Math.Max(0.3, n - 0.6);
            int links = Math.Max(1, (int)Math.Round(reach));
            for (int i = 0; i < links; i++)
            {
                double k = 0.4 + (i + 0.5) * reach / links;
                pen.Put(Parts.Chain, you.X + way.X / n * k, you.Y + 1.15, -you.D + way.Z / n * k, 2, 2, reach / links, 0, turn);
            }
            pen.Put(Parts.Hook, you.X + way.X / n * (n - 0.35), you.Y + 1.15, -you.D + way.Z / n * (n - 0.35), 1, 1, 1, 0, turn);
        }
    }
}
