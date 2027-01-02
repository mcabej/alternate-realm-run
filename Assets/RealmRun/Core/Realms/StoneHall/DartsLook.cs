using System;

namespace RealmRun
{
    /// <summary>The slab on the wall with the holes in it, and the darts that fly across from them.</summary>
    sealed class DartsLook : ItemLook<Darts>
    {
        const double Face = 0.3, // how far the slab stands out from the wall
            Speed = 24, // metres a second
            Every = 0.16, // seconds between two out of the same hole
            Peeps = 0.35; // how far the points show before they shoot
        const int Across = 4,
            Rows = 2; // holes, along the wall and up it

        protected override void Draw(Cast cast, Pen pen, Run s, Darts darts)
        {
            pen.Home();
            double d = darts.D + darts.Len / 2,
                turn = darts.Side > 0 ? 0 : Math.PI,
                wall = darts.Side * Edges.Room,
                face = darts.Side * (Edges.Room - Face),
                up = darts.High ? Darts.HighAt : Darts.LowAt;
            pen.Put(TrapParts.DartWall, wall, 0, -d, 1, 1, 1, 0, turn);
            pen.Put(TrapParts.DartHoles, face, up, -d, 1, 1, 1, 0, turn, 0, 0xffffff, darts.Warning);
            for (int row = 0; row < Rows; row++)
            for (int i = 0; i < Across; i++)
            {
                // where the holes are in the model
                double along = (i - 1.5) * 0.42 + (row > 0 ? 0.1 : -0.1),
                    y = up + (row > 0 ? 0.15 : -0.15),
                    z = -d - darts.Side * along;
                if (darts.Warns)
                    Dart(pen, darts.Side, Peeps * darts.Warning, y, z, turn);
                else if (darts.Shooting >= 0)
                    Volley(pen, darts, (i * 3 + row * 5) % 8 / 8.0 * Every, y, z, turn);
            }
        }

        // One hole: a new dart every moment for as long as it shoots, each as far across the hall as it has got
        static void Volley(Pen pen, Darts darts, double late, double y, double z, double turn)
        {
            double room = Edges.Room * 2 - Face,
                shot = darts.Shooting - late;
            for (int n = Math.Max(0, (int)Math.Ceiling((shot - room / Speed) / Every)); n * Every <= shot && n * Every < darts.Shoots; n++)
            {
                double far = (shot - n * Every) * Speed,
                    x = darts.Side * (Edges.Room - Face - far);
                Dart(pen, darts.Side, far, y, z, turn);
                pen.Needle(new Vec(x + darts.Side * Math.Min(far, 2.4), y, z), new Vec(x, y, z), 0.2, Trail, 0.9);
            }
        }

        const int Trail = 0xff7a3c;

        static void Dart(Pen pen, int side, double far, double y, double z, double turn) =>
            pen.Put(TrapParts.Dart, side * (Edges.Room - Face - far), y, z, 1, 1, 1, 0, turn, 0, 0xffffff, 0.5);

        protected override void Stir(Cast cast, Debris debris, CameraWork camera, Run s, Darts darts)
        {
            double y = darts.High ? Darts.HighAt : Darts.LowAt,
                d = darts.D + darts.Len / 2;
            if (darts.Warns)
                debris.Trail(darts.Side * (Edges.Room - 0.7), y, d, aSecond: 30, tick: cast.Time.Tick, up: 0.5, back: 0, size: 0.14);
            else if (darts.Flying)
                debris.Trail(-darts.Side * (Edges.Room - 0.4), y, d, aSecond: 30, tick: cast.Time.Tick, up: 1.5, back: 0, size: 0.12); // where they break on the other wall
        }

        protected override void Sprung(Debris debris, CameraWork camera, Darts darts, GameEvent e) =>
            debris.Dust(darts.Side * (Edges.Room - 0.7), darts.High ? Darts.HighAt : Darts.LowAt, e.Z, 8, 1, 0, 0.16);
    }
}
