using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.FightTuning;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>Where the camera is this frame, in the same space as the Pen. Back points from the scene to the camera.</summary>
    public struct Shot { public Vec Position, Right, Up, Back; public double Fov; }

    /// <summary>
    /// Turns a Run into models, figures and a camera. Nothing in the rules knows about it. This file is the hall, the camera and the
    /// flying bits. The bodies are in the files beside it. The prototype's grey boxes are still laid out, but only as stand-ins: they
    /// keep every measure honest, and Prototype/parity holds them against the web version.
    /// </summary>
    public sealed partial class Look
    {
        public const double ViewDistance = 78, FogStart = 38;
        const double Behind = 9;

        public readonly Pen Pen = new Pen();
        public Shot Shot;
        public double Aspect = 0.5;
        readonly Func<double> random; // cosmetic only, so it never touches the run's own chance

        public Look(Func<double> random = null) { this.random = random ?? new Random().NextDouble; }

        sealed class Bit { public double X, Y, D, W, H, L, Vx, Vy, Vd, R, Vr, T, Low; public int Color; public Part Part; }
        List<Bit> bits = new List<Bit>();
        double phase, swing, hook, shake, lift, wide, near, orbit, guard, punch, tilt, dipped, aside, away, look, tick;
        Vec hookAt; bool sparkOn, sparkBig; double sparkX, sparkTime;

        public void Clear()
        {
            bits.Clear(); fallen.Clear(); swing = hook = shake = lift = near = orbit = punch = guard = tilt = aside = away = look = 0; sparkOn = false; me = null; stances.Clear(); crowd.Clear();
        }

        // The rules let his middle reach HalfWidth. The walls stand further out, so all of him fits. Anything that reaches HalfWidth is drawn up to the wall
        const double Spare = 0.7; public const double Room = HalfWidth + Spare;
        static double ToWall(double x) => Math.Abs(x) > HalfWidth - 0.01 ? Math.Sign(x) * Room : x;
        static void Sides(double from, double to, out double w, out double x) { double m = ToWall(from), n = ToWall(to); w = n - m; x = (m + n) / 2; }

        // ---------- Things that just happened ----------
        double Off(double by) => (random() - 0.5) * by;

        void Dust(double x, double y, double d, int n, double up = 2, double back = 0, double size = 0.13)
        {
            for (int i = 0; i < n; i++)
            {
                double w = size * (0.6 + random() * 0.8);
                bits.Add(new Bit { X = x + Off(0.4), Y = y + 0.08, Low = y + w / 2, D = d + Off(0.3), W = w, H = w, L = w, Color = Palette.Dust, Part = Part.Puff, Vx = Off(5), Vy = random() * up, Vd = back + Off(3), R = random(), Vr = 5, T = 0.25 + random() * 0.2 });
            }
        }

        void Chips(Run s, int n, double x, double z, int color, double up, double w = 0.16)
        {
            for (int i = 0; i < n; i++) bits.Add(new Bit { X = x + Off(0.5), Y = 1.2 + random() * 0.5, D = s.D + z - 0.3, W = w, H = w, L = w, Color = color, Part = Part.Gem, Vx = Off(9), Vy = up * random() + 1, Vd = Off(6), Vr = Off(20), T = 0.35 + random() * 0.25 });
        }

        void Shard(Run s, double x, double y, double d, double w, double h, double l, int color, double up) =>
            bits.Add(new Bit { X = x, Y = y, D = d, W = w, H = h, L = l, Color = color, Vx = Off(5) + (x - s.X) * 1.5, Vy = up + random() * 2, Vd = s.Speed * 0.7 + random() * 5, Vr = Off(14), T = 0.8 });

        void Shake(double by) => shake = Math.Max(shake, by);

        public void Seen(Run s, GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.Cut:
                    Shard(s, e.X, e.Y + 1.25, e.Z, 0.62, 0.8, 0.36, Palette.Man, 5); Shard(s, e.X, e.Y + 0.45, e.Z, 0.5, 0.75, 0.3, Palette.ManDark, 2);
                    Fell(e.X, e.Z, (e.X - s.X) * 1.6 + (e.X < s.X ? -1.2 : 1.2), 4.5, s.Speed * 0.75, 0.75);
                    if (e.Item == ItemKind.Shield) Shard(s, e.X, e.Y + 0.9, e.Z, 1.2, 1.3, 0.12, Palette.Plate, 4);
                    if (Lively && e.Flag) Chips(s, 6, e.X, e.Z - s.D, Palette.White, 6, 0.18); // sparks, if you caught him mid-swing
                    swing = 0.18; if (Lively) guard = 0; if (s.Weapon == Weapon.Hook) { hook = 0.12; hookAt = new Vec(e.X, e.Y + 1, e.Z); }
                    break;
                case EventKind.Jump: if (me != null) { me.Push = 0.12; me.Land = 0; Dust(s.X, Math.Max(0, s.Y - 0.1), s.D, 7, 3, s.Speed * 0.4); } break;
                case EventKind.Kick: if (me != null) Dust(Math.Sign(s.X) * Room * 0.97, s.Y + 0.4, s.D, 7, 3, s.Speed * 0.5); break;
                case EventKind.Land:
                    double hard = Clamp((e.X - 0.12) * 2.4, 0, 1);
                    if (me != null && hard > 0) { me.Land = 0.2; me.Hard = hard; Dust(s.X, s.Y, s.D, (int)Math.Floor(4 + hard * 8 + 0.5), 3, s.Speed * 0.55); Shake(hard * 0.07); }
                    break;
                case EventKind.Fight:
                    if (me != null) { me.Brake = 0.4; Dust(s.X, 0, s.D + 0.4, 14, 3, 3); }
                    if (e.Number > 5) { shake = 0.2; punch = 0.2; }
                    break;
                case EventKind.Hurt: shake = 0.35; break;
                case EventKind.Hit: swing = 0.18; Chips(s, e.Flag ? 7 : 2, e.X, e.Z, e.Flag ? Palette.Gold : Palette.Plate, e.Flag ? 5 : 3); if (e.Flag) punch = Math.Max(punch, 0.06); if (e.Pressed) Chips(s, 4, e.X, e.Z, Palette.White, 4); break;
                case EventKind.Slash: swing = 0.18; punch = 0.1; Chips(s, e.Flag ? 9 : 5, e.X, e.Z, e.Flag ? Palette.Gold : Palette.Man, 5); break;
                case EventKind.Parry:
                    sparkOn = true; sparkX = Lerp(s.X, e.X, 0.5); sparkTime = 0.22; sparkBig = e.Flag; punch = e.Flag ? 0.2 : 0.12; Shake(e.Flag ? 0.16 : 0.08); swing = 0; guard = 0.24;
                    Chips(s, e.Flag ? 16 : 8, sparkX, 1.1, Palette.White, 6, 0.1);
                    if (e.Far) for (int i = -3; i < 4; i++) bits.Add(new Bit { X = s.X + i * 0.5, Y = 1.2, D = s.D + 1, W = 0.45, H = 0.3, L = 0.24, Color = Palette.White, Part = Part.Gem, Vx = (e.X - s.X - i * 0.5) * 3, Vy = 3, Vd = 26, T = 0.3 }); // his wave flies back at him
                    break;
                case EventKind.Clash:
                    sparkOn = sparkBig = true; sparkX = Lerp(s.X, e.X, 0.5); sparkTime = 0.22; punch = 0.16; Shake(0.18); swing = 0; guard = 0.2; Chips(s, 14, sparkX, 1.1, Palette.White, 7, 0.12); Dust(e.X, e.Y, s.D + e.Z, 8, 3, s.Speed * 0.7);
                    break;
                case EventKind.Stage:
                    shake = 0.4; punch = 0.15; var q = s.Fight.Front;
                    if (q != null) { Dust(q.X, 0, s.D + q.Z, 30, 5, -3, 0.2); Chips(s, 18, q.X, q.Z, Palette.Red, 9, 0.2); }
                    break;
                case EventKind.Swing:
                    if (e.Blow == BlowKind.Slam) Shake(0.2);
                    if (e.Flag) { Shake(0.32); var f = s.Fight; Dust(f == null ? 0 : f.Attack != null ? f.Attack.Aim : f.Front != null ? f.Front.X : 0, 0, s.D + 1.6, 18, 4, 0, 0.2); }
                    break;
                case EventKind.Break: punch = 0.2; Chips(s, 16, e.X, e.Z, Palette.Gold, 7); break;
                case EventKind.Combo: if (e.Combo != null) { Shake(0.18); Chips(s, 10, e.X, e.Z, e.Flag ? Palette.Gold : Palette.Man, 7, 0.22); } break;
                case EventKind.Kill:
                    double z = Of(e.Foe).Size; bool big = e.Foe == FoeKind.King; Fell(e.X, s.D + e.Z, (e.X - s.X) * 1.2, big ? 3 : 4, big ? 1.5 : 5, big ? 1.8 : 0.95);
                    for (int i = 0; i < (big ? 12 : 1); i++) for (int part = 0; part < 2; part++)
                    {
                        double y = part == 0 ? 1.25 : 0.45, w = part == 0 ? 0.62 : 0.5, h = part == 0 ? 0.7 : 0.75;
                        bits.Add(new Bit { X = e.X, Y = y * z, D = s.D + e.Z, W = w * z, H = h * z, L = 0.4 * z, Color = part == 0 ? Palette.Man : Palette.ManDark, Vx = (e.X - s.X) * 1.5 + Off(big ? 9 : 4), Vy = 4 + random() * 3, Vd = 5 + random() * 4, Vr = Off(12), T = big ? 1.6 : 0.9 });
                    }
                    break;
            }
        }

        // ---------- The hall ----------
        readonly List<double> joins = new List<double>(); readonly List<(double a, double b)> open = new List<(double, double)>(), cut = new List<(double, double)>();

        void Spans(Run s, double d) // which parts of the floor are there, this far along
        {
            open.Clear(); open.Add((-Room, Room));
            foreach (var p in s.Pits) if (d > p.D && d < p.D + p.Len)
            {
                double from = ToWall(p.From), to = ToWall(p.To); cut.Clear();
                foreach (var (a, b) in open)
                {
                    if (to <= a || from >= b) { cut.Add((a, b)); continue; }
                    if (from - a > 0.02) cut.Add((a, from)); if (b - to > 0.02) cut.Add((to, b));
                }
                open.Clear(); open.AddRange(cut);
            }
        }

        void Hall(Run s)
        {
            double a = s.D - Behind, b = s.D + ViewDistance, middle = -(a + b) / 2, all = b - a;
            joins.Clear(); joins.Add(a); joins.Add(b);
            foreach (var p in s.Pits) { if (p.D > a && p.D < b) joins.Add(p.D); if (p.D + p.Len > a && p.D + p.Len < b) joins.Add(p.D + p.Len); }
            joins.Sort();
            Pen.Home(); Pen.Box(Palette.Abyss, 0, -7.5, middle, 26, 0.2, all);
            for (int i = 1; i < joins.Count; i++)
            {
                double p = joins[i - 1], q = joins[i]; if (q - p < 0.01) continue;
                Spans(s, (p + q) / 2); foreach (var (m, n) in open) { Pen.Box(Palette.Floor, (m + n) / 2, -1.5, -(p + q) / 2, n - m, 3, q - p); Pen.Put(Part.Ground, (m + n) / 2, -1.5, -(p + q) / 2, n - m, 3, q - p); }
            }
            Pen.Put(Part.Void, 0, -5.5, middle, 26, 0.2, all); Dress(s, a, b);
            for (double d = Math.Ceiling(a / 5) * 5; d < b; d += 5)
            {
                Spans(s, d); foreach (var (m, n) in open) Pen.Box(Palette.Line, (m + n) / 2, 0.005, -d, n - m, 0.02, 0.14);
                for (int k = -1; k < 2; k += 2) Pen.Box(Palette.Seam, k * (Room + 0.02), 1.4, -d, 0.06, 8.6, 0.3);
            }
            for (int k = -1; k < 2; k += 2) { Pen.Box(Palette.Wall, k * (Room + 0.4), 1.4, middle, 0.8, 8.6, all); Pen.Box(Palette.Seam, k * (Room + 0.4), 5.75, middle, 0.95, 0.14, all); }
            foreach (var k in s.Decks) if (k.D < b && k.D + k.Len > a)
            {
                Sides(k.From, k.To, out double w, out double x); double len = k.Len - k.Ramp;
                if (k.Ramp > 0)
                {
                    double r = Math.Atan2(k.Height, k.Ramp), n = Hypot(k.Height, k.Ramp);
                    Pen.Put(Part.Dressed, x, k.Height / 2 - 0.09, -(k.D + k.Ramp / 2), w, 0.18, n, r, 0, 0, Bright); Pen.Put(Part.Dressed, x, k.Height / 2 - 0.3, -(k.D + k.Ramp / 2 + 0.25), w - 0.06, 0.3, n, r, 0, 0, Side);
                    Pen.Box(Palette.Deck, x, k.Height / 2 - 0.09, -(k.D + k.Ramp / 2), w, 0.18, n, r); Pen.Box(Palette.DeckSide, x, k.Height / 2 - 0.3, -(k.D + k.Ramp / 2 + 0.25), w - 0.06, 0.3, n, r);
                }
                Pen.Put(Part.Dressed, x, k.Height / 2 - 0.08, -(k.D + k.Ramp + len / 2), w, k.Height - 0.16, len, 0, 0, 0, Side); Pen.Put(Part.Dressed, x, k.Height - 0.08, -(k.D + k.Ramp + len / 2), w + 0.06, 0.16, len, 0, 0, 0, Bright);
                Pen.Box(Palette.DeckSide, x, k.Height / 2 - 0.08, -(k.D + k.Ramp + len / 2), w, k.Height - 0.16, len); Pen.Box(Palette.Deck, x, k.Height - 0.08, -(k.D + k.Ramp + len / 2), w + 0.06, 0.16, len);
            }
        }

        // ---------- What makes it a place: walls, pillars, fire and trims ----------
        const int Bright = 0xffffff, Side = 0x9aa0b4;
        static double Every(double from, double step) => Math.Ceiling(from / step) * step;

        void Dress(Run s, double a, double b)
        {
            for (int k = -1; k < 2; k += 2)
            {
                double x = k * Room, turn = k > 0 ? 0 : Math.PI;
                for (double d = Every(a - 2.5, 5); d < b + 2.5; d += 5)
                {
                    int n = (int)Math.Round(d / 5); Pen.Put(Part.Wall, x, 0, -d, 1, 1, 1, 0, turn); Pen.Put(Part.Cornice, x, 0, -d, 1, 1, 1, 0, turn); Pen.Put(Part.Pillar, x, 0, -(d + 2.5), 1, 1, 1, 0, turn);
                    Spans(s, d); if (open.Count > 0 && (k < 0 ? open[0].a < -Room + 0.1 : open[open.Count - 1].b > Room - 0.1)) Pen.Put(Part.Skirting, x, 0, -d, 1, 1, 1, 0, turn);
                    if ((n + (k > 0 ? 1 : 0)) % 2 == 0)
                    {
                        double flick = 1 + Math.Sin(s.Time * 13 + n * 2.1) * 0.10 + Math.Sin(s.Time * 21 + n) * 0.06; Pen.Put(Part.Torch, x - k * 0.18, 3.3, -(d + 2.5), 1, 1, 1, 0, turn);
                        Pen.Put(Part.Flame, x - k * (0.18 + FlameOut), 3.3 + FlameUp, -(d + 2.5), 1.05, flick * 1.1, 1.05, 0, s.Time * 2 + n, 0, 0xffffff, 1);
                    }
                    else if (n % 4 != 0) Pen.Put(Part.Banner, x, 4.7, -d, 1, 1, 1, 0, turn);
                    if ((n + (k > 0 ? 3 : 0)) % 6 == 0) Pen.Put(Part.Beast, k * (Room + 0.42), 5.9, -d, 0.75, 0.75, 0.75, 0, k * -0.5);
                }
            }
            foreach (var p in s.Pits) if (p.D < b && p.D + p.Len > a) // the broken edges of a pit
            {
                double from = ToWall(p.From), to = ToWall(p.To), w = to - from; int n = Math.Max(1, (int)Math.Round(w)); double one = w / n;
                for (int i = 0; i < n; i++) { double x = from + (i + 0.5) * one; Pen.Put(Part.Lip, x, 0.02, -(p.D + p.Len), one); Pen.Put(Part.Lip, x, 0.02, -p.D, one, 1, 1, 0, Math.PI); }
            }
            foreach (var k in s.Decks) if (k.D < b && k.D + k.Len > a) // trims along the sides of a platform
            {
                double from = k.D + k.Ramp, len = k.Len - k.Ramp; int n = Math.Max(1, (int)Math.Round(len)); double one = len / n;
                for (int q = -1; q < 2; q += 2) { double edge = q < 0 ? k.From : k.To; if (Math.Abs(edge) > HalfWidth - 0.01) continue; for (int i = 0; i < n; i++) Pen.Put(Part.Lip, edge + q * 0.05, k.Height + 0.03, -(from + (i + 0.5) * one), one, 1, 1, 0, q * Quarter); }
            }
        }
        const double FlameOut = 0.318, FlameUp = 0.44;

        void Row(Part part, double x, double w, double y, double z) // tiles side by side, stretched a little so they fill the span
        {
            int n = Math.Max(1, (int)Math.Round(w)); double one = w / n; for (int i = 0; i < n; i++) Pen.Put(part, x - w / 2 + (i + 0.5) * one, y, z, one);
        }

        const double Quarter = Math.PI / 2;
        void ShadeUnder(double size) => Pen.Disc(Palette.Shade, 0, 0.02, 0, size, size, 0.02, Quarter);

        void Thing(Run s, Item i)
        {
            double sway = Math.Sin(s.Time * 9 + i.D), w, x;
            switch (i.Kind)
            {
                case ItemKind.Arena: Pen.Home(); Pen.Box(Palette.Line, 0, 0.012, -(i.D + 1.6), Room * 2, 0.02, 8); Circle(s, i.D, i.Boss); foreach (var e in i.Foes) DrawFoe(s, null, e, i.D); break;
                case ItemKind.Enemy: case ItemKind.Shield when Lively: if (Lively) { DrawMob(s, i); break; }
                    Pen.At(i.X, i.Y, i.D); Guard(s, i); ShadeUnder(0.95); Man(Palette.Man, Palette.ManDark, sway * 0.25, -1.1); break;
                case ItemKind.Climber: Pen.At(ToWall(i.X) - Math.Sign(i.X) * 0.05, i.Y + 0.1, i.D, 0, 0, Math.Sign(i.X) * 1.45); Crawler(s, i); Man(Palette.Man, Palette.ManDark, sway * 0.4, -1.1); break;
                case ItemKind.Shield:
                    Pen.At(i.X, i.Y, i.D); Warden(i); ShadeUnder(1.3); Man(Palette.Man, Palette.ManDark, 0);
                    Pen.Box(Palette.Red, 0, 0.92, 0.42, 1.44, 1.42, 0.08); Pen.Box(Palette.Plate, 0, 0.92, 0.47, 1.18, 1.16, 0.08); break;
                case ItemKind.Lancer:
                    if (i.Charge > 0)
                    {
                        Pen.Home(); double from = Math.Max(s.D - 1, 0), len = i.D - from;
                        if (len > 0) { int color = i.Charge == 1 && s.Time * 12 % 2 < 1 ? Palette.Pale : Palette.Red; Pen.Box(color, i.Aim, 0.03, -(from + len / 2), 1.3, 0.03, len); Flat(Part.Strip, i.Aim, 0.05, from + len / 2, 1.5, len, color, 0.8); }
                    }
                    Pen.At(i.X, i.Y, i.D); Lancer(s, i); Man(Palette.Man, Palette.ManDark, i.Charge == 2 ? Math.Sin(s.Time * 26) : 0, -1.5);
                    Pen.Box(Palette.ManDark, 0.41, 1.05, 1, 0.09, 0.09, 2.6); Pen.Box(Palette.Red, 0.41, 1.05, 2.4, 0.2, 0.2, 0.5); break;
                case ItemKind.Low: Pen.Home(); Sides(i.From, i.To, out w, out x); Row(Part.Barrier, x, w, 0, -i.D); Pen.Box(Palette.Block, x, 0.3, -i.D, w, 0.6, 0.4); Pen.Box(Palette.Red, x, 0.68, -i.D, w, 0.18, 0.44); break;
                case ItemKind.High:
                    Pen.Home(); Sides(i.From, i.To, out w, out x); Row(Part.Beam, x, w, 0, -i.D); if (Math.Abs(i.From) < Room - 0.1) Pen.Put(Part.Post, i.From, 0, -i.D); if (Math.Abs(i.To) < Room - 0.1) Pen.Put(Part.Post, i.To, 0, -i.D);
                    Pen.Box(Palette.Block, x, 1.85, -i.D, w, 0.9, 0.4); Pen.Box(Palette.Red, x, 1.3, -i.D, w, 0.2, 0.44);
                    if (Math.Abs(i.From) < Room - 0.1) Pen.Box(Palette.ManDark, i.From, 1.15, -i.D, 0.12, 2.3, 0.3);
                    if (Math.Abs(i.To) < Room - 0.1) Pen.Box(Palette.ManDark, i.To, 1.15, -i.D, 0.12, 2.3, 0.3); break;
                case ItemKind.Tall: Pen.Home(); Sides(i.From, i.To, out w, out x); Pen.Put(Part.Dressed, x, 1.6, -(i.D + i.Len / 2), w, 3.2, i.Len, 0, 0, 0, Side); Row(Part.MonolithFace, x, w + 0.02, 0, -i.D + 0.02); Pen.Box(Palette.Block, x, 1.6, -(i.D + i.Len / 2), w, 3.2, i.Len); Pen.Box(Palette.Red, x, 1.6, -i.D + 0.04, w + 0.02, 3.22, 0.1); break;
                case ItemKind.Saw:
                    Pen.Home(); { double rail = i.Swing * 2 + 0.5; int n = Math.Max(1, (int)Math.Round(rail)); for (int k = 0; k < n; k++) Pen.Put(Part.Track, i.X0 - rail / 2 + (k + 0.5) * rail / n, i.Y, -i.D, rail / n); }
                    if (i.Y == 0) Pen.Box(Palette.ManDark, i.X0, 0.02, -i.D, i.Swing * 2 + 0.5, 0.05, 0.16);
                    Pen.At(i.X, i.Y + 0.55, i.D, 0, 0, s.Time * 9); Pen.Put(Part.Saw, 0, 0, 0); Pen.Disc(Palette.Red, 0, 0, 0, 1.6, 1.6, 0.1);
                    for (int k = 0; k < 3; k++) Pen.Box(Palette.Red, 0, 0, 0, 1.3, 1.3, 0.09, 0, 0, k * 0.52);
                    Pen.Disc(Palette.ManDark, 0, 0, 0, 0.6, 0.6, 0.2); break;
                case ItemKind.Gate:
                    Pen.Home(); Pen.Put(Part.Archway, i.Side * Room / 2, 0, -i.D); Pen.Put(Part.Veil, i.Side * Room / 2, 1.9, -i.D, Room - 0.4, 3.7, 1, 0, 0, 0, i.Side < 0 ? 0x5a8cff : 0xa066ff, 0.7); Pen.Box(Palette.ManDark, i.Side * Room * 0.97, 2, -i.D, 0.2, 4, 0.4); Pen.Box(Palette.ManDark, 0, 2, -i.D, 0.24, 4, 0.4);
                    Pen.Box(Palette.ManDark, i.Side * Room / 2, 4, -i.D, Room, 0.3, 0.4); Pen.Box(Palette.White, i.Side * Room / 2, 0.03, -i.D, Room - 0.5, 0.03, 1.2); break;
            }
        }

        void Flat(Part part, double x, double y, double d, double w, double l, int color, double glow = 1) => Pen.Put(part, x, y, -d, w, l, 1, -Quarter, 0, 0, color, glow); // a picture on the floor
        void Circle(Run s, double d, bool boss) => Flat(Part.Sigil, 0, 0.03, d + 1.9, boss ? 8 : 6.4, boss ? 8 : 6.4, 0x8a5cff, boss ? 1 : 0.7);

        // ---------- One frame ----------
        public void Draw(Run s, double dt)
        {
            Pen.Clear(); Pen.Plain = true; used = 0; Cast.Clear(); double live = s.Freeze > 0 ? 0 : dt; // the bodies hold still for the moment a blow lands
            swing = Math.Max(0, swing - live); hook = Math.Max(0, hook - dt); punch = Math.Max(0, punch - dt); guard = Math.Max(0, guard - live); shake = Math.Max(0, shake - dt); tick = live;
            Hall(s);
            for (int n = s.First; n < s.Items.Count; n++) { var i = s.Items[n]; if (i.D - s.D > ViewDistance) break; if (!i.Done && i.D + i.Len > s.D - Behind) Thing(s, i); }
            if (s.Fight != null)
            {
                Pen.Home(); Circle(s, s.D, s.Fight.Foes.Exists(q => q.Kind == FoeKind.King)); Pen.Box(Palette.Line, 0, 0.012, -(s.D + 1.6), Room * 2, 0.02, 8); foreach (var e in s.Fight.Foes) DrawFoe(s, s.Fight, e, s.D);
                Spark(s, dt);
            }
            else if (Lively) Spark(s, dt);
            DrawHero(s, live); DrawFallen(live);
            bits.RemoveAll(b => (b.T -= live) <= 0);
            foreach (var b in bits)
            {
                b.X = Clamp(b.X + b.Vx * live, -Room + 0.3, Room - 0.3); b.Vy -= 20 * live; b.Y = Math.Max(b.Low != 0 ? b.Low : 0.2, b.Y + b.Vy * live); b.D += b.Vd * live; b.R += b.Vr * live;
                Pen.At(b.X, b.Y, b.D, b.R, b.R * 0.5, b.R * 0.7); double k = Math.Min(1, b.T * 4); Pen.Box(b.Color, 0, 0, 0, b.W * k, b.H * k, b.L * k); if (b.Part == Part.Puff) Pen.Put(Part.Puff, 0, 0, 0, b.W * 4, b.H * 4, 1, 0, 0, 0, 0xd8dcec, k * 0.55); else if (b.Part != Part.None) Pen.Put(b.Part, 0, 0, 0, b.W * k * 0.8, b.H * k * 0.8, b.L * k * 0.8, 0, 0, 0, Light(b.Color), 0.4);
            }
            MoveCamera(s, dt);
        }

        // Steel on steel, between you and him
        void Spark(Run s, double dt)
        {
            if (!sparkOn) return;
            Pen.Home(); double up = s.Fight != null ? 1.3 : s.Y + 1.3, r = (sparkBig ? 2.3 : 1.4) * (1.25 - sparkTime * 4); int color = sparkBig ? Palette.Gold : Palette.White; Pen.Put(Part.Burst, sparkX, up, -(s.D + 0.95), r * 1.5, r * 1.5, 1, 0, 0, sparkX, sparkBig ? 0xffd24a : 0xbfe8ff, Clamp(1 - sparkTime / 0.22, 0, 1));
            Pen.Box(color, sparkX, up, -(s.D + 1), r, 0.07, 0.07, 0, 0, 0.4); Pen.Box(color, sparkX, up, -(s.D + 1), r, 0.07, 0.07, 0, 0, -0.9); Pen.Box(color, sparkX, up, -(s.D + 1), r, 0.07, 0.07, 0, 0, 1.6);
            if ((sparkTime -= dt) <= 0) sparkOn = false;
        }

        static int Light(int color) => color == Palette.Man || color == Palette.Plate ? 0xa97cff : color == Palette.White ? 0xc8f0ff : color; // what comes off the shadow folk is violet

        // ---------- The camera: high behind him on the run, down behind his shoulder in a fight ----------
        void MoveCamera(Run s, double dt)
        {
            lift += (Math.Max(0, s.Y) * 0.45 - lift) * Math.Min(1, dt * 6);
            double fast = s.Mode == Mode.Run ? Clamp((s.Speed - 14) / 16, 0, 1) : 0; wide += (fast - wide) * Math.Min(1, dt * 3);
            near += ((s.Fight != null || s.Mode == Mode.Win ? 1 : 0) - near) * Math.Min(1, dt * 5);
            double jitter = shake * 0.6, side = s.X * 0.7, push = punch * 3; var c = s.Fight?.Combo;
            look = Ease(look, c != null ? c.Foe.X * 0.6 : s.X * 0.2, 11, dt); orbit += ((c != null ? c.Foe.X + s.X > 0.5 ? -2.3 : 2.3 : 0.3) - orbit) * Math.Min(1, dt * 7);
            double jx = Off(jitter), jy = Off(jitter);
            var eye = new Vec(Lerp(side, s.X * 0.25 + orbit, near) + jx, Lerp(6.9 + lift, 4.2 - push * 0.4, near) + jy, -(s.D - Lerp(7, 5.3 - push, near)));
            var at = new Vec(Lerp(side * 1.05, look, near), Lerp(0.6 + lift * 0.8, 0.8, near), -(s.D + Lerp(6.6, 2.2, near)));
            Shot.Position = eye; Shot.Back = (eye - at).Normal; Shot.Right = Vec.Cross(new Vec(0, 1, 0), Shot.Back).Normal; Shot.Up = Vec.Cross(Shot.Back, Shot.Right); Shot.Fov = Lerp(70 + wide * 12, 63, near);
            if (me != null)
            {
                double sink = (me.Land > 0 ? Math.Sin(me.Land / 0.2 * Math.PI) * me.Hard * 0.3 : 0) + (s.SlideLeft > 0 && s.Mode == Mode.Run ? 0.55 : 0);
                dipped = Ease(dipped, sink, 16, dt); tilt = Ease(tilt, Clamp(me.Vx * -0.0045, -0.06, 0.06), 9, dt); Shot.Position.Y -= dipped; Shot.Fov += dipped * 5;
                double cos = Math.Cos(tilt), sin = Math.Sin(tilt); var right = Shot.Right; Shot.Right = right * cos + Shot.Up * sin; Shot.Up = Shot.Up * cos - right * sin;
            }
            KeepIn(s, dt);
        }

        // Nobody leaves the picture. Moves the camera sideways and back by the least that fits everyone
        double lowest, highest, tightest;
        void Fit(double x, double y, double d, double edge) // edge: how close to the side of the screen it may get
        {
            var v = new Vec(x, y, -d) - Shot.Position; double across = Vec.Dot(v, Shot.Right), w = -Vec.Dot(v, Shot.Back) * edge * Math.Tan(Shot.Fov * Math.PI / 360) * Aspect;
            lowest = Math.Max(lowest, across - w); highest = Math.Min(highest, across + w); tightest = Math.Min(tightest, edge);
        }
        void FitHero(Run s) { lowest = -1e9; highest = 1e9; tightest = 1; double x = s.X + (me != null ? me.Ox : 0), d = s.D + (me != null ? me.Oz : 0); for (int q = -1; q < 2; q += 2) { Fit(x + q * 0.65, s.Y + 0.1, d, 0.88); Fit(x + q * 0.65, s.Y + 1.8, d, 0.88); } }
        double Squeeze(out double back) { double t = Math.Tan(Shot.Fov * Math.PI / 360) * Aspect; back = Math.Max(0, (lowest - highest) / (2 * tightest * t)); return Clamp(0, lowest - tightest * t * back, highest + tightest * t * back); }

        void KeepIn(Run s, double dt)
        {
            double x = 0, back = 0; var f = s.Fight;
            if (f != null) { FitHero(s); foreach (var e in f.Foes) if (!e.Dead && e.Z < 6 && (f.Combo == null || f.Combo.Foe == e)) Fit(e.X, 1, s.D + e.Z, 0.86); x = Squeeze(out back); }
            aside = Ease(aside, x, 9, dt); away = Ease(away, back, 6, dt); Shot.Position += Shot.Right * aside; Shot.Position += Shot.Back * away;
            FitHero(s); Shot.Position += Shot.Right * Squeeze(out _); // this one is exact: you are never cut off, even mid-move
        }
    }
}
