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
            public double Vx, WasX, Hip = 0.84, Pitch, Yaw, Roll, Land, Hard, Push, Brake, Close, Ox, Oz, Trail, Cling, Cut = -1, Parry = -1, Slip, Fell; public char Way; public bool Fresh, Clean, Caught; public Foe Foe; // Cut, Parry: seconds since it began
            public readonly Moves Moves = new Moves();
            public Body(double x, double d) : base(x, d) { WasX = x; }
        }
        Body me;

        // ---------- Feet. A foot on the floor stays where it is and the leg reaches for it, so nobody glides ----------
        // Like At, but bends at the hips, which sit at this height
        void AtHip(double x, double y, double d, double rx, double ry, double rz, double hip, double k = 1) { Pen.At(x, y + hip * k, d, rx, ry, rz, k); Pen.Base *= Mat.Of(0, -0.8, 0, 0, 0, 0, 1, 1, 1); }

        static void Planted(Figure f, Stance o) // his feet, and his knees go the way he faces
        {
            Foot a = o.Feet[f.Away ? 0 : 1], b = o.Feet[f.Away ? 1 : 0]; f.FootLeft = new Vec(a.X, a.Y, -a.D); f.FootRight = new Vec(b.X, b.Y, -b.D);
            var ahead = Turned(f.Body, new Vec(0, 0, f.Away ? -1 : 1)); if (ahead.X * ahead.X + ahead.Z * ahead.Z > 0.05) f.Face = new Vec(ahead.X, 0, ahead.Z).Normal; if (f.Body.M11 < 0.5 * f.Size) f.Face = new Vec(0, 1, 0);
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
            double gx = close ? Clamp((m.Foe.X - s.X) * 0.72, -2.2, 2.2) : 0, gz = close ? Math.Max(0, m.Foe.Z - 0.7 - FightTuning.Of(m.Foe.Kind).Size * 0.6) : 0, hop = Math.Min(1, (close ? 17 : 8) * dt / Math.Max(0.001, Hypot(gx - m.Ox, gz - m.Oz)));
            m.Ox += (gx - m.Ox) * hop; m.Oz += (gz - m.Oz) * hop; if (!onWall) m.Cling = 0;
            m.Slip = Ease(m.Slip, 0, 8, dt); double x = s.X + m.Ox, d = s.D + m.Oz - m.Slip, y = s.Y;

            bool striding = run && !air && !sliding && !lifted; double stride = 3.1 + s.Speed * 0.16, was = phase; if (striding) phase += s.Speed * dt / stride; double pump = Math.Sin(phase * Math.PI * 2);
            if (striding && !onWall) Stride(s, m, x, y, d, stride, was, dt);
            else if (sliding)
            {
                m.Feet[0].X = x - 0.1; m.Feet[0].D = d + 0.85; m.Feet[0].Y = y + 0.02; m.Feet[1].X = x + 0.3; m.Feet[1].D = d + 0.28; m.Feet[1].Y = y + 0.02;
                if ((m.Trail += dt) > 0.025) { m.Trail = 0; Dust(x, y, d + 0.5, 2, 3, s.Speed * 0.45, 0.16); }
            }
            else if (s.Mode == Mode.Lose) { } // his feet are laid out with him below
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
            double squash = m.Land > 0 ? Math.Sin(m.Land / 0.2 * Math.PI) * 0.34 * m.Hard : 0, turned = run ? Clamp(m.Vx / Math.Max(9, s.Speed) * 1.1, -0.85, 0.85) : 0, rate = sliding || duck ? 34 : 20;
            m.Hip = Ease(m.Hip, sliding ? 0.26 : duck ? 0.4 : air ? 0.86 : m.Brake > 0 ? 0.62 : fight ? 0.76 : 0.82, rate, dt);
            m.Pitch = Ease(m.Pitch, sliding ? 0.95 : duck ? -0.75 : air ? s.UpSpeed > 0 ? -0.3 : 0.05 : m.Brake > 0.1 ? 0.35 : run ? -0.2 - Clamp((s.TopSpeed - s.Speed) * 0.02, 0, 0.2) : close ? -0.3 : -0.1, rate, dt);
            var facing = !fight ? null : s.Fight.Combo?.Foe ?? s.Fight.Attack?.Foe ?? (close ? m.Foe : s.Fight.Front); // in a fight he turns to whoever is coming at him
            m.Yaw = Ease(m.Yaw, facing != null ? Clamp(Math.Atan2(x - facing.X, Math.Max(0.5, s.D + facing.Z - d)), -0.9, 0.9) : -turned, 22, dt); m.Roll = Ease(m.Roll, Clamp(m.Vx * -0.034, -0.5, 0.5) + (sliding ? 0.2 : 0), 20, dt);
            if (s.Safe > 0 && s.Time * 16 % 2 < 0.8 && s.Mode != Mode.Lose) return; // blinks after a hit

            var v = m.Moves; var w = InHand(s); bool two = w.Two && fight; HeroArms(s, m, two, fight, sliding || duck, air || lifted, dt); var p = v.Now; Figure f;
            if (s.Mode == Mode.Lose) // flat on his back
            {
                m.Fell += dt; double over = Clamp(m.Fell / 0.38, 0, 1); over *= over; AtHip(s.X, Math.Max(y, 0), s.D, 1.42 * over, m.Yaw, 0, Lerp(m.Hip, 0.19, over)); foreach (var g in m.Feet) { g.X = Ease(g.X, s.X + g.Q * 0.22, 16, dt); g.D = Ease(g.D, s.D + Lerp(0.1, 0.85, over), 16, dt); g.Y = Math.Max(y, 0); }
                f = Enter(this, Role.Hero, Pen.Base); Planted(f, m); p = Pose.Mix(p, sprawled, over); p.Lean *= 1 - over; Strike(f, w, p); f.Floor = floor; return;
            }
            if (onWall) { m.Cling = Ease(m.Cling, Spare - 0.25, 18, dt); Pen.At(s.X + s.Wall * m.Cling, y, s.D, -0.12, 0, s.Wall * 0.95); phase += s.Speed * dt / stride; f = OnWall(); }
            else
            {
                double hip = m.Hip - squash - p.Sink * 0.8 + (striding ? Math.Abs(pump) * 0.09 - 0.03 : fight ? Math.Sin(s.Time * 5) * 0.012 : 0) + (m.Push > 0 ? 0.06 : 0);
                AtHip(x, y, d, m.Pitch, m.Yaw, m.Roll, hip); f = Enter(this, Role.Hero, Pen.Base); Planted(f, m);
            }
            if (striding || onWall) { p.Twist += pump * 0.14 * (v.Act == Act.Carry ? 1 : 0.3); if (v.Act == Act.Carry) { p.Off += new Vec(-0.06, 0.1, 0.34) * pump; p.Hand += new Vec(0, 0.05, -0.12) * pump; } }
            Strike(f, w, p, clashAt); f.Floor = floor; if (s.Weapon != Weapon.Hook && s.Has(Power.Reach)) f.Long = 1.4; if (v.Act == Act.Clash) { v.Settle(pointed); f.Beat = beat; } f.TrailRight = v.Act == Act.Strike && v.At > 0.3 && v.At < 3;
            if (s.Weapon == Weapon.Hook && hook > 0) Throw(s, f);
        }

        Figure OnWall() // his feet run along the wall while he leans out from it
        {
            var f = Enter(this, Role.Hero, Pen.Base); f.Face = Turned(Pen.Base, new Vec(0, 0, -1));
            Vec Step(double q) { double p = (phase + (q > 0 ? 0.5 : 0)) * Math.PI * 2; return Pen.Base.Apply(q * 0.12, Math.Max(0, -Math.Sin(p)) * 0.4, -0.45 * Math.Cos(p)); }
            f.FootLeft = Step(-1); f.FootRight = Step(1); return f;
        }

        void Throw(Run s, Figure f) // the chain flies out to whatever it caught
        {
            var way = new Vec(hookAt.X - s.X, 0, -(hookAt.Z - s.D)); double n = Math.Max(0.5, Hypot(way.X, way.Z)); f.AimRight = way * (1 / n); f.HandRight = Pen.Base.Apply(0.28, 1.25, -0.42); f.Right = Part.None; f.TrailRight = false; Pen.Home(); double turn = Math.Atan2(way.X, way.Z), reach = Math.Max(0.3, n - 0.6); int links = Math.Max(1, (int)Math.Round(reach));
            for (int i = 0; i < links; i++) { double k = 0.4 + (i + 0.5) * reach / links; Pen.Put(Part.Chain, s.X + way.X / n * k, s.Y + 1.15, -s.D + way.Z / n * k, 2, 2, reach / links, 0, turn); }
            Pen.Put(Part.Hook, s.X + way.X / n * (n - 0.2), s.Y + 1.15, -s.D + way.Z / n * (n - 0.2), 1.7, 1.7, 1.7, 0, turn);
        }

        // ---------- What his arms are doing ----------
        static readonly Pose
            carry = Hold(-0.44, 0.94, -0.12, -0.3, -0.12, -0.95, -0.1).Free(0.42, 0.98, 0.16), carryHammer = Hold(-0.36, 1.08, 0.22, -0.16, 0.6, -0.78, -0.1).Free(0.42, 0.98, 0.16), carryHook = Hold(-0.42, 0.96, 0.14, -0.1, 0.5, 0.85, -0.1).Free(0.42, 0.98, 0.16),
            atEase = Hold(-0.36, 0.86, 0.1, -0.28, -0.55, 0.45).Free(0.34, 0.86, 0), flying = Hold(-0.62, 1.3, -0.16, -0.5, 0.1, -0.85, -0.2).Free(0.62, 1.42, 0.12), ducking = Hold(-0.5, 0.98, 0.04, -0.4, -0.02, -0.9, -0.3).Free(0.46, 0.86, 0.14),
            guardTwo = Hold(-0.2, 1.06, 0.38, -0.3, 0.86, 0.42, -0.25, 0.06), guardOne = Hold(-0.34, 1.16, 0.38, 0, 0.8, 0.6, -0.3, 0.06).Free(0.3, 1.12, 0.38),
            catchLeft = Hold(-0.2, 1.2, 0.42, 0.8, 0.4, 0.4, 0.15, 0.12, 0, 0.12), catchRight = Hold(0.14, 1.2, 0.44, -0.8, 0.4, 0.4, 0.3, 0.12, 0, 0.12), // held across to meet a blow from his left or right
            sentLeft = Hold(0.12, 1.4, 0.44, 0.92, 0.36, -0.1, 0.65, 0.1, -0.08, 0.04), sentRight = Hold(-0.44, 1.36, 0.3, -0.92, 0.36, -0.1, -0.65, 0.1, 0.08, 0.04); // and thrown out wide, taking the other blade with it
        const double Quick = 0.05; // seconds from a tap to his blade being on them

        static Arm InHand(Run s) => s.Weapon == Weapon.Sword ? new Arm(Part.Sword, 1.3, true) : s.Weapon == Weapon.Hammer ? new Arm(Part.Hammer, 1.05, true) : new Arm(Part.Hook, 0.62);

        void HeroArms(Run s, Body m, bool two, bool fight, bool lowDown, bool off, double dt)
        {
            var v = m.Moves; double hold = HoldFor(m.Clean); Pose Hands(Pose p) => two ? p : p.Free(0.44, 1.12, 0.02);
            if (m.Parry >= 0) { bool locked = m.Parry <= hold; m.Parry += locked ? beat : dt; if (locked && m.Parry > hold) m.Slip = m.Clean ? 0.06 : 0.26; if (m.Parry > hold + 0.24) m.Parry = -1; }
            if (m.Cut >= 0) { m.Cut += m.Cut < Quick ? beat : dt; if (m.Cut > Quick + 0.17) m.Cut = -1; }
            var act = m.Parry >= 0 ? m.Parry <= hold ? Act.Clash : Act.Follow : m.Cut >= 0 ? Act.Strike : lowDown ? Act.Duck : off ? Act.Air : s.Mode == Mode.Win ? Act.Wait : fight ? Act.Guard : Act.Carry;
            if (act != v.Act || m.Fresh || m.Parry >= 0 && m.Parry <= beat) v.Start(act);
            if (act == Act.Strike && m.Fresh) { v.Cut(m.Way == 'l' ? two ? fromRight : oneRight : m.Way == 'r' ? two ? fromLeft : oneLeft : m.Way == 'u' ? two ? rising : oneRising : two ? slam : oneSlam); } m.Fresh = false;
            switch (act)
            {
                case Act.Clash: var meet = m.Caught ? Pose.Mix(oneRight[1], oneRight[2], 0.7) : Hands(clashHand > 0 ? catchLeft : catchRight); meet.Aimed = 1; v.Become(meet, Snap, beat); break;
                case Act.Follow: v.Become(Hands(clashHand > 0 ? sentLeft : sentRight), m.Clean ? 0.08 : 0.12, dt); break;
                case Act.Strike: v.GoTo(m.Cut < Quick ? 0.4 + m.Cut / Quick * 1.6 : 2 + Math.Min(1, (m.Cut - Quick) / 0.1)); break;
                case Act.Duck: v.Become(ducking, 0.09, dt); break;
                case Act.Air: v.Become(flying, 0.12, dt); break;
                case Act.Wait: v.Become(atEase, 0.3, dt); break;
                case Act.Guard: v.Become(two ? guardTwo : guardOne, 0.2, dt); break;
                default: v.Become(s.Weapon == Weapon.Hammer ? carryHammer : s.Weapon == Weapon.Hook ? carryHook : carry, 0.18, dt); break;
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
    }
}
