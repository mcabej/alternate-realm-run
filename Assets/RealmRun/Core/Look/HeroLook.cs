using System;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>You: where you stand, how you lean, and which clip your body plays. What your arms do is in HeroArms.</summary>
    sealed class HeroLook
    {
        sealed class HeroStance
        {
            // Vx: how fast he goes sideways. Ox, Oz: how far he has stepped in to hit. Hard: how hard he landed
            public double Vx,
                WasX,
                Pitch,
                Yaw,
                Roll,
                Land,
                Hard,
                Brake,
                Close,
                Ox,
                Oz,
                Trail,
                Cling,
                Slip,
                Fell,
                Air,
                Slid,
                Won,
                Dodge,
                Up = 9; // seconds since he was on his back
            public Foe Foe;
            public int Aside;
            public bool Reels; // from a hit
            public readonly HeroArms Arms = new HeroArms();

            public double Bend => Land > 0 ? Math.Sin(Land / 0.2 * Math.PI) : 0;

            public HeroStance(double x)
            {
                WasX = x;
            }
        }

        const double rise = 0.26, // seconds from the end of a slide to his next stride
            footing = 0.93; // where in the run that is: the clip ends in it, and a jump comes down in it, left foot first

        readonly Pen pen;
        readonly Cast cast;
        readonly Debris debris;
        readonly CameraWork camera;
        readonly Clash clash;
        readonly Hits hits;
        readonly HookChain chain = new HookChain();
        HeroStance me; // nothing until you have been seen
        bool cutLeft;
        double strides;

        public HeroLook(Pen pen, Cast cast, Debris debris, CameraWork camera, Clash clash, Hits hits)
        {
            this.pen = pen;
            this.cast = cast;
            this.debris = debris;
            this.camera = camera;
            this.clash = clash;
            this.hits = hits;
        }

        /// <summary>How often a foot of his came down on the run. Even: the left one.</summary>
        public int Steps { get; private set; }

        /// <summary>The way his last cut went: l, r, u or d.</summary>
        public char Way { get; private set; } = 'r';

        /// <summary>How far he sinks into his knees as he lands.</summary>
        public double Dip => me == null ? 0 : me.Bend * me.Hard * 0.3;

        /// <summary>How fast he goes sideways.</summary>
        public double Drift => me?.Vx ?? 0;

        /// <summary>Where he is seen: in a fight he steps in to hit, whatever the rules say.</summary>
        public (double X, double D) Place(Run s) => (s.You.X + (me?.Ox ?? 0), s.You.D + (me?.Oz ?? 0));

        public void Clear()
        {
            me = null;
            chain.Clear();
        }

        public void Seen(Run s, GameEvent e)
        {
            if (e.Kind == EventKind.Cut)
            {
                cutLeft = !cutLeft;
                if (s.Gear.Weapon == Weapon.Hook)
                    chain.Throw(new Vec(e.X, e.Y + 1, e.Z));
            }
            if (me == null)
                return;
            switch (e.Kind)
            {
                case EventKind.Cut:
                    Slice(cutLeft ? 'l' : 'r');
                    break;
                case EventKind.Jump:
                    me.Land = 0;
                    debris.Dust(s.You.X, Math.Max(0, s.You.Y - 0.1), s.You.D, 7, 3, s.You.Speed * 0.4);
                    break;
                case EventKind.Kick:
                    debris.Dust(Math.Sign(s.You.X) * Edges.Room * 0.97, s.You.Y + 0.4, s.You.D, 7, 3, s.You.Speed * 0.5);
                    break;
                case EventKind.Land:
                    double hard = Clamp((e.X - 0.12) * 2.4, 0, 1);
                    if (hard <= 0)
                        break;
                    me.Land = 0.2;
                    me.Hard = hard;
                    debris.Dust(s.You.X, s.You.Y, s.You.D, (int)Math.Floor(4 + hard * 8 + 0.5), 3, s.You.Speed * 0.55);
                    camera.Shake(hard * 0.07);
                    break;
                case EventKind.Fight:
                    me.Brake = 0.4;
                    debris.Dust(s.You.X, 0, s.You.D + 0.4, 14, 3, 3);
                    break;
                case EventKind.Hit:
                    Slice(s.Moment.SwingSide > 0 ? 'r' : 'l');
                    break;
                case EventKind.Slash:
                    Slice(e.Way);
                    break;
                case EventKind.Parry:
                    me.Arms.Meet(e.Flag, caught: false);
                    break;
                case EventKind.Clash:
                    me.Arms.Meet(false, caught: true);
                    break;
            }
        }

        void Slice(char way)
        {
            Way = way;
            me.Arms.Slice(way);
        }

        public void Draw(Run s)
        {
            double dt = cast.Time.Tick;
            chain.Pass(cast.Time.Real);
            var m = me ?? (me = new HeroStance(s.You.X));
            bool run = s.Mode == Mode.Run,
                fight = s.Fight != null && s.Mode != Mode.Win,
                onWall = s.You.Wall != 0,
                lifted = s.You.Carried,
                air = !s.You.Grounded && !onWall && !lifted;
            bool sliding = s.You.SlideLeft > 0 && s.You.Grounded && run,
                duck = s.You.SlideLeft > 0 && s.You.Grounded && fight;
            double floor = s.You.FloorUnder(s.Course);
            if (dt > 0)
            {
                m.Vx = Ease(m.Vx, Clamp((s.You.X - m.WasX) / dt, -SideSpeed, SideSpeed), 28, dt);
                m.WasX = s.You.X;
                m.Land = Math.Max(0, m.Land - dt);
                m.Brake = Math.Max(0, m.Brake - dt);
                m.Close = Math.Max(0, m.Close - dt);
            }
            // In a fight he steps in to hit and stays in while he keeps hitting, then steps back out
            if (s.Fight?.Lunge != null)
            {
                m.Close = 0.4;
                m.Foe = s.Fight.Lunge.Foe;
            }
            bool dark = fight && s.Fight.Attack != null && !s.Fight.Attack.Now.Kind.CanParry,
                close = fight && m.Close > 0 && m.Foe != null && !dark && Math.Abs(s.You.TargetX - s.You.X) < 0.3;
            double gx = close ? Clamp((m.Foe.X - s.You.X) * 0.72, -2.2, 2.2) : 0,
                gz = close ? Math.Max(0, m.Foe.Z - 0.7 - m.Foe.Size * 0.6) : 0,
                hop = Math.Min(1, (close ? 17 : 8) * dt / Math.Max(0.001, Hypot(gx - m.Ox, gz - m.Oz)));
            m.Ox += (gx - m.Ox) * hop;
            m.Oz += (gz - m.Oz) * hop;
            if (!onWall)
                m.Cling = 0;
            m.Slip = Ease(m.Slip, 0, 8, dt);
            double x = s.You.X + m.Ox,
                d = s.You.D + m.Oz - m.Slip,
                y = s.You.Y;

            bool low = m.Slid > 0 && !sliding && run && !air && !lifted;
            m.Up =
                low ? 0
                : sliding || air || lifted || !run ? 9
                : m.Up + dt;
            bool rising = m.Up < rise; // out of a slide he pushes himself up off his hand and over his front foot
            bool striding = run && !air && !sliding && !lifted && !rising;
            if (rising || run && air)
                strides = Math.Floor(strides) + footing;
            double stride = 3.1 + s.You.Speed * 0.16,
                was = strides;
            if (striding)
                strides += s.You.Speed * dt / stride;
            bool steps = striding && Math.Floor(strides * 2) > Math.Floor(was * 2);
            if (steps)
                Steps += ((int)Math.Floor(strides * 2) - Steps) % 2 == 0 ? 2 : 1;
            if (steps && !onWall && Math.Abs(m.Vx) > 5)
                debris.Dust(x, y, d + 0.3, 2, 2, s.You.Speed * 0.5);
            if (sliding && (m.Trail += dt) > 0.025)
            {
                m.Trail = 0;
                debris.Dust(x, y, d + 0.5, 2, 3, s.You.Speed * 0.45, 0.16);
            }
            m.Air = air || lifted ? m.Air + dt : 0;
            m.Slid = sliding || duck ? m.Slid + dt : 0;
            m.Won = s.Mode == Mode.Win ? m.Won + dt : 0;
            if (fight && Math.Abs(m.Vx) > 5 && s.You.Grounded && !duck && m.Dodge <= 0)
            {
                m.Dodge = 0.34;
                m.Aside = Math.Sign(m.Vx);
                debris.Dust(x, y, d, 3, 2);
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
                m.Cling = Ease(m.Cling, Edges.Spare - 0.25, 18, dt);
                pen.At(s.You.X + s.You.Wall * m.Cling, y, s.You.D, -0.12, 0, s.You.Wall * 0.95);
            }
            else
                pen.At(x, s.Mode == Mode.Lose ? Math.Max(y, 0) : y, d, m.Pitch, m.Yaw, m.Roll);
            var f = cast.Enter(this, Roles.Hero, pen.Base);
            f.Floor = floor;
            f.Aloft = onWall || lifted; // what he is pulled up onto is above his feet for a while
            f.Rise = SlopeAt(s, floor);
            f.Hidden = hits.Now.Blinks(s);
            f.Right = Wielding.InHand(s.Gear.Weapon);
            f.Planted = !run && s.You.Grounded;
            if (s.Gear.Weapon != Weapon.Hook && s.Gear.Has(Power.Reach))
                f.Long = 1.4;
            var legs =
                sliding ? Act.Slide
                : duck ? Act.Duck
                : air || lifted ? Act.Air
                : m.Dodge > 0 ? Act.Dodge
                : fight ? Act.Guard
                : s.Mode == Mode.Win ? Act.Wait
                : Act.Run;
            var arms = m.Arms;
            double reeling = hits.Now.Reels;
            if (reeling >= 0 && !m.Reels)
                arms.Drop();
            m.Reels = reeling >= 0;
            arms.Pass(cast.Time, legs, clash.Hand, s.Gear.Weapon, fight);
            if (arms.Pushed > 0)
                m.Slip = arms.Pushed;
            f.Cue = arms.Cue;
            if (arms.Keen)
                f.Beat = cast.Time.Beat;

            // The whole of him, or on the run only his legs
            if (s.Mode == Mode.Lose)
            {
                m.Fell += dt;
                f.Play(Clips.Fall, 0.12 + m.Fell * 1.2, 0.08);
                f.Beaten = true;
                f.Planted = false;
                f.Floor = floor;
                return;
            }
            if (sliding)
                f.Play(Clips.SlideIn, m.Slid < 0.26 ? 0.14 + m.Slid * 1.4 : Math.Min(0.6, 0.5 + (m.Slid - 0.26) * 0.2), 0.18);
            else if (duck)
                f.Play(Clips.DodgeLeft, 0.12 + Math.Min(0.28, m.Slid * 2.4), 0.06);
            else if (lifted)
                f.Loop(Clips.JumpHang, s.Time, 0.15);
            else if (air)
            {
                if (s.You.UpSpeed > 1)
                    f.Play(Clips.JumpUp, Math.Min(0.95, 0.24 + m.Air * 1.5), 0.08);
                else
                    f.Play(Clips.JumpDown, 0.5, 0.22);
            }
            else if (rising)
            {
                f.Play(Clips.SlideOut, 0.15 + m.Up / rise * 0.35, 0.05);
                f.Gaze = 0.5;
            }
            else if (run)
            {
                f.Play(Clips.Run, Clips.RunAt(strides, stride), 0.14);
                f.Gaze = 0.5;
            }
            else if (s.Mode == Mode.Win && !arms.Busy)
            {
                if (m.Won < 1.9)
                {
                    f.Play(Clips.Cheer, m.Won, 0.25);
                    f.Raised = Clamp(Math.Min(m.Won, 1.3 - m.Won) / 0.3, 0, 1);
                    if (m.Won > 1.1)
                    {
                        f.Above(Clips.Shouldered, m.Won);
                        f.Shouldered = 1;
                        f.ArmsEase = 0.4;
                    }
                }
                else
                    f.Wait(m.Won, 0.4);
            }
            else if (arms.Busy)
                arms.Play(f);
            else if (m.Dodge > 0)
            {
                f.Play(m.Aside < 0 ? Clips.DodgeLeft : Clips.DodgeRight, 0.1 + (0.34 - m.Dodge) * 1.7, 0.07);
                f.Gaze = 0.5;
            }
            else
            {
                Wielding.Stand(f, s.Gear.Weapon, s.Time);
                f.Gaze = 0.4;
            }

            if (arms.Busy)
                arms.Lead(f, clash.At);
            else if (m.Reels)
                Reel(f, reeling, stands: fight && !duck);
            else if (fight && !duck)
                Wielding.OnGuard(f, s.Gear.Weapon, s.Time);
            else if (run && !sliding)
                Wielding.Carry(f, s.Gear.Weapon, s.Time);
            if (m.Land > 0)
                f.Sink =
                    m.Bend
                    * (
                        run ? 0.16
                        : m.Dodge > 0 ? 0.12
                        : 0.3
                    )
                    * m.Hard
                    * Math.Max(0, 1 - m.Slid / 0.08);
            if (m.Brake > 0 && fight && !arms.Busy)
                f.Sink = Math.Max(f.Sink, Math.Min(1, m.Brake * 5) * 0.16);
            if (s.Gear.Weapon == Weapon.Hook && chain.Out)
                chain.Draw(pen, s.You, f);
        }

        // stands: all of him feels it. Otherwise his legs go on
        static void Reel(Person f, double since, bool stands)
        {
            if (stands)
                f.Play(Clips.Hurt, since * 0.95, 0.04);
            else
                f.Above(Clips.Hurt, since * 0.95);
            f.ArmsEase = 0.04;
        }

        // On a ramp one foot stands higher than the other. Where the floor steps up or drops away there is no slope to follow
        static double SlopeAt(Run s, double floor)
        {
            double rise = s.You.FloorUnder(s.Course, 0.3) - floor,
                fell = floor - s.You.FloorUnder(s.Course, -0.3);
            return Math.Abs(rise) < 0.3 && Math.Abs(fell) < 0.3 ? (rise + fell) / 0.6 : 0;
        }
    }
}
