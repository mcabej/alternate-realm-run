using System;
using System.Collections.Generic;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Everybody you fight while you stand still: the groups, the brute and the king.</summary>
    sealed class FoesLook
    {
        readonly Pen pen;
        readonly Cast cast;
        readonly Debris debris;
        readonly CameraWork camera;
        readonly Clash clash;
        readonly HeroLook hero;
        readonly FoeMarks marks;
        readonly Dictionary<Foe, Fighter> stances = new Dictionary<Foe, Fighter>();

        // returned: you sent his wave back, so no blades met. blocker: who has just knocked your cut aside
        bool returned;
        Foe blocker;

        public FoesLook(Pen pen, Cast cast, Debris debris, CameraWork camera, Clash clash, HeroLook hero)
        {
            this.pen = pen;
            this.cast = cast;
            this.debris = debris;
            this.camera = camera;
            this.clash = clash;
            this.hero = hero;
            marks = new FoeMarks(pen);
        }

        public void Clear() => stances.Clear();

        public void Seen(Run s, GameEvent e)
        {
            double d = s.You.D + e.Z;
            switch (e.Kind)
            {
                case EventKind.Hit:
                    debris.Chips(e.Flag ? 7 : 2, e.X, e.Y, d, e.Flag ? Palette.Gold : Palette.Plate, e.Flag ? 5 : 3);
                    if (e.Pressed)
                        debris.Chips(4, e.X, e.Y, d, Palette.White, 4);
                    break;
                case EventKind.Slash:
                    debris.Chips(e.Flag ? 9 : 5, e.X, e.Y, d, e.Flag ? Palette.Gold : Palette.Man, 5);
                    break;
                case EventKind.Parry: // a clash makes the sparks once the blades have met, but a wave that goes back at him never meets his
                    returned = e.Far;
                    if (returned)
                        SendBack(s, e);
                    break;
                case EventKind.Clash:
                    blocker = s.Fight?.Attack?.Foe;
                    double floor = s.Course.FloorAt(e.X, d);
                    if (floor > Course.Bottomless)
                        debris.Dust(e.X, floor, d, 8, 3, s.You.Speed * 0.7);
                    break;
                case EventKind.Stage:
                    var q = e.Foe;
                    if (q == null)
                        break;
                    debris.Dust(q.X, 0, s.You.D + q.Z, 30, 5, -3, 0.2);
                    debris.Chips(18, q.X, q.Y, s.You.D + q.Z, Palette.Red, 9, 0.2);
                    break;
                case EventKind.Swing:
                    e.Blow.Look.Land(debris, camera, e.X, s.You.D, e.Flag);
                    break;
                case EventKind.Break:
                    debris.Chips(16, e.X, e.Y, d, Palette.Gold, 7);
                    break;
                case EventKind.Combo:
                    if (e.Combo != null)
                        debris.Chips(10, e.X, e.Y, d, e.Flag ? Palette.Gold : Palette.Man, 7, 0.22);
                    break;
                case EventKind.Kill:
                    bool big = e.Foe.Body.Downfall.Heavy;
                    debris.Chips(big ? 16 : 5, e.X, e.Y, d, Palette.Man, big ? 8 : 5, big ? 0.22 : 0.14);
                    break;
            }
        }

        // Only his wave met your blade, and it flies back at him
        void SendBack(Run s, GameEvent e)
        {
            var (x, d) = hero.Place(s);
            clash.Meet(new Vec(x, s.You.Y + 1.2, -(d + 0.8)), s.Moment.SwingSide);
            clash.Ring(e.Flag, 0);
            for (int i = -3; i < 4; i++)
                debris.Throw(
                    new Bit
                    {
                        X = s.You.X + i * 0.5,
                        Y = 1.2,
                        D = s.You.D + 1,
                        W = 0.45,
                        H = 0.3,
                        L = 0.24,
                        Color = Palette.White,
                        Part = Parts.Gem,
                        Vx = (e.X - s.You.X - i * 0.5) * 3,
                        Vy = 3,
                        Vd = 26,
                        T = 0.3,
                    }
                );
        }

        /// <summary>Those of a fight that has begun, and where you are in it.</summary>
        public void Draw(Run s)
        {
            if (s.Fight != null)
            {
                marks.Circle(s.You.D, s.Fight.Boss != null);
                foreach (var e in s.Fight.Foes)
                    DrawFoe(s, s.Fight, e, s.You.D);
            }
            foreach (var stance in stances.Values)
                stance.Fall?.Draw(s.Course, pen, cast, debris, camera);
        }

        /// <summary>Those who still wait for you down the hall.</summary>
        public void DrawWaiting(Run s, Arena arena)
        {
            marks.Circle(arena.D, arena.Boss);
            foreach (var e in arena.Foes)
                DrawFoe(s, null, e, arena.D);
        }

        // f: nothing if he still waits. d: where you stand, or the mark he waits on
        void DrawFoe(Run s, Fight f, Foe e, double d)
        {
            double k = e.Size,
                lead = s.Gate.Lead;
            var time = cast.Time;
            var body = e.Body;
            if (!stances.TryGetValue(e, out var o))
                stances[e] = o = new Fighter();
            if (blocker == e)
            {
                blocker = null;
                o.HoldOff();
            }
            o.Feel(e, returned, clash.Clean);
            var bout = new Bout(f, e, lead);
            bool idle = bout.Idle && !o.Locked; // those waiting their turn are pale, so the one to watch stands out
            o.Shake(bout, time, s.Moment.SwingSide, clash.Clean);
            if (e.Dead && !o.Locked)
            {
                o.GoDown(e, d + e.Z);
                return;
            }
            o.Pass(bout, time, lead);
            var (youX, youD) = hero.Place(s);
            double gapX = e.X - youX,
                gapD = Math.Max(0.4, d + e.Z - youD);
            o.Go(bout, time, d + e.Z, gapX, gapD);

            if (f != null && f.Combo == null && f.Target() == e && e.Z < 5)
                marks.Aimed(o.X, o.D, k);
            pen.At(o.X, e.Y, o.D, 0, o.Face, -o.Sway, k);
            var who = cast.Enter(e, body.Role, pen.Base, k);
            who.Floor = 0;
            who.Aloft = e.Y > 0.05;
            who.Heat = bout.Red ? 0.35 + 0.65 * Math.Max(bout.Winds, bout.Warning.Go) : 0;
            who.Cue = o.Moves.Cue;
            body.Arm(who);
            body.Pose(who, e, o, s.Time);
            Color(who, bout, idle);
            if (o.Caught > 0) // your cut stops on his blade
            {
                clash.Meet(who.Body.Apply(body.Shield.X, body.Shield.Y, body.Shield.Z));
                body.Ward(who, clash.At);
                who.Beat = time.Beat;
                if (o.RingsAsHeld(time.Beat))
                    clash.Ring(true, 0);
            }
            if (o.Locked)
            {
                var at = Between(s.You.Y, youX, youD, gapX, gapD, o.Hand, k);
                clash.Meet(at, o.Hand);
                body.Lock(who, o, at);
                who.Beat = time.Beat;
            }
            body.Streak(who, o, o.Cuts(bout), red: o.Blow != null && o.Blow.Kind.Red);
            if (o.Locked && o.RingsAsLocked())
                clash.Ring(o.Clean, 0);

            pen.Home();
            double left = bout.Warning.Left;
            if (bout.Warning.Blow != null && !bout.Red && s.Gate.Glint && left < lead + 0.02 && left > lead - 0.11 && !o.Locked)
                marks.Flash(who.Body.Apply(-o.Swing.Point.X, o.Swing.Point.Y, o.Swing.Point.Z));
            if (f != null && !e.Dead)
                Mark(s, bout, o, idle);
        }

        static void Color(Figure who, in Bout b, bool idle)
        {
            who.Tint =
                b.Broken ? Palette.Gold
                : b.Open ? 0xe0b84a
                : 0xc4c9d6;
            who.Tinted =
                b.Broken ? 0.55
                : b.Open ? 0.35
                : idle ? 0.55
                : 0;
        }

        // Where the blades meet: in front of you, on the side it came from
        static Vec Between(double y, double x, double d, double gapX, double gapD, int hand, double k)
        {
            double apart = Hypot(gapX, gapD),
                ux = gapX / apart,
                ud = gapD / apart,
                wide = hand * (0.3 + (k - 1) * 0.35);
            return new Vec(x + ux * 0.66 - ud * wide, y + 1.5 + (k - 1) * 0.85, -(d + ud * 0.66 + ux * wide));
        }

        // What you have to know of him
        void Mark(Run s, in Bout b, Fighter o, bool idle)
        {
            var e = b.Foe;
            var a = b.Attack;
            double top = e.Flies + e.Body.Tall * e.Size + 0.1;
            if (a != null && b.Fight.Front != e && !b.Broken)
                marks.CutsIn(s.You, e, o.X, top, o.D);
            else if (e.MaxGuard > 0 && !b.Broken && e != b.Fight.Boss && !idle)
                marks.Bars(e, o.X, top, o.D);
            if (a != null && a.Now.Far)
                DrawComing(a, s.You.D);
            else if (a != null && !a.Parried)
                a.Now.Kind.Look.Warn(pen, a, s.You.D, b.Warning.Go);
            if (b.Broken)
                marks.Beat(b.Fight.Combo, s.Gate.Beat, o.X, e.Flies + e.Body.Middle * e.Size, o.D);
        }

        // Everything he sends down the hall in this attack
        void DrawComing(Attack a, double d)
        {
            double left = a.Left;
            for (int j = a.Index; j < a.Blows.Count; j++)
            {
                if (j > a.Index)
                    left += a.Blows[j].After;
                bool sentBack = j == a.Index && a.Parried;
                if (a.Blows[j].Far && !sentBack)
                    a.Blows[j].Kind.Look.Come(pen, a, d, left);
            }
        }
    }
}
