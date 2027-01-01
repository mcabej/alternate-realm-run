using System;

namespace RealmRun
{
    /// <summary>What stands in the hall: barriers, beams, saws, arenas and the gates between halls.</summary>
    public sealed partial class Look
    {
        const double Quarter = Math.PI / 2;

        void ShadeUnder(double size) => Pen.Disc(Palette.Shade, 0, 0.02, 0, size, size, 0.02, Quarter);

        void Thing(Run s, Item i)
        {
            double w,
                x;
            switch (i.Kind)
            {
                case ItemKind.Arena:
                    Pen.Home();
                    Pen.Box(Palette.Line, 0, 0.012, -(i.D + 1.6), Room * 2, 0.02, 8);
                    Circle(s, i.D, i.Boss);
                    foreach (var e in i.Foes)
                        DrawFoe(s, null, e, i.D);
                    break;
                case ItemKind.Enemy:
                case ItemKind.Shield:
                    DrawMob(s, i);
                    break;
                case ItemKind.Climber:
                    Crawler(s, i);
                    break;
                case ItemKind.Lancer:
                    if (i.Charge > 0)
                    {
                        Pen.Home();
                        double from = Math.Max(s.D - 1, 0),
                            len = i.D - from;
                        if (len > 0)
                        {
                            int color = i.Charge == 1 && s.Time * 12 % 2 < 1 ? Palette.Pale : Palette.Red;
                            Pen.Box(color, i.Aim, 0.03, -(from + len / 2), 1.3, 0.03, len);
                            Flat(Part.Strip, i.Aim, 0.05, from + len / 2, 1.5, len, color, 0.8);
                        }
                    }
                    Pen.At(i.X, i.Y, i.D);
                    Lancer(s, i);
                    break;
                case ItemKind.Low:
                    Pen.Home();
                    Sides(i.From, i.To, out w, out x);
                    Row(Part.Barrier, x, w, 0, -i.D);
                    Pen.Box(Palette.Block, x, 0.3, -i.D, w, 0.6, 0.4);
                    Pen.Box(Palette.Red, x, 0.68, -i.D, w, 0.18, 0.44);
                    break;
                case ItemKind.High:
                    Pen.Home();
                    Sides(i.From, i.To, out w, out x);
                    Row(Part.Beam, x, w, 0, -i.D);
                    if (Math.Abs(i.From) < Room - 0.1)
                        Pen.Put(Part.Post, i.From, 0, -i.D);
                    if (Math.Abs(i.To) < Room - 0.1)
                        Pen.Put(Part.Post, i.To, 0, -i.D);
                    Pen.Box(Palette.Block, x, 1.85, -i.D, w, 0.9, 0.4);
                    Pen.Box(Palette.Red, x, 1.3, -i.D, w, 0.2, 0.44);
                    if (Math.Abs(i.From) < Room - 0.1)
                        Pen.Box(Palette.ManDark, i.From, 1.15, -i.D, 0.12, 2.3, 0.3);
                    if (Math.Abs(i.To) < Room - 0.1)
                        Pen.Box(Palette.ManDark, i.To, 1.15, -i.D, 0.12, 2.3, 0.3);
                    break;
                case ItemKind.Tall:
                    Pen.Home();
                    Sides(i.From, i.To, out w, out x);
                    Pen.Put(Part.Dressed, x, 1.6, -(i.D + i.Len / 2), w, 3.2, i.Len, 0, 0, 0, Side);
                    Row(Part.MonolithFace, x, w + 0.02, 0, -i.D + 0.02);
                    Pen.Box(Palette.Block, x, 1.6, -(i.D + i.Len / 2), w, 3.2, i.Len);
                    Pen.Box(Palette.Red, x, 1.6, -i.D + 0.04, w + 0.02, 3.22, 0.1);
                    break;
                case ItemKind.Saw:
                    Pen.Home();

                    {
                        double rail = i.Swing * 2 + 0.5;
                        int n = Math.Max(1, (int)Math.Round(rail));
                        for (int k = 0; k < n; k++)
                            Pen.Put(Part.Track, i.X0 - rail / 2 + (k + 0.5) * rail / n, i.Y, -i.D, rail / n);
                    }
                    if (i.Y == 0)
                        Pen.Box(Palette.ManDark, i.X0, 0.02, -i.D, i.Swing * 2 + 0.5, 0.05, 0.16);
                    Pen.At(i.X, i.Y + 0.55, i.D, 0, 0, s.Time * 9);
                    Pen.Put(Part.Saw, 0, 0, 0);
                    Pen.Disc(Palette.Red, 0, 0, 0, 1.6, 1.6, 0.1);
                    for (int k = 0; k < 3; k++)
                        Pen.Box(Palette.Red, 0, 0, 0, 1.3, 1.3, 0.09, 0, 0, k * 0.52);
                    Pen.Disc(Palette.ManDark, 0, 0, 0, 0.6, 0.6, 0.2);
                    break;
                case ItemKind.Gate:
                    Pen.Home();
                    Pen.Put(Part.Archway, i.Side * Room / 2, 0, -i.D);
                    Pen.Put(Part.Veil, i.Side * Room / 2, 1.9, -i.D, Room - 0.4, 3.7, 1, 0, 0, 0, i.Side < 0 ? 0x5a8cff : 0xa066ff, 0.7);
                    Pen.Box(Palette.ManDark, i.Side * Room * 0.97, 2, -i.D, 0.2, 4, 0.4);
                    Pen.Box(Palette.ManDark, 0, 2, -i.D, 0.24, 4, 0.4);
                    Pen.Box(Palette.ManDark, i.Side * Room / 2, 4, -i.D, Room, 0.3, 0.4);
                    Pen.Box(Palette.White, i.Side * Room / 2, 0.03, -i.D, Room - 0.5, 0.03, 1.2);
                    break;
            }
        }

        void Flat(Part part, double x, double y, double d, double w, double l, int color, double glow = 1) =>
            Pen.Put(part, x, y, -d, w, l, 1, -Quarter, 0, 0, color, glow); // a picture on the floor

        void Circle(Run s, double d, bool boss) =>
            Flat(Part.Sigil, 0, 0.03, d + 1.9, boss ? 8 : 6.4, boss ? 8 : 6.4, 0x8a5cff, boss ? 1 : 0.7);
    }
}
