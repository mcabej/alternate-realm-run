using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What stands in the hall. Each kind is drawn by a class of its own in Look/Things, and this is the list of them.</summary>
    public sealed partial class Look
    {
        const double Quarter = Math.PI / 2;

        void ShadeUnder(double size) => Pen.Disc(Palette.Shade, 0, 0.02, 0, size, size, 0.02, Quarter);

        // One line for each kind of Item
        static readonly Dictionary<Type, ItemLook> things = new Dictionary<Type, ItemLook>
        {
            [typeof(Arena)] = new ArenaLook(),
            [typeof(Barrier)] = new BarrierLook(),
            [typeof(Beam)] = new BeamLook(),
            [typeof(Climber)] = new ClimberLook(),
            [typeof(Grunt)] = new GruntLook(),
            [typeof(Lancer)] = new LancerLook(),
            [typeof(PowerGate)] = new PowerGateLook(),
            [typeof(Saw)] = new SawLook(),
            [typeof(Shieldman)] = new ShieldmanLook(),
            [typeof(Slab)] = new SlabLook(),
        };

        void Thing(Run s, Item i) => things[i.GetType()].Draw(this, s, i);

        internal void Flat(Part part, double x, double y, double d, double w, double l, int color, double glow = 1) =>
            Pen.Put(part, x, y, -d, w, l, 1, -Quarter, 0, 0, color, glow); // a picture on the floor

        internal void Circle(Run s, double d, bool boss) =>
            Flat(Part.Sigil, 0, 0.03, d + 1.9, boss ? 8 : 6.4, boss ? 8 : 6.4, 0x8a5cff, boss ? 1 : 0.7);
    }
}
