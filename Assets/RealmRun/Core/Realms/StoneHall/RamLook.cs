using System;

namespace RealmRun
{
    /// <summary>A ram, the frame in the wall it comes out of, and how far it will reach.</summary>
    sealed class RamLook : ItemLook<Ram>
    {
        /// <summary>Of its frame: how high it is, and how far along the wall from its middle something as wide as a pillar still stands on it.</summary>
        internal const double Top = 2.42,
            Ledge = 0.68;

        const double Deep = 1.7, // how wide a stretch of the hall it strikes
            Peeps = 0.45; // how far it grinds out of the wall before it strikes

        protected override void Draw(Cast cast, Pen pen, Run s, Ram ram)
        {
            pen.Home();
            double turn = ram.Side > 0 ? 0 : Math.PI,
                wall = ram.Side * Edges.Room,
                end = ram.Side > 0 ? ram.From : ram.To,
                reach = Math.Abs(wall - end);
            pen.Put(TrapParts.RamFrame, wall, 0, -ram.D, 1, 1, 1, 0, turn);
            if (ram.Warns || ram.Out > 0)
                Eclipse.Lift(
                    pen,
                    Swath.Floor((wall + end) / 2, 0, ram.D - Deep / 2, reach, Deep),
                    ram.Warns ? 0.4 + 0.6 * ram.Warning : 1,
                    s.Time
                );
            double shaken = ram.Warns ? Math.Sin(s.Time * 70) * 0.02 : 0,
                far = ram.Shows(Peeps, reach);
            pen.Put(TrapParts.Ram, wall - ram.Side * (far - 0.05), 0, -ram.D + shaken, 1, 1, 1, 0, turn, 0, 0xffffff, ram.Warning);
        }

        protected override void Sprung(Debris debris, CameraWork camera, Ram ram, GameEvent e)
        {
            debris.Dust(e.X, 0.3, e.Z, 10, 4, 0, 0.2);
            debris.Dust(Math.Sign(ram.Side) * Edges.Room * 0.95, 1.2, e.Z, 10, 3, 0, 0.2);
            camera.Shake(0.14);
        }
    }
}
