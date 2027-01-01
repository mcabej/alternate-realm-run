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
                MovedX,
                MovedD,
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
                Dodge,
                Up = 9;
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
            var m = me ?? (me = new Body(s.X));
            bool run = s.Mode == Mode.Run,
                fight = s.Fight != null && s.Mode != Mode.Win,
                onWall = s.Wall != 0,
                lifted = s.Carry != 0,
                air = !s.Grounded && !onWall && !lifted;
            bool sliding = s.SlideLeft > 0 && s.Grounded && run,
                duck = s.SlideLeft > 0 && s.Grounded && fight;
            double floor = s.FloorAt(s.X, s.D);
            if (dt > 0)
            {
                m.Vx = Ease(m.Vx, Clamp((s.X - m.WasX) / dt, -SideSpeed, SideSpeed), 28, dt);
                m.WasX = s.X;
                m.Land = Math.Max(0, m.Land - dt);
                m.Push = Math.Max(0, m.Push - dt);
                m.Brake = Math.Max(0, m.Brake - dt);
                m.Close = Math.Max(0, m.Close - dt);
            }
            // In a fight he steps in to hit and stays in while he keeps hitting, then steps back out
            if (s.Lunge != null)
            {
                m.Close = 0.4;
                m.Foe = s.Lunge.Foe;
            }
            bool red = fight && s.Fight.Attack != null && s.Fight.Attack.Now.Kind != BlowKind.Cut,
                close = fight && m.Close > 0 && m.Foe != null && !red && Math.Abs(s.TargetX - s.X) < 0.3;
            double gx = close ? Clamp((m.Foe.X - s.X) * 0.72, -2.2, 2.2) : 0,
                gz = close ? Math.Max(0, m.Foe.Z - 0.7 - FightTuning.Of(m.Foe.Kind).Size * 0.6) : 0,
                hop = Math.Min(1, (close ? 17 : 8) * dt / Math.Max(0.001, Hypot(gx - m.Ox, gz - m.Oz)));
            m.Ox += (gx - m.Ox) * hop;
            m.Oz += (gz - m.Oz) * hop;
            if (!onWall)
                m.Cling = 0;
            m.Slip = Ease(m.Slip, 0, 8, dt);
            double x = s.X + m.Ox,
                d = s.D + m.Oz - m.Slip,
                y = s.Y;

            bool low = m.Slid > 0 && !sliding && run && !air && !lifted;
            m.Up =
                low ? 0
                : sliding || air || lifted || !run ? 9
                : m.Up + dt;
            bool rising = m.Up < Rise; // out of a slide he pushes himself up off his hand and over his front foot
            bool striding = run && !air && !sliding && !lifted && !rising;
            if (rising || run && air)
                phase = Math.Floor(phase) + Footing;
            double stride = 3.1 + s.Speed * 0.16,
                was = phase;
            if (striding)
                phase += s.Speed * dt / stride;
            if (striding && !onWall && Math.Abs(m.Vx) > 5 && Math.Floor(phase * 2) > Math.Floor(was * 2))
                Dust(x, y, d + 0.3, 2, 2, s.Speed * 0.5);
            if (sliding && (m.Trail += dt) > 0.025)
            {
                m.Trail = 0;
                Dust(x, y, d + 0.5, 2, 3, s.Speed * 0.45, 0.16);
            }
            m.Air = air || lifted ? m.Air + dt : 0;
            m.Slid = sliding || duck ? m.Slid + dt : 0;
            m.Won = s.Mode == Mode.Win ? m.Won + dt : 0;
            if (fight && Math.Abs(m.Vx) > 5 && s.Grounded && !duck && m.Dodge <= 0)
            {
                m.Dodge = 0.34;
                m.Aside = Math.Sign(m.Vx);
                Dust(x, y, d, 3, 2);
            }
            else
                m.Dodge = Math.Max(0, m.Dodge - dt);

            // The body turns and leans into a move
            double turned = run ? Clamp(m.Vx / Math.Max(9, s.Speed) * 1.1, -0.85, 0.85) : 0;
            m.Pitch = Ease(
                m.Pitch,
                sliding || duck || air || lifted ? 0
                    : m.Brake > 0.1 ? 0.3
                    : run ? -0.04 - Clamp((s.TopSpeed - s.Speed) * 0.02, 0, 0.2)
                    : 0,
                sliding || duck ? 34 : 20,
                dt
            );
            var facing = !fight ? null : s.Fight.Combo?.Foe ?? s.Fight.Attack?.Foe ?? (close ? m.Foe : s.Fight.Front); // in a fight he turns to whoever is coming at him
            m.Yaw = Ease(
                m.Yaw,
                facing != null ? Clamp(Math.Atan2(x - facing.X, Math.Max(0.5, s.D + facing.Z - d)), -0.9, 0.9) : -turned,
                22,
                dt
            );
            m.Roll = Ease(m.Roll, run ? Clamp(m.Vx * -0.026, -0.4, 0.4) : 0, 20, dt);

            if (onWall)
            {
                m.Cling = Ease(m.Cling, Spare - 0.25, 18, dt);
                Pen.At(s.X + s.Wall * m.Cling, y, s.D, -0.12, 0, s.Wall * 0.95);
            }
            else
                Pen.At(x, s.Mode == Mode.Lose ? Math.Max(y, 0) : y, d, m.Pitch, m.Yaw, m.Roll);
            var f = Enter(this, Role.Hero, Pen.Base);
            f.Floor = floor;
            f.Aloft = onWall || lifted; // what he is pulled up onto is above his feet for a while
            f.Rise = SlopeAt(s, floor);
            f.Hidden = s.Safe > 0 && s.Time * 16 % 2 < 0.8 && s.Active; // blinks after a hit
            f.Right = InHand(s);
            f.Planted = !run && s.Grounded;
            if (s.Weapon != Weapon.Hook && s.Has(Power.Reach))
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
                Play(f, Clip.SlideIn, m.Slid < 0.26 ? 0.14 + m.Slid * 1.4 : Math.Min(0.6, 0.5 + (m.Slid - 0.26) * 0.2), 0.18);
            else if (duck)
                Play(f, Clip.DodgeLeft, 0.12 + Math.Min(0.28, m.Slid * 2.4), 0.06);
            else if (lifted)
                Loop(f, Clip.JumpHang, s.Time, 0.15);
            else if (air)
            {
                if (s.UpSpeed > 1)
                    Play(f, Clip.JumpUp, Math.Min(0.95, 0.24 + m.Air * 1.5), 0.08);
                else
                    Play(f, Clip.JumpDown, 0.5, 0.22);
            }
            else if (rising)
            {
                Play(f, Clip.SlideOut, 0.15 + m.Up / Rise * 0.35, 0.05);
                f.Gaze = 0.5;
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
                    f.Raised = Clamp(Math.Min(m.Won, 1.3 - m.Won) / 0.3, 0, 1);
                    if (m.Won > 1.1)
                    {
                        f.Arms = Clip.AtEase;
                        f.ArmsAt = m.Won;
                        f.ArmsEase = 0.4;
                    }
                }
                else
                    Loop(f, Clip.AtEase, m.Won, 0.4);
            }
            else if (busy)
                Play(f, v.Swing.Clip, v.Swing.Time(v.At), 0.12); // his blade is there at once, and his legs follow
            else if (m.Dodge > 0)
            {
                Play(f, m.Aside < 0 ? Clip.DodgeLeft : Clip.DodgeRight, 0.1 + (0.34 - m.Dodge) * 1.7, 0.07);
                f.Gaze = 0.5;
            }
            else
            {
                if (s.Weapon != Weapon.Hook)
                    Loop(f, GuardOf(s.Weapon), s.Time, 0.24);
                else
                    Loop(f, Clip.Ready, s.Time * 1.2, 0.24);
                f.Gaze = 0.4;
            }

            if (busy)
            {
                f.ArmsEase = act == Act.Clash ? Snap : Quick;
                if (f.Move != v.Swing.Clip)
                {
                    f.Arms = v.Swing.Clip;
                    f.ArmsAt = v.Swing.Time(v.At);
                }
            }
            if (busy)
            {
                f.Grip = v.Swing.Two ? 1 : 0;
                f.Gaze = 0.6;
                f.Aimed = act == Act.Clash ? 1 : 0;
                f.Through = clashAt;
                bool cuts = act == Act.Strike && v.At > 1 && v.At < 3;
                f.TrailRight = cuts;
            }
            else if (fight && !duck)
                OnGuard(s, f);
            else if (run && !sliding)
                Carry(f, s.Weapon, s.Time);
            if (m.Land > 0)
                f.Sink =
                    Math.Sin(m.Land / 0.2 * Math.PI)
                    * (
                        run ? 0.16
                        : m.Dodge > 0 ? 0.12
                        : 0.3
                    )
                    * m.Hard
                    * Math.Max(0, 1 - m.Slid / 0.08);
            if (m.Brake > 0 && fight && !busy)
                f.Sink = Math.Max(f.Sink, Math.Min(1, m.Brake * 5) * 0.16);
            if (s.Weapon == Weapon.Hook && hook > 0)
                Throw(s, f);
        }

        // On a ramp one foot stands higher than the other. Where the floor steps up or drops away there is no slope to follow
        static double SlopeAt(Run s, double floor)
        {
            double rise = s.FloorAt(s.X, s.D + 0.3) - floor,
                fell = floor - s.FloorAt(s.X, s.D - 0.3);
            return Math.Abs(rise) < 0.3 && Math.Abs(fell) < 0.3 ? (rise + fell) / 0.6 : 0;
        }

        const double Rise = 0.26,
            Footing = 0.93; // seconds from the end of a slide to his next stride, and where in the run that is: the clip ends in it, and a jump comes down in it, left foot first

        static Clip GuardOf(Weapon w) => w == Weapon.Hammer ? Clip.Hasso : Clip.Chudan;

        // In a fight he has it ready, each in a guard of its own: the sword in both hands with its point at them, the hammer in both hands up by his shoulder, the hook in one hand before him
        void OnGuard(Run s, Figure f)
        {
            if (s.Weapon == Weapon.Hook)
                return;
            var guard = GuardOf(s.Weapon);
            f.Grip = 1;
            if (f.Move != guard)
            {
                f.Arms = guard;
                f.ArmsAt = s.Time % Clips.LengthOf(guard);
            }
        }

        // On the run he has a sword or a hammer in both hands up by his right shoulder, as a swordsman charges, so every cut starts from where a cut starts. A hook he holds ready in front of him, as in a fight
        const double Recover = 0.28; // seconds from the end of a cut until it is back up. In half of that the blade whips round faster than in the cut itself

        public static void Carry(Figure f, Weapon w, double time)
        {
            bool runs = f.Move == Clip.Run;
            if (runs)
                f.ArmsEase = Math.Max(f.Ease, Recover);
            if (w == Weapon.Hook)
            {
                f.Arms = Clip.Ready;
                f.ArmsAt = time * 1.2 % Clips.LengthOf(Clip.Ready);
                return;
            }
            f.Arms = runs ? Clip.SwordRun : Clip.Hasso;
            f.ArmsAt = runs ? f.At : 0.6;
            f.Grip = 1;
        }

        void Throw(Run s, Figure f) // the chain flies out to whatever it caught
        {
            var way = new Vec(hookAt.X - s.X, 0, -(hookAt.Z - s.D));
            double n = Math.Max(0.5, Hypot(way.X, way.Z));
            f.AimRight = way * (1 / n);
            f.HandRight = Pen.Base.Apply(0.28, 1.25, -0.42);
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
                Pen.Put(Part.Chain, s.X + way.X / n * k, s.Y + 1.15, -s.D + way.Z / n * k, 2, 2, reach / links, 0, turn);
            }
            Pen.Put(Part.Hook, s.X + way.X / n * (n - 0.35), s.Y + 1.15, -s.D + way.Z / n * (n - 0.35), 1, 1, 1, 0, turn);
        }

        // ---------- What his arms are doing ----------
        const double Quick = 0.05; // seconds from a tap to his blade being on them

        static Part InHand(Run s) =>
            s.Weapon == Weapon.Sword ? Part.Sword
            : s.Weapon == Weapon.Hammer ? Part.Hammer
            : Part.Hook;

        static Swing CutOf(char way, int nth, Weapon w) =>
            w != Weapon.Hook
                ? way == 'l'
                    ? twoLeftward[nth / 2 % 2]
                    : way == 'r'
                        ? twoRightward[nth / 2 % 2]
                        : way == 'u'
                            ? kiriage
                            : w == Weapon.Hammer
                                ? slam
                                : kiri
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
            bool two = s.Weapon != Weapon.Hook;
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
            bool parried = m.Parry >= 0 && m.Parry <= beat && (beat > 0 || v.Act != Act.Clash);
            // he meets a blow with one from the same side, and throws it out wide
            if (parried)
                v.Swing =
                    m.Caught || clashHand > 0
                        ? two
                            ? kesaLeft
                            : slashRight
                        : two
                            ? kesaRight
                            : slashLeft;
            if (act == Act.Strike && m.Fresh)
                v.Swing = CutOf(m.Way, m.Cuts++, s.Weapon);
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
