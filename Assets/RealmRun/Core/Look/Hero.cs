using System;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    public sealed partial class Look
    {
        sealed class Foot { public int Q; public double X, D, Y, T = 1; public bool On; } // Q: -1 left, 1 right. T: how far through a step

        class Stance
        {
            public double X, D; public readonly Foot[] Feet;
            public double LastX = double.NaN, LastD = double.NaN, Sway; // foes
            public Stance(double x, double d) { X = x; D = d; Feet = new[] { new Foot { Q = -1, X = x - 0.17, D = d - 0.14 }, new Foot { Q = 1, X = x + 0.17, D = d + 0.14 } }; }
        }

        sealed class Body : Stance
        {
            public double Vx, WasX, Hip = 0.84, Pitch, Yaw, Roll, Land, Hard, Push, Brake, Close, Ox, Oz, Trail, Cling; public Foe Foe; public Vec HandLeft, HandRight, AimLeft, AimRight; public bool Posed;
            public Body(double x, double d) : base(x, d) { WasX = x; }
        }
        Body me;

        // A man facing you unless turned round. sw: how far the legs swing. arm: how the right arm is held
        void Man(int body, int dark, double sw, double arm = 0, bool legs = true, int sleeve = -1)
        {
            if (sleeve < 0) sleeve = body;
            if (legs) { Pen.Box(dark, -0.15, 0.4, sw * 0.28, 0.22, 0.82, 0.26, sw * 0.8); Pen.Box(dark, 0.15, 0.4, -sw * 0.28, 0.22, 0.82, 0.26, -sw * 0.8); }
            Pen.Box(body, 0, 1.1, 0, 0.62, 0.68, 0.36); Pen.Box(dark, 0, 1.63, 0, 0.32, 0.34, 0.32);
            Pen.Box(sleeve, -0.41, 1.12, -sw * 0.2, 0.17, 0.62, 0.2, -sw * 0.7); Pen.Box(sleeve, 0.41, 1.12, sw * 0.2, 0.17, 0.62, 0.2, arm != 0 ? arm : sw * 0.7);
        }

        // ---------- Feet. A foot on the floor stays where it is and the leg reaches for it, so nobody glides ----------
        const double LegLength = 0.96;

        // Like At, but bends at the hips, which sit at this height
        void AtHip(double x, double y, double d, double rx, double ry, double rz, double hip, double k = 1) { Pen.At(x, y + hip * k, d, rx, ry, rz, k); Pen.Base *= Mat.Of(0, -0.8, 0, 0, 0, 0, 1, 1, 1); }

        void Legs(int color, Stance o, double fx, double fz, double k = 1) // fx, fz: which way he faces, so which way the knees go
        {
            var body = Pen.Base; Vec left = body.Apply(-0.15, 0.8, 0), right = body.Apply(0.15, 0.8, 0); Pen.Home();
            Leg(color, left, o.Feet[0], fx, fz, k); Leg(color, right, o.Feet[1], fx, fz, k); Pen.Base = body;
        }

        void Leg(int color, Vec hip, Foot foot, double fx, double fz, double k)
        {
            var to = new Vec(foot.X, foot.Y + 0.08 * k, -foot.D); double n = Hypot(to.X - hip.X, to.Y - hip.Y, to.Z - hip.Z), max = LegLength * k; if (n > max) to = hip + (to - hip) * (max / n);
            double bend = Math.Sqrt(Math.Max(0, max * max - Math.Pow(Math.Min(n, max), 2))) / 2;
            var knee = new Vec((hip.X + to.X) / 2 + fx * bend, (hip.Y + to.Y) / 2 + bend * 0.25, (hip.Z + to.Z) / 2 + fz * bend);
            Bone(color, hip, knee, 0.21 * k); Bone(color, knee, to, 0.18 * k); Pen.Box(color, to.X + fx * 0.07 * k, to.Y - 0.02 * k, to.Z + fz * 0.07 * k, 0.2 * k, 0.13 * k, 0.34 * k, 0, Math.Atan2(fx, fz));
        }

        void Bone(int color, Vec a, Vec b, double w)
        {
            double x = b.X - a.X, y = b.Y - a.Y, z = b.Z - a.Z, n = Hypot(x, y, z); if (n == 0) n = 0.01;
            Pen.Box(color, (a.X + b.X) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2, w, n + w * 0.4, w, Math.Acos(Clamp(y / n, -1, 1)), Math.Atan2(x, z));
        }

        // Keeps two feet. One steps when the body has moved too far from it, while the other holds. Gives back how fast he was going if one just came down
        static double Footwork(Stance o, double x, double d, double y, double dt, double k, double wide)
        {
            double vx = dt > 0 ? (x - o.X) / dt : 0, vd = dt > 0 ? (d - o.D) / dt : 0, speed = Hypot(vx, vd), time = Clamp(0.15 - speed * 0.009, 0.07, 0.15), down = 0; o.X = x; o.D = d;
            double WantX(Foot f) => x + f.Q * wide * k + Clamp(vx * 0.075, -0.6, 0.6);
            double WantD(Foot f) => d + f.Q * 0.17 * k + Clamp(vd * 0.075, -0.6, 0.6);
            double Away(Foot f) => Hypot(WantX(f) - f.X, WantD(f) - f.D);
            foreach (var f in o.Feet)
            {
                if (f.T >= 1) { f.Y = y; continue; }
                double left = Math.Max(0.001, 1 - f.T), go = Math.Min(1, dt / time / left); f.T = Math.Min(1, f.T + dt / time); f.X += (WantX(f) - f.X) * go; f.D += (WantD(f) - f.D) * go;
                f.Y = y + Math.Sin(f.T * Math.PI) * (0.12 + Math.Min(0.2, speed * 0.02)) * k; if (f.T >= 1) { f.Y = y; down = speed; }
            }
            bool first = Away(o.Feet[0]) > Away(o.Feet[1]); Foot a = o.Feet[first ? 0 : 1], b = o.Feet[first ? 1 : 0];
            if (a.T >= 1 && Away(a) > 0.24 * k && (b.T >= 1 || Away(a) > 0.75 * k)) a.T = 0;
            return down;
        }

        // ---------- You ----------
        void DrawHero(Run s, double dt)
        {
            var m = me ?? (me = new Body(s.X, s.D)); bool run = s.Mode == Mode.Run, fight = s.Fight != null, onWall = s.Wall != 0, lifted = s.Carry != 0, air = !s.Grounded && !onWall && !lifted;
            bool sliding = s.SlideLeft > 0 && s.Grounded && run, duck = s.SlideLeft > 0 && s.Grounded && fight; double floor = s.FloorAt(s.X, s.D);
            if (dt > 0)
            {
                m.Vx = Ease(m.Vx, Clamp((s.X - m.WasX) / dt, -SideSpeed, SideSpeed), 28, dt); m.WasX = s.X;
                m.Land = Math.Max(0, m.Land - dt); m.Push = Math.Max(0, m.Push - dt); m.Brake = Math.Max(0, m.Brake - dt); m.Close = Math.Max(0, m.Close - dt);
            }
            // In a fight he steps in to hit and stays in while he keeps hitting, then steps back out
            if (s.Lunge != null) { m.Close = 0.4; m.Foe = s.Lunge.Foe; }
            bool red = fight && s.Fight.Attack != null && s.Fight.Attack.Now.Kind != BlowKind.Cut, close = fight && m.Close > 0 && m.Foe != null && !red && Math.Abs(s.TargetX - s.X) < 0.3;
            double gx = close ? Clamp((m.Foe.X - s.X) * 0.72, -2.2, 2.2) : 0, gz = close ? Math.Max(0, m.Foe.Z - 1.3) : 0, hop = Math.Min(1, (close ? 17 : 8) * dt / Math.Max(0.001, Hypot(gx - m.Ox, gz - m.Oz)));
            m.Ox += (gx - m.Ox) * hop; m.Oz += (gz - m.Oz) * hop; if (!onWall) m.Cling = 0;
            double x = s.X + m.Ox, d = s.D + m.Oz, y = s.Y;
            if (floor > -9) { Pen.At(x, floor + 0.09, d); double k = Math.Max(0.5, 1.05 - (s.Y - floor) * 0.15); Pen.Disc(Palette.Shade, 0, 0.01, 0, k, k, 0.02, Quarter); }

            bool striding = run && !air && !sliding && !lifted; double stride = 3.1 + s.Speed * 0.16, was = phase; if (striding) phase += s.Speed * dt / stride; double beat = Math.Sin(phase * Math.PI * 2);
            if (striding && !onWall) Stride(s, m, x, y, d, stride, was, dt);
            else if (sliding)
            {
                m.Feet[0].X = x - 0.1; m.Feet[0].D = d + 0.85; m.Feet[0].Y = y + 0.02; m.Feet[1].X = x + 0.3; m.Feet[1].D = d + 0.28; m.Feet[1].Y = y + 0.02;
                if ((m.Trail += dt) > 0.025) { m.Trail = 0; Dust(x, y, d + 0.5, 2, 3, s.Speed * 0.45, 0.16); }
            }
            else if (air || lifted)
            {
                double u = Clamp(s.UpSpeed / 9, -1, 1);
                foreach (var g in m.Feet)
                {
                    bool front = g.Q == 1; g.On = false; g.X = Ease(g.X, x + g.Q * 0.15, 30, dt); g.D = d + (front ? 0.42 - Math.Max(0, u) * 0.05 : Lerp(0.2, -0.6, (u + 1) / 2)); g.Y = y + (front ? Lerp(0.05, 0.5, (u + 1) / 2) : Lerp(0.12, 0.28, (u + 1) / 2));
                }
            }
            else if (!onWall && Footwork(m, x, d, y, dt, 1, duck ? 0.34 : 0.22) > 5) Dust(x, y, d, 2, 2);

            // The body turns and leans into a move, sinks on landing and drops flat back into a slide
            double squash = m.Land > 0 ? Math.Sin(m.Land / 0.2 * Math.PI) * 0.34 * m.Hard : 0, turned = run ? Clamp(m.Vx / Math.Max(9, s.Speed) * 1.1, -0.85, 0.85) : Clamp(m.Vx * 0.05, -0.4, 0.4), rate = sliding || duck ? 34 : 20;
            m.Hip = Ease(m.Hip, sliding ? 0.26 : duck ? 0.4 : air ? 0.86 : m.Brake > 0 ? 0.62 : fight ? 0.76 : 0.82, rate, dt);
            m.Pitch = Ease(m.Pitch, sliding ? 0.95 : duck ? -0.75 : air ? s.UpSpeed > 0 ? -0.3 : 0.05 : m.Brake > 0.1 ? 0.35 : run ? -0.2 - Clamp((s.TopSpeed - s.Speed) * 0.02, 0, 0.2) : close ? -0.3 : -0.1, rate, dt);
            m.Yaw = Ease(m.Yaw, -turned, 22, dt); m.Roll = Ease(m.Roll, Clamp(m.Vx * -0.034, -0.5, 0.5) + (sliding ? 0.2 : 0), 20, dt);
            if (s.Safe > 0 && s.Time * 16 % 2 < 0.8 && s.Mode != Mode.Lose) return; // blinks after a hit

            double cutting = swing > 0 ? 1 - swing / 0.18 : -1, arm = cutting >= 0 ? 1.5 : 0;
            Figure f = null;
            if (s.Mode == Mode.Lose) { Pen.At(s.X, Math.Max(y, 0) + 0.25, s.D, -1.5); f = Enter(this, Role.Hero, Pen.Base); f.FootLeft = Pen.Base.Apply(-0.2, 0, -0.05); f.FootRight = Pen.Base.Apply(0.22, 0.12, -0.1); f.Face = Turned(Pen.Base, new Vec(0, 0, -1)); Man(Palette.Hero, Palette.Limb, 0, arm, true, Palette.Limb); }
            else if (onWall) { m.Cling = Ease(m.Cling, Spare - 0.25, 18, dt); Pen.At(s.X + s.Wall * m.Cling, y, s.D, -0.12, 0, s.Wall * 0.95); phase += s.Speed * dt / stride; f = OnWall(); Man(Palette.Hero, Palette.Limb, beat, arm, true, Palette.Limb); }
            else
            {
                double hip = m.Hip - squash + (run && !air && !sliding ? Math.Abs(beat) * 0.09 - 0.03 : fight ? Math.Sin(s.Time * 5) * 0.015 : 0) + (m.Push > 0 ? 0.06 : 0);
                AtHip(x, y, d, m.Pitch, m.Yaw, m.Roll, hip);
                f = Enter(this, Role.Hero, Pen.Base); f.Face = new Vec(-Math.Sin(m.Yaw), 0, -Math.Cos(m.Yaw)); f.FootLeft = new Vec(m.Feet[0].X, m.Feet[0].Y, -m.Feet[0].D); f.FootRight = new Vec(m.Feet[1].X, m.Feet[1].Y, -m.Feet[1].D); Legs(Palette.Limb, m, -Math.Sin(m.Yaw), -Math.Cos(m.Yaw));
                Man(Palette.Hero, Palette.Hero, run && !air && !sliding ? beat : air ? 0.7 : fight ? 0.35 : 0, arm, false, Palette.Limb);
            }
            f.Floor = floor; Arms(s, m, f, cutting, dt, onWall, air || lifted, sliding, duck, fight); DrawWeapon(s, cutting);
        }

        Figure OnWall() // his feet run along the wall while he leans out from it
        {
            var f = Enter(this, Role.Hero, Pen.Base); f.Face = Turned(Pen.Base, new Vec(0, 0, -1));
            Vec Step(double q) { double p = (phase + (q > 0 ? 0.5 : 0)) * Math.PI * 2; return Pen.Base.Apply(q * 0.12, Math.Max(0, -Math.Sin(p)) * 0.4, -0.45 * Math.Cos(p)); }
            f.FootLeft = Step(-1); f.FootRight = Step(1); return f;
        }

        // Where his hands go. He looks away from you, so +X is his right and -Z is ahead. They glide from one pose to the next, except in a swing
        void Arms(Run s, Body m, Figure f, double cutting, double dt, bool onWall, bool air, bool sliding, bool duck, bool fight)
        {
            double beat = Math.Cos(phase * Math.PI * 2), side = s.Fight != null ? s.SwingSide : 1, rate = 20; Vec right, aim, left; bool swinging = cutting >= 0;
            if (guard > 0) { double t = s.SwingSide * 0.5; right = new Vec(0.30, 1.30 + 0.12 * side, -0.40); aim = new Vec(-Math.Cos(t), -Math.Sin(t) + 0.15, -0.12); left = new Vec(-0.24, 1.30, -0.42); rate = 60; }
            else if (swinging)
            {
                double a = (1.9 - cutting * 3.8) * side; var way = new Vec(-Math.Sin(a), 0, -Math.Cos(a)); right = new Vec(0.05, 1.20, -0.05) + way * 0.5; aim = way + new Vec(0, 0.05 - cutting * 0.1, 0); left = new Vec(-0.30 - 0.1 * way.X, 1.05, 0.12); rate = 80; f.Twist = a * 0.4; f.Bow = 0.1;
                double size = (1.35 * (s.Has(Power.Reach) ? 1.45 : 1) + 0.5) * 2; Pen.Put(Part.Slash, 0, 1.22, -0.05, size * (side < 0 ? -1 : 1), size, 1, -Quarter + 0.12, 0, 0, 0x59d8ff, cutting);
            }
            else if (s.Mode == Mode.Lose) { right = new Vec(0.55, 1.12, 0); aim = new Vec(0.8, 0.5, 0); left = new Vec(-0.5, 1.0, 0.02); }
            else if (s.Mode == Mode.Win) { right = new Vec(0.36, 0.86, -0.10); aim = new Vec(0.28, -0.55, -0.45); left = new Vec(-0.34, 0.86, 0); }
            else if (onWall) { right = new Vec(0.44, 1.02, 0.10 - 0.12 * beat); aim = new Vec(0.35, -0.1, 0.92); left = new Vec(-0.42, 1.12, -0.10 + 0.2 * beat); }
            else if (sliding) { right = new Vec(0.44, 1.08, 0.16); aim = new Vec(0.5, 0.35, 0.8); left = new Vec(-0.44, 0.98, 0.26); }
            else if (air) { right = new Vec(0.48, 1.24, 0.12); aim = new Vec(0.45, 0.05, 0.9); left = new Vec(-0.48, 1.22, -0.18); }
            else if (duck) { right = new Vec(0.36, 1.10, -0.26); aim = new Vec(0.2, 0.5, 0.75); left = new Vec(-0.30, 0.95, -0.34); }
            else if (fight) { double b = Math.Sin(s.Time * 5) * 0.012; right = new Vec(0.27, 1.06 + b, -0.30); aim = new Vec(-0.22, 0.62, -0.75); left = new Vec(-0.20, 1.12 + b, -0.36); f.Twist = -0.25; }
            else { right = new Vec(0.40, 1.00 + 0.05 * beat, 0.12 - 0.16 * beat); aim = new Vec(0.22, -0.30 + 0.08 * beat, 0.92); left = new Vec(-0.30, 1.07 - 0.10 * beat, -0.06 + 0.28 * beat); f.Twist = 0.12 * beat; }
            if (!m.Posed || dt <= 0 && !swinging) { if (!m.Posed) { m.HandRight = right; m.HandLeft = left; m.AimRight = aim; m.Posed = true; } }
            else
            {
                Vec Go(Vec from, Vec to) => new Vec(Ease(from.X, to.X, rate, dt), Ease(from.Y, to.Y, rate, dt), Ease(from.Z, to.Z, rate, dt));
                m.HandRight = Go(m.HandRight, right); m.HandLeft = Go(m.HandLeft, left); m.AimRight = swinging ? aim : Go(m.AimRight, aim);
            }
            f.HandRight = Pen.Base.Apply(m.HandRight.X, m.HandRight.Y, m.HandRight.Z); f.HandLeft = Pen.Base.Apply(m.HandLeft.X, m.HandLeft.Y, m.HandLeft.Z); f.AimRight = Turned(Pen.Base, m.AimRight);
            f.Right = s.Weapon == Weapon.Sword ? Part.Sword : s.Weapon == Weapon.Hammer ? Part.Hammer : hook > 0 ? Part.None : Part.Hook; f.Long = s.Weapon != Weapon.Hook && s.Has(Power.Reach) ? 1.4 : 1;
            if (s.Weapon == Weapon.Hook && hook > 0) // the chain flies out to whatever it caught
            {
                var way = new Vec(hookAt.X - s.X, 0, -(hookAt.Z - s.D)); double n = Math.Max(0.5, Hypot(way.X, way.Z)); f.AimRight = way * (1 / n); f.HandRight = Pen.Base.Apply(0.28, 1.25, -0.42); var was = Pen.Base; Pen.Home(); double turn = Math.Atan2(way.X, way.Z); double reach = Math.Max(0.3, n - 0.6); int links = Math.Max(1, (int)Math.Round(reach));
                for (int i = 0; i < links; i++) { double k = 0.4 + (i + 0.5) * reach / links; Pen.Put(Part.Chain, s.X + way.X / n * k, s.Y + 1.15, -s.D + way.Z / n * k, 2, 2, reach / links, 0, turn); }
                Pen.Put(Part.Hook, s.X + way.X / n * (n - 0.2), s.Y + 1.15, -s.D + way.Z / n * (n - 0.2), 1.7, 1.7, 1.7, 0, turn); Pen.Base = was;
            }
        }

        // Each foot lands, stays put while the body passes over it, then swings through
        void Stride(Run s, Body m, double x, double y, double d, double stride, double was, double dt)
        {
            double hold = 0.8 / stride;
            foreach (var g in m.Feet)
            {
                double shift = g.Q > 0 ? 0.5 : 0, p = (phase + shift) % 1, before = (was + shift) % 1;
                if (p < hold)
                {
                    if (before > p || !g.On) { g.X = x + g.Q * 0.12 + m.Vx * 0.02; g.D = d + 0.42 - p * stride; g.On = true; if (Math.Abs(m.Vx) > 5) Dust(g.X, y, g.D, 2, 2, s.Speed * 0.5); }
                    g.Y = Clamp(s.FloorAt(g.X, g.D), y - 0.35, y + 0.35);
                }
                else
                {
                    g.On = false; double u = (p - hold) / (1 - hold); g.X = Ease(g.X, x + g.Q * 0.12 + m.Vx * 0.03, 30, dt); g.D = d + Lerp(-0.42, 0.42, u * u * (3 - 2 * u));
                    g.Y = y + Math.Sin(u * Math.PI) * (0.38 + s.Speed * 0.006) + (u < 0.4 ? 0.12 : 0);
                }
            }
        }

        // A swing is one flat sweep in front of him
        void DrawWeapon(Run s, double cutting)
        {
            bool held = cutting < 0; double a = held ? 0 : (1.9 - cutting * 3.8) * (s.Fight != null ? s.SwingSide : 1), length = 1.35 + (s.Has(Power.Reach) ? 0.6 : 0);
            if (guard > 0)
            {
                Pen.Box(Palette.Blade, 0, 1.35, -0.62, s.Weapon == Weapon.Hammer ? 1.3 : 1.7, 0.12, 0.12, 0, 0, s.SwingSide * 0.5);
                if (s.Weapon == Weapon.Hammer) Pen.Box(Palette.Blade, s.SwingSide * 0.55, 1.65, -0.62, 0.5, 0.5, 0.6, 0, 0, s.SwingSide * 0.5);
                return;
            }
            switch (s.Weapon)
            {
                case Weapon.Sword:
                    if (held) Pen.Box(Palette.Blade, 0.5, 1.05, 0.5, 0.09, 0.13, length, 0.5); else Pen.Box(Palette.Blade, Math.Sin(-a) * length * 0.7, 1.15, -Math.Cos(a) * length * 0.7, 0.12, 0.08, length * 1.2, 0, a);
                    break;
                case Weapon.Hammer:
                    double px = held ? 0.5 : Math.Sin(-a) * 1.1, pz = held ? 0.55 : -Math.Cos(a) * 1.1;
                    Pen.Box(Palette.ManDark, px * (held ? 1 : 0.6), held ? 1.1 : 1.15, pz * 0.6, 0.1, 0.1, 1.3, held ? 0.5 : 0, held ? 0 : a); Pen.Box(Palette.Blade, px, held ? 0.72 : 1.15, held ? 1 : pz * 1.15, 0.5, 0.5, 0.7, 0, held ? 0 : a);
                    break;
                case Weapon.Hook:
                    Pen.Box(Palette.Blade, 0.5, 0.95, 0.1, 0.3, 0.3, 0.12); if (hook <= 0) break;
                    Pen.Home(); double dx = hookAt.X - s.X, dd = hookAt.Z - s.D; Pen.Box(Palette.Blade, s.X + dx / 2, s.Y + 1.05, -(s.D + dd / 2), 0.09, 0.09, Hypot(dx, dd), 0, Math.Atan2(-dx, dd));
                    break;
            }
        }
    }
}
