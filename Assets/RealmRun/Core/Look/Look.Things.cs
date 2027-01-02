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

        /// <summary>A thread of light, brightest at its head. However it lies, its flat side is to the camera.</summary>
        internal void Needle(Vec tail, Vec head, double wide, int color, double glow)
        {
            Vec way = head - tail,
                to = Shot.Position - head,
                side = Vec.Cross(to, way);
            double broad = Math.Sqrt(Vec.Dot(side, side)),
                seen = broad / Math.Sqrt(Vec.Dot(to, to)); // how long it looks, which is next to nothing when it points at the camera
            if (glow <= 0.01 || broad < 1e-6)
                return;
            side *= Math.Min(wide, seen * 0.25) / broad;
            var mid = (tail + head) * 0.5;
            Pen.Models.Add(
                new Placed
                {
                    Part = Parts.Pull,
                    Color = color,
                    Glow = glow,
                    Place = new Mat
                    {
                        M00 = way.X,
                        M10 = way.Y,
                        M20 = way.Z,
                        M01 = side.X,
                        M11 = side.Y,
                        M21 = side.Z,
                        M03 = mid.X,
                        M13 = mid.Y,
                        M23 = mid.Z,
                    },
                }
            );
        }

        internal void Circle(double d, bool boss) =>
            Flat(Parts.Sigil, 0, 0.03, d + 1.9, boss ? 8 : 6.4, boss ? 8 : 6.4, 0x8a5cff, boss ? 1 : 0.7);
    }
}
