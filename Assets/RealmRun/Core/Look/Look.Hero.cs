using System;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>You.</summary>
    public sealed partial class Look
    {
        // What somebody is busy with. Every change starts from wherever his body is, so nothing snaps
        enum Act
        {
            None,
            Guard,
            Wait,
            Wind,
            Strike,
            Follow,
            Clash,
            Stagger,
            Open,
            Block,
            Hurt,
            Broken,
            Run,
            Air,
            Slide,
            Duck,
            Dodge,
        }

        class Moves
        {
            // Since: seconds into this. At: how far along the swing, see Swing.Time
            public Act Act;
            public double Since,
                At;
            public int Cue;
            public Swing Swing;

            public void Start(Act act)
            {
                Since = Act == Act.None ? 99 : 0;
                Act = act;
                Cue++;
            }
        }

        // Pace: how fast he goes about. Steps: strides taken
        class Stance
        {
            public double LastX = double.NaN,
                LastD = double.NaN,
                Sway,
                Pace,
                Steps;
            public readonly Moves Moves = new Moves();
        }

        sealed class Body : Stance
        {
            // Cut, Parry: seconds since it began. Keen: his arms go on while everything else stands still for a hit
            public double Vx,
                WasX,
                Pitch,
                Yaw,
                Roll,
                Land,
                Hard,
                Push,
                Brake,
                Close,
                Ox,
                Oz,
                Trail,
                Cling,
                Cut = -1,
                Parry = -1,
                Slip,
                Fell,
                Air,
                Slid,
                Won,
                Dodge;
            public char Way;
            public bool Fresh,
                Clean,
                Caught,
                Keen;
            public Foe Foe;
            public int Cuts,
                Aside;

            public Body(double x)
            {
                WasX = x;
            }
        }

        Body me;

        // ---------- You ----------
        void DrawHero(Run s, double dt)
        {
            var m = me ?? (me = new Body(s.You.X));
            bool run = s.Mode == Mode.Run,
                fight = s.Fight != null,
                onWall = s.You.Wall != 0,
                lifted = s.You.Carried,
                air = !s.You.Grounded && !onWall && !lifted;
            bool sliding = s.You.SlideLeft > 0 && s.You.Grounded && run,
                duck = s.You.SlideLeft > 0 && s.You.Grounded && fight;
            double floor = s.Course.FloorAt(s.You.X, s.You.D);
            if (dt > 0)
            {
                m.Vx = Ease(m.Vx, Clamp((s.You.X - m.WasX) / dt, -SideSpeed, SideSpeed), 28, dt);
                m.WasX = s.You.X;
                m.Land = Math.Max(0, m.Land - dt);
                m.Push = Math.Max(0, m.Push - dt);
                m.Brake = Math.Max(0, m.Brake - dt);
                m.Close = Math.Max(0, m.Close - dt);
            }
            // In a fight he steps in to hit and stays in while he keeps hitting, then steps back out
            if (s.Fight?.Lunge != null)
            {
                m.Close = 0.4;
                m.Foe = s.Fight.Lunge.Foe;
            }
            bool red = fight && s.Fight.Attack != null && s.Fight.Attack.Now.Kind != BlowKind.Cut,
                close = fight && m.Close > 0 && m.Foe != null && !red && Math.Abs(s.You.TargetX - s.You.X) < 0.3;
            double gx = close ? Clamp((m.Foe.X - s.You.X) * 0.72, -2.2, 2.2) : 0,
                gz = close ? Math.Max(0, m.Foe.Z - 0.7 - FightTuning.Of(m.Foe.Kind).Size * 0.6) : 0,
                hop = Math.Min(1, (close ? 17 : 8) * dt / Math.Max(0.001, Hypot(gx - m.Ox, gz - m.Oz)));
            m.Ox += (gx - m.Ox) * hop;
            m.Oz += (gz - m.Oz) * hop;
            if (!onWall)
                m.Cling = 0;
            m.Slip = Ease(m.Slip, 0, 8, dt);
            double x = s.You.X + m.Ox,
                d = s.You.D + m.Oz - m.Slip,
                y = s.You.Y;

            bool striding = run && !air && !sliding && !lifted;
            double stride = 3.1 + s.You.Speed * 0.16,
                was = phase;
            if (striding)
                phase += s.You.Speed * dt / stride;
            if (striding && !onWall && Math.Abs(m.Vx) > 5 && Math.Floor(phase * 2) > Math.Floor(was * 2))
                Dust(x, y, d + 0.3, 2, 2, s.You.Speed * 0.5);
            if (sliding && (m.Trail += dt) > 0.025)
            {
                m.Trail = 0;
                Dust(x, y, d + 0.5, 2, 3, s.You.Speed * 0.45, 0.16);
            }
            m.Air = air || lifted ? m.Air + dt : 0;
            m.Slid = sliding || duck ? m.Slid + dt : 0;
            m.Won = s.Mode == Mode.Win ? m.Won + dt : 0;
            if (fight && Math.Abs(m.Vx) > 5 && s.You.Grounded && !duck && m.Dodge <= 0)
            {
                m.Dodge = 0.34;
                m.Aside = Math.Sign(m.Vx);
                Dust(x, y, d, 3, 2);
            }
            else
                m.Dodge = Math.Max(0, m.Dodge - dt);

            // The body turns and leans into a move
            double turned = run ? Clamp(m.Vx / Math.Max(9, s.You.Speed) * 1.1, -0.85, 0.85) : 0;
            m.Pitch = Ease(
                m.Pitch,
                sliding || duck || air || lifted ? 0
                    : m.Brake > 0.1 ? 0.3
                    : run ? -0.04 - Clamp((s.You.TopSpeed - s.You.Speed) * 0.02, 0, 0.2)
                    : 0,
                sliding || duck ? 34 : 20,
                dt
            );
            var facing = !fight ? null : s.Fight.Combo?.Foe ?? s.Fight.Attack?.Foe ?? (close ? m.Foe : s.Fight.Front); // in a fight he turns to whoever is coming at him
            m.Yaw = Ease(
                m.Yaw,
                facing != null ? Clamp(Math.Atan2(x - facing.X, Math.Max(0.5, s.You.D + facing.Z - d)), -0.9, 0.9) : -turned,
                22,
                dt
            );
            m.Roll = Ease(m.Roll, run ? Clamp(m.Vx * -0.026, -0.4, 0.4) : 0, 20, dt);

            if (onWall)
            {
                m.Cling = Ease(m.Cling, Spare - 0.25, 18, dt);
                Pen.At(s.You.X + s.You.Wall * m.Cling, y, s.You.D, -0.12, 0, s.You.Wall * 0.95);
            }
            else
                Pen.At(x, s.Mode == Mode.Lose ? Math.Max(y, 0) : y, d, m.Pitch, m.Yaw, m.Roll);
            var f = Enter(this, Role.Hero, Pen.Base);
            f.Floor = floor;
            f.Aloft = onWall;
            f.Rise = SlopeAt(s, floor);
            f.Hidden = s.Health.Safe > 0 && s.Time * 16 % 2 < 0.8 && s.Active; // blinks after a hit
            f.Right = InHand(s);
            f.Planted = !run && s.You.Grounded;
            if (s.Gear.Weapon != Weapon.Hook && s.Gear.Has(Power.Reach))
                f.Long = 1.4;
            var act = HeroAct(s, m, fight, sliding, duck, air || lifted, dt);
            var v = m.Moves;
            bool busy = act == Act.Strike || act == Act.Follow || act == Act.Clash;
            f.Cue = v.Cue;
            if (m.Keen)
                f.Beat = beat;

            // The whole of him, or on the run only his legs
            if (s.Mode == Mode.Lose)
            {
                m.Fell += dt;
                Play(f, Clip.Fall, 0.12 + m.Fell * 1.2, 0.08);
                f.Planted = false;
                f.Floor = floor;
                return;
            }
            if (sliding)
                Play(f, Clip.SlideIn, m.Slid < 0.15 ? 0.2 + m.Slid * 2 : Math.Min(0.6, 0.5 + (m.Slid - 0.15) * 0.2), 0.09);
            else if (duck)
                Play(f, Clip.DodgeLeft, 0.12 + Math.Min(0.28, m.Slid * 2.4), 0.06);
            else if (lifted)
                Loop(f, Clip.JumpHang, s.Time, 0.15);
            else if (air)
            {
                if (s.You.UpSpeed > 1)
                    Play(f, Clip.JumpUp, Math.Min(0.95, 0.24 + m.Air * 1.5), 0.08);
                else
                    Play(f, Clip.JumpDown, 0.5, 0.22);
            }
            else if (run)
            {
                Play(f, Clip.Run, Clips.RunAt(phase, stride), 0.14);
                f.Gaze = 0.5;
            }
            else if (s.Mode == Mode.Win && !busy)
            {
                if (m.Won < 1.9)
                {
                    Play(f, Clip.Cheer, m.Won, 0.25);
                    if (m.Won > 1.1)
                    {
                        f.Arms = Clip.AtEase;
                        f.ArmsAt = m.Won;
                        f.Ease = 0.4;
                    }
                }
                else
                    Loop(f, Clip.AtEase, m.Won, 0.4);
            }
            else if (busy)
            {
                Play(f, v.Swing.Clip, v.Swing.Time(v.At), act == Act.Clash ? Snap : Quick);
            }
            else if (m.Dodge > 0)
            {
                Play(f, m.Aside < 0 ? Clip.DodgeLeft : Clip.DodgeRight, 0.1 + (0.34 - m.Dodge) * 1.7, 0.07);
                f.Gaze = 0.5;
            }
            else
            {
                Loop(f, Clip.Ready, s.Time * 1.2, 0.24);
                f.Gaze = 0.4;
            }

            if (busy && f.Move != v.Swing.Clip)
            {
                f.Arms = v.Swing.Clip;
                f.ArmsAt = v.Swing.Time(v.At);
                f.Ease = act == Act.Clash ? Snap : Quick;
            }
            if (busy)
            {
                f.Lefty = v.Swing.Two && v.Swing.From < 0;
                f.Grip = v.Swing.Two ? 1 : 0;
                f.Aimed = act == Act.Clash ? 1 : 0;
                f.Through = clashAt;
                bool cuts = act == Act.Strike && v.At > 1 && v.At < 3;
                f.TrailRight = cuts && !f.Lefty;
                f.TrailLeft = cuts && f.Lefty;
            }
            else if (s.Gear.Weapon == Weapon.Hammer && !fight)
                f.Rest = 1;
            else if (fight && !duck)
                OnGuard(s, f);
            else if (run && !sliding)
                Carry(f, s.Gear.Weapon, phase, air || lifted);
            if (m.Land > 0)
                f.Sink = Math.Sin(m.Land / 0.2 * Math.PI) * 0.3 * m.Hard;
            if (m.Brake > 0 && fight && !busy)
                f.Sink = Math.Max(f.Sink, Math.Min(1, m.Brake * 5) * 0.16);
            if (s.Gear.Weapon == Weapon.Hook && hook > 0)
                Throw(s, f);
        }

        // On a ramp one foot stands higher than the other. Where the floor steps up or drops away there is no slope to follow
        static double SlopeAt(Run s, double floor)
        {
            double rise = s.Course.FloorAt(s.You.X, s.You.D + 0.3) - floor,
                fell = floor - s.Course.FloorAt(s.You.X, s.You.D - 0.3);
            return Math.Abs(rise) < 0.3 && Math.Abs(fell) < 0.3 ? (rise + fell) / 0.6 : 0;
        }

        // In a fight he has it ready: the sword and the hook between him and them, the hammer up by his shoulder in both hands, and all of it breathes along with him
        void OnGuard(Run s, Figure f)
        {
            double breath = Math.Sin(s.Time * 2.6) * 0.012;
            f.Near = true; // all of it from his chest
            if (s.Gear.Weapon == Weapon.Hammer)
            {
                Hold(f, new Vec(0.22, breath, -0.43), new Vec(0.40, 0.88, 0.16), new Vec(0, 0.1, -1));
                f.Grip = 1;
            }
            else if (s.Gear.Weapon == Weapon.Hook)
                Hold(f, new Vec(0.46, 0.03 + breath, -0.39), new Vec(0.34, 0.90, -0.10), new Vec(-0.5, 0, -0.85));
            else
                Hold(f, new Vec(0.44, -0.09 + breath, -0.41), new Vec(0.02, 0.60, -0.80), new Vec(0.71, -0.57, -0.42));
        }

        // On the run a blade trails behind him instead of pumping up and down with his fist, but his arm still moves with his shoulders
        public static void Carry(Figure f, Weapon w, double phase, bool air = false)
        {
            double pump = air ? 0 : Math.Sin((phase + 0.08) * Math.PI * 2),
                hop = air ? 0.08 : Math.Cos(phase * Math.PI * 4) * 0.02;
            if (w == Weapon.Hammer)
                f.Rest = 1;
            else if (w == Weapon.Hook)
                Hold(
                    f,
                    new Vec(0.52, 1.0 + hop + pump * 0.03, 0.02 - pump * 0.10),
                    new Vec(0.66, 0.42 + pump * 0.06, 0.60),
                    new Vec(0.2, -0.8, -0.5),
                    0.9
                );
            else
                Hold(
                    f,
                    new Vec(0.50, 0.96 + hop + pump * 0.03, 0.10 - pump * 0.12),
                    new Vec(0.34, -0.16 + pump * 0.06, 0.92),
                    new Vec(-0.87, 0.5, 0),
                    0.9
                ); // the edge is where his wrist has to turn least
        }

        void Throw(Run s, Figure f) // the chain flies out to whatever it caught
        {
            var way = new Vec(hookAt.X - s.You.X, 0, -(hookAt.Z - s.You.D));
            double n = Math.Max(0.5, Hypot(way.X, way.Z));
            f.AimRight = way * (1 / n);
            f.HandRight = Pen.Base.Apply(0.28, 1.25, -0.42);
            f.EdgeRight = Turned(f.Body, new Vec(0, -1, 0));
            f.HoldRight = 1;
            f.Near = false;
            f.Right = Part.None;
            f.TrailRight = false;
            Pen.Home();
            double turn = Math.Atan2(way.X, way.Z),
                reach = Math.Max(0.3, n - 0.6);
            int links = Math.Max(1, (int)Math.Round(reach));
            for (int i = 0; i < links; i++)
            {
                double k = 0.4 + (i + 0.5) * reach / links;
                Pen.Put(Part.Chain, s.You.X + way.X / n * k, s.You.Y + 1.15, -s.You.D + way.Z / n * k, 2, 2, reach / links, 0, turn);
            }
            Pen.Put(Part.Hook, s.You.X + way.X / n * (n - 0.35), s.You.Y + 1.15, -s.You.D + way.Z / n * (n - 0.35), 1, 1, 1, 0, turn);
        }

        // ---------- What his arms are doing ----------
        const double Quick = 0.05; // seconds from a tap to his blade being on them

        static Part InHand(Run s) =>
            s.Gear.Weapon == Weapon.Sword ? Part.Sword
            : s.Gear.Weapon == Weapon.Hammer ? Part.Hammer
            : Part.Hook;

        static Swing CutOf(char way, int nth, bool two) =>
            two
                ? way == 'l'
                    ? heavy
                    : way == 'r'
                        ? heavyBack
                        : way == 'u'
                            ? rising
                            : slam
                : way == 'l'
                    ? cutLeftward[nth / 2 % 2]
                    : way == 'r'
                        ? cutRightward[nth / 2 % 2]
                        : way == 'u'
                            ? rising
                            : leap;

        Act HeroAct(Run s, Body m, bool fight, bool sliding, bool duck, bool off, double dt)
        {
            var v = m.Moves;
            m.Keen = false;
            double hold = HoldFor(m.Clean);
            bool two = s.Gear.Weapon == Weapon.Hammer;
            if (m.Parry >= 0)
            {
                bool locked = m.Parry <= hold;
                m.Parry += locked ? beat : dt;
                m.Keen = locked;
                if (locked && m.Parry > hold)
                    m.Slip = m.Clean ? 0.06 : 0.26;
                if (m.Parry > hold + 0.34)
                    m.Parry = -1;
            }
            if (m.Cut >= 0)
            {
                m.Keen = m.Cut < Quick;
                m.Cut += m.Cut < Quick ? beat : dt;
                if (m.Cut > Quick + (fight ? 0.36 : 0.24))
                    m.Cut = -1;
            }
            var act =
                m.Parry >= 0
                    ? m.Parry <= hold
                        ? Act.Clash
                        : Act.Follow
                    : m.Cut >= 0
                        ? Act.Strike
                        : sliding
                            ? Act.Slide
                            : duck
                                ? Act.Duck
                                : off
                                    ? Act.Air
                                    : m.Dodge > 0
                                        ? Act.Dodge
                                        : fight
                                            ? Act.Guard
                                            : s.Mode == Mode.Win
                                                ? Act.Wait
                                                : Act.Run;
            bool parried = m.Parry >= 0 && m.Parry <= beat;
            // he meets a blow with one from the same side, and throws it out wide
            if (parried)
                v.Swing =
                    m.Caught || clashHand > 0
                        ? two
                            ? heavy
                            : slashRight
                        : two
                            ? heavyBack
                            : slashLeft;
            if (act == Act.Strike && m.Fresh)
                v.Swing = CutOf(m.Way, m.Cuts++, two);
            if (act != v.Act && !(act == Act.Follow && v.Act == Act.Clash) || m.Fresh || parried)
                v.Start(act);
            else
            {
                v.Act = act;
                v.Since += dt;
            }
            m.Fresh = false;
            if (act == Act.Clash)
                v.At = 1.86;
            else if (act == Act.Follow)
                v.At = Along(1.86, m.Parry - hold, 0.09);
            else if (act == Act.Strike)
                v.At = m.Cut < Quick ? 1.3 + m.Cut / Quick * 0.7 : Along(2, m.Cut - Quick, 0.1);
            return act;
        }

        // From a point in a swing on to where the blade has stopped, fast at first, and then back up at the clip's own speed
        static double Along(double from, double t, double takes)
        {
            double k = Math.Min(1, t / takes);
            return t < takes ? Lerp(from, 3, 1 - (1 - k) * (1 - k)) : 3 + (t - takes);
        }

        static double Smooth(double k)
        {
            k = Clamp(k, 0, 1);
            return k * k * (3 - 2 * k);
        }
    }
}
