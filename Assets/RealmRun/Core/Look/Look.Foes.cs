using System;
using System.Collections.Generic;
using static RealmRun.FightTuning;
using static RealmRun.Maths;
using static RealmRun.Moves;

namespace RealmRun
{
    /// <summary>Everybody you fight while you stand still: the groups, the brute and the king.</summary>
    public sealed partial class Look
    {
        readonly Dictionary<Foe, Fighter> stances = new Dictionary<Foe, Fighter>();
        readonly List<Foe> gone = new List<Foe>();

        static readonly double[] throwsBack = { 0.4, 0.62 }; // how far a parry sends him, and a perfect one

        // The next blow he still has to land, and the seconds left. One you parried is over, and a wave has left his hands well before it reaches you
        static Blow NextOf(Attack a, Foe e, out double left, out int nth)
        {
            left = 9;
            nth = 0;
            if (a == null || a.Foe != e)
                return null;
            double t = a.Left;
            Blow last = null;
            for (int j = a.Index; j < a.Blows.Count; j++)
            {
                var b = a.Blows[j];
                if (j > a.Index)
                    t += b.After;
                if (b.Foe != e)
                    break;
                if (j == a.Index && a.Parried)
                    continue;
                last = b;
                nth = j;
                left = b.IsWave ? t - WaveTime : t;
                if (left > -LateBy)
                    return b;
            }
            return last;
        }

        // returned: you sent his wave back, so no blades met. blocker: who has just knocked your cut aside
        bool returned;
        Foe blocker;

