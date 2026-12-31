using System;
using System.Collections.Generic;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    public sealed partial class Look
    {
        readonly Dictionary<Foe, Stance> stances = new Dictionary<Foe, Stance>();

        struct Aim // how an arm is held. Pitch: 0 up, a quarter turn towards you
        {
            public double Pitch, Yaw; public Aim(double pitch, double yaw) { Pitch = pitch; Yaw = yaw; }
            public static Aim Mix(Aim a, Aim b, double k) => new Aim(Lerp(a.Pitch, b.Pitch, k), Lerp(a.Yaw, b.Yaw, k));
        }

        // Wound up, then at the end of the swing. Cuts come from alternating sides
        static readonly Aim[][] cutPoses = { new[] { new Aim(-0.45, 0.3), new Aim(2, -0.2) }, new[] { new Aim(1.15, 2), new Aim(1.75, -1.2) } };
        static readonly Aim[] lowPose = { new Aim(2.15, 2), new Aim(2.1, -1.7) }, highPose = { new Aim(1.2, 2.1), new Aim(1.45, -1.7) }, slamPose = { new Aim(-0.8, 0), new Aim(1.95, 0) };
        static Aim[] PoseOf(BlowKind k, int index) => k == BlowKind.Cut ? cutPoses[index % 2] : k == BlowKind.Low ? lowPose : k == BlowKind.High ? highPose : slamPose;

        struct Arm { public double Length, Thick; public int Color; public Arm(double length, double thick, int color) { Length = length; Thick = thick; Color = color; } }
        static readonly Arm[] arms = { new Arm(0.75, 0.13, Palette.ManDark), new Arm(1.2, 0.11, Palette.White), new Arm(0.85, 0.1, Palette.White), new Arm(1.35, 0.32, Palette.BossDark), new Arm(1.6, 0.16, Palette.White) };

        // A stick from one point. Gives back its far end
        Vec Rod(int color, Vec from, Aim p, double length, double w, double l)
        {
            var to = new Vec(Math.Sin(p.Pitch) * Math.Sin(p.Yaw), Math.Cos(p.Pitch), Math.Sin(p.Pitch) * Math.Cos(p.Yaw)) * length; var mid = from + to * 0.5;
            Pen.Box(color, mid.X, mid.Y, mid.Z, w, length, l, p.Pitch, p.Yaw); return from + to;
        }

        static readonly Role[] roles = { Role.Grunt, Role.Blade, Role.Twin, Role.Brute, Role.King };
        static readonly Part[] held = { Part.Cleaver, Part.Saber, Part.TwinBlade, Part.Greatsword, Part.KingSword };

        void DrawFoe(Run s, Fight f, Foe e, double d) // no fight yet if he is still waiting down the hall
        {
            if (e.Dead) return;
            double k = Of(e.Kind).Size, lead = s.Gate.Lead, left = 9, D = d + e.Z, dt = tick; var a = f?.Attack != null && f.Attack.Foe == e ? f.Attack : null; Blow now = a?.Now, b = now; int index = a != null ? a.Index : 0;
            if (b != null) left = a.Left;
            if (b != null && b.Far) // a wave leaves him well before it reaches you, so he moves on to the next one early
            {
                while (index < a.Blows.Count - 1 && b.Kind != BlowKind.Slam && left < WaveTime - 0.12) { b = a.Blows[++index]; left += b.After; }
                if (b.Kind != BlowKind.Slam) left -= WaveTime;
            }
            bool king = e.Kind == FoeKind.King, broken = f?.Combo != null && f.Combo.Foe == e, red = b != null && b.Kind != BlowKind.Cut, isOpen = !broken && e.Open > 0;
            double wind = b == null ? 0 : b.Far ? Clamp(1 - (left - lead) / 0.5, 0, 1) : Clamp((a.Time + (a.Index > 0 ? 0.1 : 0)) / Math.Max(0.1, (b.After - lead) * 0.75), 0, 1);
            double go = b != null && left < lead ? Math.Pow(1 - Math.Max(0, left) / lead, 2.2) : 0, breath = Math.Sin(s.Time * 3 + e.HomeX * 2), bob = breath * 0.03, back = e.Recoil / 0.34, hit = (e.Flinch > 0 ? e.Flinch * 2.2 : 0) + back * 0.9;
            if (f != null) { Pen.Home(); if (f.Combo == null && s.Target() == e && e.Z < 5) { Pen.Disc(Palette.White, e.X, 0.03, -D, 1.35 * k, 1.35 * k, 0.03, Quarter); Flat(Part.Reticle, e.X, 0.05, D, 1.7 * k, 1.7 * k, Palette.White); } }
            bool idle = f != null && !king && f.Front != e && a == null && e.Open == 0; // those waiting their turn are pale, so the one to watch stands out
            int body = broken ? Palette.Gold : isOpen ? Palette.Open : king ? Palette.Boss : idle ? Palette.Far : Palette.Man, dark = broken ? Palette.Dim : king ? Palette.BossDark : idle ? Palette.FarDark : Palette.ManDark;

            // Feet and body
            if (!stances.TryGetValue(e, out var o)) stances[e] = o = new Stance(e.X, D);
            Footwork(o, e.X, D - go * 0.35, e.Y, dt, k, 0.24);
            if (e.Y > 0.05) foreach (var t in o.Feet) { t.X = e.X + t.Q * 0.2 * k; t.D = D + 0.25 * k + t.Q * 0.2; t.Y = e.Y + (t.Q > 0 ? 0.35 : 0.1) * k; t.T = 1; }
            double movedX = double.IsNaN(o.LastX) ? 0 : e.X - o.LastX, movedD = double.IsNaN(o.LastD) ? 0 : D - o.LastD, pace = Math.Min(1, Hypot(movedX, movedD) / Math.Max(0.001, dt) / 5);
            if (dt > 0) { o.Sway = Ease(o.Sway, Clamp(movedX / dt * 0.05, -0.3, 0.3), 14, dt); o.LastX = e.X; o.LastD = D; }
            Pen.Home(); Pen.Disc(Palette.Shade, e.X, 0.02, -D, k, k, 0.02, Quarter); double face = Clamp((s.X - e.X) * 0.3, -0.7, 0.7);
            AtHip(e.X, e.Y, D + hit * 0.5 - go * 0.35, broken ? 0.12 : go * 0.34 + pace * 0.12 - hit * 0.5, face, (broken ? 0.16 : 0) - o.Sway, broken ? 0.46 : 0.8 - (b != null ? wind * 0.12 : 0.02) + breath * 0.012, k);
            var who = Enter(e, roles[(int)e.Kind], Pen.Base, k); who.Face = new Vec(Math.Sin(face), 0, Math.Cos(face)); who.Floor = e.Y > 0.05 ? 0 : e.Y; who.FootLeft = new Vec(o.Feet[1].X, o.Feet[1].Y, -o.Feet[1].D); who.FootRight = new Vec(o.Feet[0].X, o.Feet[0].Y, -o.Feet[0].D);
            who.Tint = broken ? Palette.Gold : isOpen ? 0xe0b84a : 0xc4c9d6; who.Tinted = broken ? 0.55 : isOpen ? 0.35 : idle ? 0.55 : 0; who.Heat = red ? 0.35 + 0.65 * Math.Max(wind, go) : 0;
            Legs(dark, o, Math.Sin(face), Math.Cos(face), k);
            double width = e.Kind == FoeKind.Brute || king ? 0.8 : 0.62; Pen.Box(body, 0, 1.12 + bob, 0, width, 0.7, 0.38); Pen.Box(dark, 0, 1.65 + bob, 0.03, 0.33, 0.34, 0.33);
            if (king) for (int i = -1; i < 2; i++) Pen.Box(Palette.Gold, i * 0.13, 1.9 + bob, 0.03, 0.08, 0.2, 0.08);

            // Arms and weapon
            var has = arms[(int)e.Kind]; var rest = new Aim(2.15, 0.45); var set = b != null ? PoseOf(b.Kind, a.Index) : null;
            var pose = broken ? new Aim(2.9, 0.4) : back > 0 ? Aim.Mix(new Aim(1.5, 0.9), new Aim(-0.9, 0.9), Math.Min(1, (1 - back) * 3)) : isOpen && b == null ? new Aim(2.75, 1.3) : b != null ? go > 0 ? Aim.Mix(set[0], set[1], go) : Aim.Mix(rest, set[0], wind) : rest;
            int color = red ? Palette.Red : has.Color; double side = width / 2 + 0.1, shoulder = 1.38 + bob, flat = e.Kind == FoeKind.Brute ? 0.34 : 0.07;
            var way = Dir(pose); double reach = 0.42 + 0.14 * (b != null ? go : 0), wide = 0.2, high = 1.40 + bob; Hold(who, false, new Vec(-wide - 0.04, high, 0) + way * reach, way, held[(int)e.Kind]); who.Twist = b != null && pose.Yaw != 0 ? Clamp(-pose.Yaw * 0.28, -0.6, 0.6) : 0; who.Bow = broken ? 0.6 : isOpen ? 0.3 : go * 0.2 - back * 0.4;
            if (e.Kind == FoeKind.Twin) { var twin = Dir(new Aim(pose.Pitch, -pose.Yaw)); Hold(who, true, new Vec(wide + 0.04, high, 0) + twin * reach, twin, Part.TwinBlade); who.Twist = 0; }
            else Hold(who, true, new Vec(wide + 0.04, high, 0) + Dir(new Aim(b != null ? 2 : 2.4, -0.5 + 0.8)) * 0.46, default, Part.None);
            var tip = Rod(color, Rod(body, new Vec(-side, shoulder, 0), pose, 0.55, 0.18, 0.2), pose, has.Length, has.Thick, flat);
            if (e.Kind == FoeKind.Twin) { var other = new Aim(pose.Pitch, -pose.Yaw); Rod(color, Rod(body, new Vec(side, shoulder, 0), other, 0.55, 0.18, 0.2), other, has.Length, has.Thick, flat); }
            else Rod(body, new Vec(side, shoulder, 0), new Aim(b != null ? 2 : 2.4, -0.5), 0.6, 0.18, 0.2);
            if (b != null && !red && s.Gate.Glint && left < lead + 0.02 && left > lead - 0.11) { Pen.Box(Palette.White, tip, 0.5, 0.09, 0.09); Pen.Box(Palette.White, tip, 0.09, 0.5, 0.09); Pen.Put(Part.Glint, tip.X, tip.Y, tip.Z + 0.12, 1.1, 1.1, 1, 0, 0, 0, 0xffffff, 1); }
            if (f == null) return;

            Pen.Home(); double top = 2.35 * k + 0.1;
            if (a != null && f.Front != e && !broken) // one cutting in from the side gets a mark and a line to you
            {
                Pen.Put(Part.Alert, e.X, top + 0.28, -D, 0.8, 0.8, 1, 0, 0, 0, 0xffffff, 1); Pen.Put(Part.Strip, (e.X + s.X) / 2, 0.05, -(d + e.Z / 2), 0.42, Hypot(s.X - e.X, e.Z), 1, -Quarter, Math.Atan2(s.X - e.X, e.Z), 0, 0xffffff, 0.55);
                Pen.Box(Palette.White, e.X, top + 0.35, -D, 0.16, 0.42, 0.1); Pen.Box(Palette.White, e.X, top + 0.02, -D, 0.16, 0.14, 0.1);
                Pen.Box(Palette.White, (e.X + s.X) / 2, 0.02, -(d + e.Z / 2), 0.1, 0.02, Hypot(s.X - e.X, e.Z), 0, Math.Atan2(s.X - e.X, e.Z));
            }
            else if (e.MaxGuard > 0 && !broken && !king && !idle) { Bar(Palette.Gold, e.X, top, D, 0.13, e.Guard / e.MaxGuard); Bar(Palette.Red, e.X, top - 0.19, D, 0.07, e.Hp / e.MaxHp); }
            if (now != null && now.Far) DrawWaves(a, d); else if (red) DrawWarning(a, b, d, left < lead, go);
            if (broken) DrawBeat(s, f.Combo, e.X, 1.1 * k, D);
        }

        void Bar(int color, double x, double y, double d, double h, double part)
        {
            const double w = 1.15; Pen.Put(Part.Bar, x, y, -d + 0.03, w + 0.06, h + 0.06, 1, 0, 0, 0, color, Clamp(part, 0, 1)); Pen.Box(Palette.Abyss, x, y, -d, w + 0.06, h + 0.06, 0.02); if (part > 0) Pen.Box(color, x - w * (1 - part) / 2, y, -d + 0.03, w * part, h, 0.02);
        }

        // Red blows show where they will pass, pale first and then red
        static double HeightOf(BlowKind k) => k == BlowKind.Low ? 0.28 : k == BlowKind.Cut ? 1.05 : 1.62;

        void DrawWaves(Attack a, double d)
        {
            double t = a.Left;
            for (int j = a.Index; j < a.Blows.Count; j++)
            {
                var w = a.Blows[j]; if (j > a.Index) t += w.After;
                if (w.Kind == BlowKind.Slam) { if (t < 1.25) { double g = Clamp(1 - t / 1.25, 0, 1); Flat(Part.Strip, a.Aim, 0.05, d + 0.9, 2.1, 3.4, Palette.Pale, 0.7); Flat(Part.Strip, a.Aim, 0.065, d + 0.9, 2.1 * g, 3.4 * g, Palette.Red); Pen.Box(Palette.Pale, a.Aim, 0.05, -(d + 0.9), 2.1, 0.03, 3.4); Pen.Box(Palette.Red, a.Aim, 0.065, -(d + 0.9), 2.1 * g, 0.03, 3.4 * g); } }
                else if (t < WaveTime) { double z = Lerp(0.75, AwayAt - 1, t / WaveTime); Pen.Put(Part.Wave, 0, HeightOf(w.Kind), -(d + z), Room * 2, 1.0, 1, 0, 0, 0, w.Kind == BlowKind.Cut ? 0xe6f4ff : 0xff2a1c, 1); if (w.Kind == BlowKind.Low) Flat(Part.Wave, 0, 0.04, d + z, Room * 2, 1.2, 0xff5a4a, 0.5); Pen.Box(w.Kind == BlowKind.Cut ? Palette.White : Palette.Red, 0, HeightOf(w.Kind), -(d + z), Room * 2, 0.34, 0.24); if (w.Kind == BlowKind.Low) Pen.Box(Palette.Pale, 0, 0.02, -(d + z), Room * 2, 0.02, 0.7); }
            }
        }

        void DrawWarning(Attack a, Blow b, double d, bool on, double go)
        {
            if (b.Kind == BlowKind.Slam) { double g = Clamp(a.Time / b.After, 0, 1); Flat(Part.Strip, a.Aim, 0.05, d + 0.4, 1.9, 3.6, Palette.Pale, 0.7); if (g > 0.01) Flat(Part.Strip, a.Aim, 0.065, d + 2.2 - 1.8 * g, 1.9, 3.6 * g, Palette.Red); Pen.Box(Palette.Pale, a.Aim, 0.05, -(d + 0.4), 1.9, 0.03, 3.6); Pen.Box(Palette.Red, a.Aim, 0.065, -(d + 2.2 - 1.8 * g), 1.9, 0.03, 3.6 * g); return; }
            double w = Room * 2 * (on ? Clamp(go * 1.5 + 0.15, 0, 1) : 1); Pen.Put(Part.Wave, on ? -Room + w / 2 : 0, HeightOf(b.Kind), -(d + 0.75), w, on ? 1.1 : 0.34, 1, 0, 0, 0, on ? 0xff2a1c : 0xff8a7c, on ? 1 : 0.55); Pen.Box(on ? Palette.Red : Palette.Pale, on ? -Room + w / 2 : 0, HeightOf(b.Kind), -(d + 0.75), w, on ? 0.3 : 0.07, 0.1);
        }

        void Ring(int color, double x, double y, double d, double r, double t) => Pen.Put(Part.Ring, x, y, -d + 0.76, r * 2.4, r * 2.4, 1, 0, 0, 0, color, t / r);

        // The beat: a ring closing on him. Flick when it meets the inner one
        void DrawBeat(Run s, Combo c, double x, double y, double d)
        {
            Ring(Palette.White, x, y, d, 0.85, 0.07); if (c.Keys != "" && c.Time < BeatTime + s.Gate.Beat) Ring(Math.Abs(c.Time - BeatTime) <= s.Gate.Beat ? Palette.Gold : 0x39c6ff, x, y, d, 0.85 + Math.Max(0, BeatTime - c.Time) * 2.6, 0.09);
            Square(Palette.White, x, y, d, 0.85, 0.07); if (c.Keys != "" && c.Time < BeatTime + s.Gate.Beat) Square(Math.Abs(c.Time - BeatTime) <= s.Gate.Beat ? Palette.Gold : Palette.Hero, x, y, d, 0.85 + Math.Max(0, BeatTime - c.Time) * 2.6, 0.09);
        }

        void Square(int color, double x, double y, double d, double r, double t)
        {
            for (int q = -1; q < 2; q += 2) { Pen.Box(color, x + q * r, y, -d + 0.75, t, r * 2 + t, 0.04); Pen.Box(color, x, y + q * r, -d + 0.75, r * 2 + t, t, 0.04); }
        }
    }
}
