using System;

namespace RealmRun
{
    /// <summary>What stands on a course. Each kind is drawn by a class of its own.</summary>
    public sealed partial class Look
    {
        const double Quarter = Math.PI / 2;

        static readonly ItemLooks everywhere = new ItemLooks(
            new ArenaLook(),
            new ClimberLook(),
            new GruntLook(),
            new LancerLook(),
            new PowerGateLook(),
            new ShieldmanLook()
        );

        /// <summary>How a kind of Item is drawn in this scenery: the realm's own way, or the one it has everywhere. Null if neither has one.</summary>
        internal static ItemLook LookOf(Scenery scenery, Type kind) => scenery.Things.For(kind) ?? everywhere.For(kind);

        void Thing(Run s, Item i)
        {
            var look =
                LookOf(scenery, i.GetType())
                ?? throw new InvalidOperationException($"{scenery.GetType().Name} has no look for a {i.GetType().Name}");
            look.Draw(this, s, i);
        }

        internal void Flat(Part part, double x, double y, double d, double w, double l, int color, double glow = 1) =>
            Pen.Put(part, x, y, -d, w, l, 1, -Quarter, 0, 0, color, glow); // a picture on the floor

        internal void Circle(double d, bool boss) =>
            Flat(Parts.Sigil, 0, 0.03, d + 1.9, boss ? 8 : 6.4, boss ? 8 : 6.4, 0x8a5cff, boss ? 1 : 0.7);
    }
}
