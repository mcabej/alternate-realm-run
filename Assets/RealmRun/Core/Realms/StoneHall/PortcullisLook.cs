using System;

namespace RealmRun
{
    /// <summary>The gate, the rails it runs in, and the beam its chains hang from.</summary>
    sealed class PortcullisLook : ItemLook<Portcullis>
    {
        /// <summary>A pillar would stand in the way of its rail, and has to go if it is this near.</summary>
        internal const double Ledge = 0.95;

        const double ChainAt = 2.6; // from the middle, where its two chains are

        protected override void Draw(Cast cast, Pen pen, Run s, Portcullis gate)
        {
            pen.Home();
            double z = -gate.D,
                up = gate.Up,
                shaken = gate.Falls ? Math.Sin(s.Time * 60) * 0.018 : 0;
            pen.Put(TrapParts.Gantry, 0, WreckingBall.Hook, z);
            pen.Put(TrapParts.GateRail, Edges.Room, 0, z);
            pen.Put(TrapParts.GateRail, -Edges.Room, 0, z, 1, 1, 1, 0, Math.PI);
            pen.Flat(Parts.Shade, 0, 0.05, gate.D, Edges.Room * 2, 2.4, 0, 1 - up / Portcullis.Open * 0.5);
            pen.Put(TrapParts.Portcullis, 0, up + shaken, z, 1, 1, 1, 0, 0, 0, 0xffffff, gate.Falls ? 0.6 : 0);
            // the chains would go right through the camera
            if (gate.D < s.You.D - 3)
                return;
            double top = up + Portcullis.Tall,
                long_ = WreckingBall.Hook - top;
            int n = Math.Max(1, (int)Math.Round(long_));
            for (int side = -1; side < 2; side += 2)
            for (int k = 0; k < n; k++)
                pen.Put(TrapParts.ChainLinks, side * ChainAt, WreckingBall.Hook - k * long_ / n, z, 1, long_ / n);
        }

        protected override void Sprung(Debris debris, CameraWork camera, Portcullis gate, GameEvent e)
        {
            if (!gate.Shut)
            {
                camera.Shake(0.1);
                return;
            }
            for (double x = -3; x <= 3; x += 1.5)
                debris.Dust(x, 0, e.Z, 5, 3, 0, 0.22);
            camera.Shake(0.22);
        }
    }
}