        void DrawFoe(Run s, Fight f, Foe e, double d) // no fight yet if he is still waiting down the hall
        {
            double k = e.Size,
                lead = s.Gate.Lead,
                dt = cast.Time.Tick,
                D = d + e.Z;
            var body = e.Body;
            if (!stances.TryGetValue(e, out var o))
                stances[e] = o = body.Appear();
            var m = o.Moves;
            bool parried = e.Recoil > o.Recoil + 1e-6,
                struck = !parried && e.Flinch > o.Flinch + 1e-6;
            o.Recoil = e.Recoil;
            o.Flinch = e.Flinch;
            bool sent = parried && returned;
            if (sent)
                parried = false;
            if (blocker == e)
            {
                blocker = null;
                o.Caught = Snap + Clash.HoldFor(false);
                o.After = 0;
                o.Rang = false;
            }
            if (parried)
            {
                o.Clash = 0;
                o.Rang = false;
                o.Clean = clash.Clean;
                o.Reel = o.After = o.Struck = 0;
                m.Start(Act.Clash);
            }
            if (e.Dead && o.Clash < 0)
            {
                if (o.Down == -1)
                    Fall(e, o, D);
                return;
            }

            // What the rules say he is doing, for the marks on the floor and the colours
            var a = f?.Attack != null && f.Attack.Foe == e ? f.Attack : null;
            Blow now = a?.Now,
                warn = now;
            double warnLeft = a != null ? a.Left : 9;
            if (warn != null && warn.Far)
            {
                int j = a.Index;
                while (j < a.Blows.Count - 1 && warn.IsWave && warnLeft < WaveTime - 0.12)
                {
                    warn = a.Blows[++j];
                    warnLeft += warn.After;
                }
                if (warn.IsWave)
                    warnLeft -= WaveTime;
            }
            bool broken = f?.Combo != null && f.Combo.Foe == e,
                red = warn != null && warn.Kind.Red,
                isOpen = !broken && e.Open > 0,
                front = f == null || f.Front == e;
            double warnGo = warn != null && warnLeft < lead ? Math.Pow(1 - Math.Max(0, warnLeft) / lead, 2.2) : 0;
            double warnWind = warn != null ? Clamp(a.Time / Math.Max(0.1, (warn.After - lead) * 0.75), 0, 1) : 0;
            bool idle = f != null && !front && a == null && e.Open == 0 && o.Clash < 0,
                aside = f != null && !broken && e.Open == 0 && o.Clash < 0 && e != (f.Attack?.Foe ?? f.Combo?.Foe ?? f.Front); // not the one to watch now, even if he is the one in front
            o.Aside = Ease(o.Aside, aside ? 1 : 0, 14, dt);

            // What his arms are doing
            var blow = NextOf(a, e, out double left, out int nth);
            double go = blow != null && left < lead ? Math.Pow(1 - Math.Max(0, left) / lead, 2.2) : 0;
            if (struck)
            {
                o.Struck = 0.2;
                o.Guarded = !isOpen && !broken && e.MaxGuard > 0 && !(f != null && f.CanPress(e));
                o.Jolt = o.Guarded ? 0.45 : 1;
                o.JoltSide = s.Moment.SwingSide;
            }
            if (o.Clash >= 0)
            {
                o.Clash += o.Clash < Clash.HoldFor(o.Clean) ? cast.Time.Beat : dt;
                if (o.Clash > Clash.HoldFor(o.Clean) + 0.01)
                {
                    o.Clash = -1;
                    if (e.Dead)
                    {
                        Fall(e, o, D);
                        return;
                    }
                    o.Jolt = 1;
                    o.JoltSide = o.Hand;
                    o.Reel =
                        blow != null ? 0
                        : broken ? 0.26
                        : 0.4;
                }
            }
            if (sent)
            {
                o.Clean = clash.Clean;
                o.Jolt = 1;
                o.JoltSide = -o.Hand;
                o.Reel = blow != null ? 0 : 0.4;
            }
            o.Reel = Math.Max(0, o.Reel - dt);
            o.Struck = Math.Max(0, o.Struck - dt);
            if (m.Act == Act.Strike && (blow != o.Blow || go == 0))
            {
                if (m.At > 1.2)
                {
                    o.After = o.Blow.Kind.Look.Stays;
                    m.Act = Act.Follow;
                }
            }
            o.After = blow != null && left < lead ? 0 : Math.Max(0, o.After - dt);
            var act =
                o.Clash >= 0 ? Act.Clash
                : o.Caught > 0 ? Act.Block
                : o.Reel > 0 || e.Thrown > 0 ? Act.Stagger
                : broken ? Act.Broken
                : go > 0 ? Act.Strike
                : o.After > 0 ? Act.Follow
                : blow != null ? Act.Wind
                : o.Struck > 0
                    ? o.Guarded ? Act.Block
                        : Act.Hurt
                : isOpen ? Act.Open
                : f == null || !front ? Act.Wait
                : Act.Guard;
            if (act != m.Act || blow != o.Blow && (act == Act.Wind || act == Act.Strike))
            {
                bool on = act == Act.Strike && m.Act == Act.Wind && blow == o.Blow; // the same clip goes on
                if (blow != null && blow != o.Blow)
                {
                    o.Swing = body.SwingOf(blow.Kind, nth, blow.Far);
                    o.Hand = o.Swing.From;
                    o.Blow = blow;
                }
                if (on)
                {
                    m.Act = act;
                    m.Since = 0;
                }
                else
                    m.Start(act);
                if (act == Act.Wind)
                    o.Winding = Math.Max(0.1, (left - lead) * 0.75);
            }
            else
                m.Since += act == Act.Clash || o.Caught > 0 ? cast.Time.Beat : dt;
            // He draws back, hangs there a moment and creeps back a little further, and then it comes, faster and faster
            if (act == Act.Wind)
                m.At = 0.94 * Smooth(m.Since / o.Winding) + 0.06 * Clamp((m.Since - o.Winding) / 0.25, 0, 1);
            else if (act == Act.Strike)
                m.At = left > 0 ? 1 + (o.Swing.Springs ? Math.Pow(go, 0.55) : go) : Swing.Along(2, -left, 0.09);
            else if (act == Act.Follow)
                m.At = Math.Max(2, m.At) + dt / (m.At < 3 ? 0.09 : 1);
            else if (act == Act.Clash)
                m.At = 1.86;

            // the long one is in the air exactly as long as the rules have him there
            if (o.Swing.Springs && blow != null && blow == o.Blow && blow.Far && left > 0)
                m.At = left > LeapTime ? Math.Min(1, m.At) : 2 - left / LeapTime;

            // Where he stands. He steps into a swing, and a parry sends him back
            var (hx, hd) = hero.Place(s);
            double gapX = e.X - hx,
                gapD = Math.Max(0.4, D - hd),
                apart = Hypot(gapX, gapD);
            if (act == Act.Clash)
                o.Step = Ease(o.Step, Clamp(apart - 1 - body.Locks(k), -0.5, 0.9), 60, cast.Time.Beat);
            else
                o.Step =
                    act == Act.Strike
                        ? Math.Max(o.Step, go * o.Swing.Reach)
                        : Ease(o.Step, act == Act.Follow ? o.Swing.Reach : 0, act == Act.Stagger ? 14 : 7, dt);
            o.Shove = Ease(
                o.Shove,
                act == Act.Stagger || act == Act.Broken && e.Open == 0 && m.Since < 0.3 ? throwsBack[o.Clean ? 1 : 0] : 0,
                act == Act.Stagger ? 13 : 4,
                dt
            );
            o.Jolt = Ease(o.Jolt, 0, 11, dt);
            double move = o.Shove - o.Step + (act == Act.Clash ? 0 : o.Jolt * 0.14),
                px = e.X + gapX / apart * move * (act == Act.Clash ? 1 : 0.6),
                pd = D + move;
            o.GoTo(px, pd, k, dt);
            if (dt > 0)
                o.Face = Ease(o.Face, f == null ? 0 : Clamp(Math.Atan2(-gapX, gapD), -0.95, 0.95), 12, dt);

            Pen.Home();
            if (f != null && f.Combo == null && f.Target() == e && e.Z < 5)
                Pen.Flat(Parts.Reticle, px, 0.05, pd, 1.7 * k, 1.7 * k, Palette.White);
            Pen.At(px, e.Y, pd, 0, o.Face, -o.Sway, k);
            var who = cast.Enter(e, body.Role, Pen.Base, k);
            who.Floor = 0;
            who.Aloft = e.Y > 0.05;
            who.Heat = red ? 0.35 + 0.65 * Math.Max(warnWind, warnGo) : 0;
            who.Cue = m.Cue;
            body.Arm(who);
            body.Pose(who, e, o, s.Time);
            who.Tint =
                broken ? Palette.Gold
                : isOpen ? 0xe0b84a
                : s.Realm.Light(s.Tier).Mist.Hex;
            who.Tinted =
                broken ? 0.55
                : isOpen ? 0.35
                : 0.55 * o.Aside;
            // your cut stops on his blade
            if (o.Caught > 0)
            {
                clash.Meet(who.Body.Apply(body.Shield.X, body.Shield.Y, body.Shield.Z));
                body.Ward(who, clash.At);
                who.Beat = cast.Time.Beat;
                if (!o.Rang && m.Since >= Snap - 0.002)
                {
                    o.Rang = true;
                    clash.Ring(true, 0);
                }
                o.Caught -= cast.Time.Beat;
            }
            if (act == Act.Clash) // where the blades meet: in front of you, on the side it came from
            {
                double ux = gapX / apart,
                    ud = gapD / apart,
                    wide = o.Hand * (0.3 + (k - 1) * 0.35);
                var at = new Vec(hx + ux * 0.66 - ud * wide, s.You.Y + 1.5 + (k - 1) * 0.85, -(hd + ud * 0.66 + ux * wide));
                clash.Meet(at, o.Hand);
                body.Lock(who, o, at);
                who.Beat = cast.Time.Beat;
            }
            Pen.Home();
            var tip = who.Body.Apply(-o.Swing.Point.X, o.Swing.Point.Y, o.Swing.Point.Z);
            bool cuts = act == Act.Clash && !o.Rang || act == Act.Strike && go > 0.12 || act == Act.Follow && m.At < 3;
            body.Streak(who, o, cuts, red: o.Blow != null && o.Blow.Kind.Red);
            if (act == Act.Clash && !o.Rang && o.Clash >= Snap - 0.002)
            {
                o.Rang = true;
                clash.Ring(o.Clean, 0);
            }
            if (warn != null && !red && s.Gate.Glint && warnLeft < lead + 0.02 && warnLeft > lead - 0.11 && o.Clash < 0)
                Pen.Put(Parts.Glint, tip.X, tip.Y, tip.Z + 0.12, 1.1, 1.1, 1, 0, 0, 0, 0xffffff, 1);
            if (f == null || e.Dead)
                return;

            double top = e.Flies + body.Tall * k + 0.1;
            if (a != null && f.Front != e && !broken) // one cutting in from the side gets a mark and a line to you
            {
                Pen.Put(Parts.Alert, px, top + 0.28, -pd, 0.8, 0.8, 1, 0, 0, 0, 0xffffff, 1);
                Pen.Put(
                    Parts.Strip,
                    (e.X + s.You.X) / 2,
                    0.05,
                    -(d + e.Z / 2),
                    0.42,
                    Hypot(s.You.X - e.X, e.Z),
                    1,
                    -Math.PI / 2,
                    Math.Atan2(s.You.X - e.X, e.Z),
                    0,
                    0xffffff,
                    0.55
                );
            }
            else if (e.MaxGuard > 0 && !broken && e != f.Boss && !idle)
            {
                Bar(Palette.Gold, px, top, pd, 0.13, e.Guard / e.MaxGuard);
                Bar(Palette.Red, px, top - 0.19, pd, 0.07, e.Hp / e.MaxHp);
            }
            if (now != null && now.Far)
                DrawComing(a, d);
            else if (now != null && !a.Parried)
                now.Kind.Look.Warn(Pen, a, d, warnGo);
            if (broken)
                DrawBeat(s, f.Combo, px, e.Flies + body.Middle * k, pd);
        }

