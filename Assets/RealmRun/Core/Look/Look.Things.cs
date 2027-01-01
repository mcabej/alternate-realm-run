using System;

namespace RealmRun
{
    /// <summary>What stands on a course. Each kind is drawn by a class of its own.</summary>
    public sealed partial class Look
    {
        const double Quarter = Math.PI / 2;

        static readonly ItemLooks everywhere = new ItemLooks(new ArenaLook(), new PowerGateLook());

        /// <summary>How a kind of Item is drawn in this realm: as a danger or a creature of its own, or as it is everywhere. Null if it cannot be.</summary>
        internal static ItemLook LookOf(Realm realm, Scenery scenery, Type kind) =>
            scenery.Things.For(kind) ?? realm.LookOf(kind) ?? everywhere.For(kind);

        void Thing(Run s, Item i)
        {
            var look =
                LookOf(s.Realm, scenery, i.GetType())
                ?? throw new InvalidOperationException(
                    $"{s.Realm.GetType().Name} has no look for a {i.GetType().Name}: its Creature is not in the Cast, or it is a danger the Scenery does not draw"
                );
            look.Draw(this, s, i);
        }

        internal void Flat(Part part, double x, double y, double d, double w, double l, int color, double glow = 1) =>
            Pen.Put(part, x, y, -d, w, l, 1, -Quarter, 0, 0, color, glow); // a picture on the floor

        internal void Circle(double d, bool boss) =>
            Flat(Parts.Sigil, 0, 0.03, d + 1.9, boss ? 8 : 6.4, boss ? 8 : 6.4, 0x8a5cff, boss ? 1 : 0.7);
    }
}