        internal void DrawWaiting(Run s, Arena arena)
        {
            Pen.Home();
            Circle(arena.D, arena.Boss);
            foreach (var e in arena.Foes)
                DrawFoe(s, null, e, arena.D);
        }

        void DrawFight(Run s, Fight f)
        {
            Pen.Home();
            Circle(s.You.D, f.Boss != null);
            foreach (var e in f.Foes)
                DrawFoe(s, f, e, s.You.D);
        }

        void Circle(double d, bool boss) =>
            Pen.Flat(Parts.Sigil, 0, 0.03, d + 1.9, boss ? 8 : 6.4, boss ? 8 : 6.4, 0x8a5cff, boss ? 1 : 0.7);

        void SeenInFight(Run s, GameEvent e)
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
                    debris.Dust(e.X, e.Y, d, 8, 3, s.You.Speed * 0.7);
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

        void Bar(int color, double x, double y, double d, double h, double part)
        {
            const double w = 1.15;
            Pen.Put(Parts.Bar, x, y, -d + 0.03, w + 0.06, h + 0.06, 1, 0, 0, 0, color, Clamp(part, 0, 1));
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
                    a.Blows[j].Kind.Look.Come(Pen, a, d, left);
            }
        }

        void Ring(int color, double x, double y, double d, double r, double t) =>
            Pen.Put(Parts.Ring, x, y, -d + 0.76, r * 2.4, r * 2.4, 1, 0, 0, 0, color, t / r);

        // The beat: a ring closing on him. Flick when it meets the inner one
        void DrawBeat(Run s, Combo c, double x, double y, double d)
        {
            Ring(Palette.White, x, y, d, 0.85, 0.07);
            if (c.Keys != "" && c.Time < BeatTime + s.Gate.Beat)
                Ring(
                    Math.Abs(c.Time - BeatTime) <= s.Gate.Beat ? Palette.Gold : 0x39c6ff,
                    x,
                    y,
                    d,
                    0.85 + Math.Max(0, BeatTime - c.Time) * 2.6,
                    0.09
                );
        }
    }
}
