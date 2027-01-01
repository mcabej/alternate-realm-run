using System;
using System.Collections.Generic;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Everybody you fight while you stand still: the groups, the brute and the king.</summary>
    public sealed partial class Look
    {
        readonly Dictionary<Foe, Fighter> stances = new Dictionary<Foe, Fighter>();
        readonly List<Foe> gone = new List<Foe>();

        sealed class Fighter : Stance
        {
            // the blow he is busy with, and which side it comes from: 1 his right, -1 his left
            public Blow Blow;
            public Swing Swing = slashRight;
            public int Hand = 1;
            public double Winding,
                Face,
                Step,
                Shove,
                Jolt,
                JoltSide,
                X,
                D; // seconds he takes to wind up. Step: towards you. Shove: away from you. Jolt: shaken by a hit

            // Caught: seconds left of him holding your blade off. Clash: seconds since you parried him. Down: seconds since he fell
            public double Clash = -1,
                Reel,
                Struck,
                After,
                Down = -1,
                Drift;
            public bool Rang,
                Clean,
                Guarded;
            public double Caught;
            public double Recoil,
                Flinch; // last frame's, to see when a new one starts
        }

        static readonly double[] throwsBack = { 0.4, 0.62 }; // how far a parry sends him, and a perfect one

        // Which clip each of them cuts with. nth: how many blows of this attack came before
        static Swing SwingOf(Foe who, BlowKind k, int nth, bool leaps)
        {
            bool odd = nth % 2 == 1;
            switch (who)
            {
                case Goon _:
                    return k == BlowKind.Low ? rising
                        : k == BlowKind.High ? slashLeft
                        : k == BlowKind.Slam ? overhead
                        : odd ? slashLeft
                        : slashRight;
                case Blade _:
                    return k == BlowKind.Low ? rising
                        : k == BlowKind.High ? slashLeft
                        : k == BlowKind.Slam ? pounce
                        : odd ? sweep
                        : overhead;
                case Twin _:
                    return k == BlowKind.Low ? rising
                        : k == BlowKind.Cut
                            ? nth % 3 == 0 ? pairRight
                                : nth % 3 == 1 ? pairLeft
                                : pairThrust
                        : cross;
                case Brute _:
                    return k == BlowKind.Low ? rising
                        : k == BlowKind.Slam ? slam
                        : odd ? heavyBack
                        : heavy;
                default:
                    return k == BlowKind.Low ? rising
                        : k == BlowKind.High ? spin
                        : k == BlowKind.Slam
                            ? leaps ? pounce
                                : slam
                        : odd ? heavyBack
                        : heavy;
            }
        }

        static Role RoleOf(Foe e) =>
            e switch
            {
                Goon _ => Role.Grunt,
                Blade _ => Role.Blade,
                Twin _ => Role.Twin,
                Brute _ => Role.Brute,
                _ => Role.King,
            };

        static Part ArmOf(Foe e) =>
            e switch
            {
                Goon _ => Part.Cleaver,
                Blade _ => Part.Saber,
                Twin _ => Part.TwinBlade,
                Brute _ => Part.Greatsword,
                _ => Part.KingSword,
            };

        static bool Heavily(Foe e) => e is Brute || e is King; // with both hands on it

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
                left = b.Far && b.Kind != BlowKind.Slam ? t - WaveTime : t;
                if (left > -LateBy)
                    return b;
            }
            return last;
        }

        const double Snap = 0.03; // seconds for two blades to meet once you parry

        static double HoldFor(bool clean) => clean ? 0.15 : 0.085; // and how long they stay locked

        // returned: you sent his wave back, so no blades met. blocker: who has just knocked your cut aside
        Vec clashAt;
        int clashHand = 1;
        bool clean,
            returned;
        Foe blocker;

        internal void DrawFoe(Run s, Fight f, Foe e, double d) // no fight yet if he is still waiting down the hall
        {
            double k = e.Size,
                lead = s.Gate.Lead,
                dt = tick,
                D = d + e.Z;
            bool king = e is King,
                brute = e is Brute;
            if (!stances.TryGetValue(e, out var o))
                stances[e] = o = new Fighter();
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
                o.Caught = Snap + HoldFor(false);
                o.Rang = false;
            }
            if (parried)
            {
                o.Clash = 0;
                o.Rang = false;
                o.Clean = clean;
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
                while (j < a.Blows.Count - 1 && warn.Kind != BlowKind.Slam && warnLeft < WaveTime - 0.12)
                {
                    warn = a.Blows[++j];
                    warnLeft += warn.After;
                }
                if (warn.Kind != BlowKind.Slam)
                    warnLeft -= WaveTime;
            }
            bool broken = f?.Combo != null && f.Combo.Foe == e,
                red = warn != null && warn.Kind != BlowKind.Cut,
                isOpen = !broken && e.Open > 0,
                front = f == null || f.Front == e || king;
            double warnGo = warn != null && warnLeft < lead ? Math.Pow(1 - Math.Max(0, warnLeft) / lead, 2.2) : 0;
            double warnWind = warn != null ? Clamp(a.Time / Math.Max(0.1, (warn.After - lead) * 0.75), 0, 1) : 0;
            bool idle = f != null && !front && a == null && e.Open == 0 && o.Clash < 0; // those waiting their turn are pale, so the one to watch stands out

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
                o.Clash += o.Clash < HoldFor(o.Clean) ? beat : dt;
                if (o.Clash > HoldFor(o.Clean) + 0.01)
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
                o.Clean = clean;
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
                    o.After = o.Blow.Kind == BlowKind.Slam ? 0.34 : 0.2;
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
                bool on = act == Act.Strike && m.Act == Act.Wind && blow == o.Blow || act == Act.Clash; // the same clip goes on
                if (blow != null && blow != o.Blow)
                {
                    o.Swing = SwingOf(e, blow.Kind, nth, blow.Far);
                    o.Hand = o.Swing.From;
                    o.Blow = blow;
                }
                if (on)
                {
                    m.Act = act;
                    m.Since = 0;
                    if (act == Act.Clash)
                        m.Cue++;
                }
                else
                    m.Start(act);
                if (act == Act.Wind)
                    o.Winding = Math.Max(0.1, (left - lead) * 0.75);
            }
            else
                m.Since += act == Act.Clash || o.Caught > 0 ? beat : dt;
            // He draws back, hangs there a moment and creeps back a little further, and then it comes, faster and faster
            if (act == Act.Wind)
                m.At = 0.94 * Smooth(m.Since / o.Winding) + 0.06 * Clamp((m.Since - o.Winding) / 0.25, 0, 1);
            else if (act == Act.Strike)
                m.At = left > 0 ? 1 + (o.Swing == pounce ? Math.Pow(go, 0.55) : go) : Along(2, -left, 0.09);
            else if (act == Act.Follow)
                m.At = Math.Max(2, m.At) + dt / (m.At < 3 ? 0.09 : 1);
            else if (act == Act.Clash)
                m.At = 1.86;

            // the long one is in the air exactly as long as the rules have him there
            if (o.Swing == pounce && blow != null && blow.Far && left > 0)
                m.At = left > LeapTime ? Math.Min(1, m.At) : 2 - left / LeapTime;

            // Where he stands. He steps into a swing, and a parry sends him back
            double hx = s.You.X + (me?.Ox ?? 0),
                hd = s.You.D + (me?.Oz ?? 0),
                gapX = e.X - hx,
                gapD = Math.Max(0.4, D - hd),
                apart = Hypot(gapX, gapD);
            if (act == Act.Clash)
                o.Step = Ease(o.Step, Clamp(apart - 1 - 0.6 * k, -0.5, 0.9), 60, beat);
            else
                o.Step =
                    act == Act.Strike
                        ? Math.Max(o.Step, go * 0.35)
                        : Ease(o.Step, act == Act.Follow ? 0.35 : 0, act == Act.Stagger ? 14 : 7, dt);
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
            GoTo(o, px, pd, k, dt, out double movedX, out double movedD);
            if (dt > 0)
                o.Face = Ease(o.Face, f == null ? 0 : Clamp(Math.Atan2(-gapX, gapD), -0.95, 0.95), 12, dt);

            Pen.Home();
            if (f != null && f.Combo == null && f.Target() == e && e.Z < 5)
                Flat(Part.Reticle, px, 0.05, pd, 1.7 * k, 1.7 * k, Palette.White);
            Pen.At(px, e.Y, pd, 0, o.Face, -o.Sway, k);
            var who = Enter(e, RoleOf(e), Pen.Base, k);
            who.Floor = 0;
            who.Aloft = e.Y > 0.05;
            who.Planted = !who.Aloft;
            who.Heat = red ? 0.35 + 0.65 * Math.Max(warnWind, warnGo) : 0;
            who.Cue = m.Cue;
            Carried(who, e);
            Acting(s, e, o, act, who, movedX, movedD, k);
            who.Bow -= o.Jolt * 0.35;
            who.Twist += o.Jolt * o.JoltSide * -0.35;
            who.Nod -= o.Jolt * 0.3;
            who.Tint =
                broken ? Palette.Gold
                : isOpen ? 0xe0b84a
                : 0xc4c9d6;
            who.Tinted =
                broken ? 0.55
                : isOpen ? 0.35
                : idle ? 0.55
                : 0;
            // your cut stops on his blade
            if (o.Caught > 0)
            {
                clashAt = who.Body.Apply(0, 1.38, 0.5);
                who.Beat = beat;
                if (!o.Rang && m.Since >= Snap - 0.002)
                {
                    o.Rang = true;
                    Ring(true, 0);
                }
                o.Caught -= beat;
            }
            if (act == Act.Clash) // where the blades meet: in front of you, on the side it came from
            {
                double ux = gapX / apart,
                    ud = gapD / apart,
                    wide = o.Hand * (0.3 + (k - 1) * 0.35);
                clashAt = new Vec(hx + ux * 0.66 - ud * wide, s.You.Y + 1.5 + (k - 1) * 0.85, -(hd + ud * 0.66 + ux * wide));
                clashHand = o.Hand;
                who.Through = clashAt;
                who.Aimed = 1;
                who.Other = e is Twin && o.Hand < 0;
                who.Beat = beat;
            }
            Pen.Home();
            var tip = who.Body.Apply(-o.Swing.Point.X, o.Swing.Point.Y, o.Swing.Point.Z);
            bool cuts = act == Act.Clash && !o.Rang || act == Act.Strike && go > 0.12 || act == Act.Follow && m.At < 3,
                both = o.Blow != null && o.Blow.Kind != BlowKind.Cut,
                twin = e is Twin,
                lefty = who.Lefty || twin && o.Hand < 0;
            who.TrailRight = cuts && (!lefty || twin && both);
            who.TrailLeft = cuts && (lefty || twin && both);
            who.Trail = both && act != Act.Clash ? Palette.Fire : Palette.Steel;
            if (act == Act.Clash && !o.Rang && o.Clash >= Snap - 0.002)
            {
                o.Rang = true;
                Ring(o.Clean, 0);
            }
            if (warn != null && !red && s.Gate.Glint && warnLeft < lead + 0.02 && warnLeft > lead - 0.11 && o.Clash < 0)
                Pen.Put(Part.Glint, tip.X, tip.Y, tip.Z + 0.12, 1.1, 1.1, 1, 0, 0, 0, 0xffffff, 1);
            if (f == null || e.Dead)
                return;

            double top = 2.35 * k + 0.1;
            if (a != null && f.Front != e && !broken) // one cutting in from the side gets a mark and a line to you
            {
                Pen.Put(Part.Alert, px, top + 0.28, -pd, 0.8, 0.8, 1, 0, 0, 0, 0xffffff, 1);
                Pen.Put(
                    Part.Strip,
                    (e.X + s.You.X) / 2,
                    0.05,
                    -(d + e.Z / 2),
                    0.42,
                    Hypot(s.You.X - e.X, e.Z),
                    1,
                    -Quarter,
                    Math.Atan2(s.You.X - e.X, e.Z),
                    0,
                    0xffffff,
                    0.55
                );
            }
            else if (e.MaxGuard > 0 && !broken && !king && !idle)
            {
                Bar(Palette.Gold, px, top, pd, 0.13, e.Guard / e.MaxGuard);
                Bar(Palette.Red, px, top - 0.19, pd, 0.07, e.Hp / e.MaxHp);
            }
            if (now != null && now.Far)
                DrawWaves(a, d);
            else if (red)
                DrawWarning(a, warn, d, warnLeft < lead, warnGo);
            if (broken)
                DrawBeat(s, f.Combo, px, 1.1 * k, pd);
        }

        static void Carried(Figure f, Foe who)
        {
            f.Right = ArmOf(who);
            if (who is Twin)
                f.Left = f.Right;
        }

        // The clip for what he is doing
        void Acting(Run s, Foe e, Fighter o, Act act, Figure f, double movedX, double movedD, double k)
        {
            var m = o.Moves;
            bool two = Heavily(e);
            double t = s.Time * (two ? 0.8 : 1) + e.HomeX * 2;
            switch (act)
            {
                case Act.Wind:
                case Act.Strike:
                case Act.Follow:
                case Act.Clash:
                    Play(
                        f,
                        o.Swing.Clip,
                        o.Swing.Time(m.At),
                        act == Act.Clash ? Snap
                            : act == Act.Wind ? Math.Min(0.22, o.Winding * 0.8)
                            : 0.12
                    );
                    f.Lefty = o.Swing.Two && o.Swing.From < 0;
                    f.Grip = o.Swing.Two ? 1 : 0;
                    return;
                case Act.Stagger:
                    Play(f, Clip.Recoil, 0.05 + m.Since * (o.Clean ? 0.75 : 1), 0.07);
                    if (e.Thrown > 0)
                        f.Planted = false;
                    return; // thrown back by a combo, his heels drag
                case Act.Block:
                    if (two)
                    {
                        Play(f, Clip.BlockTwo, 0.3 + m.Since, o.Caught > 0 ? Snap : 0.05);
                        f.Grip = 1;
                    }
                    else
                        Play(f, Clip.Block, 0.15 + m.Since * 0.5, o.Caught > 0 ? Snap : 0.05);
                    return;
                case Act.Hurt:
                    Play(f, Clip.Hurt, m.Since * 1.2, 0.04);
                    return;
                case Act.Broken:
                    if (e is King)
                        Loop(f, Clip.Kneel, m.Since, 0.3);
                    else
                        Loop(f, Clip.Dazed, m.Since * 1.2, 0.22);
                    return;
                case Act.Open:
                    Loop(f, Clip.Dazed, m.Since, 0.25);
                    return;
            }
            f.Gaze = 0.5;
            double ease = act == Act.Guard ? 0.28 : 0.36;
            bool walks = o.Pace > 1.1 && e.Y <= 0.05;
            if (walks)
            {
                Walk(f, o, movedX, movedD);
                if (!two)
                    return;
                f.Arms = Clip.ReadyTwo;
                f.ArmsAt = 0.03;
                f.Grip = 1;
                return;
            }
            if (two && (act == Act.Guard || e is King))
            {
                Play(f, Clip.ReadyTwo, 0.04 + Math.Sin(t * 2.4) * 0.03, ease);
                f.Grip = 1;
                f.Bow = 0.05 + Math.Sin(t * 2.4) * 0.02;
            }
            else
                Loop(f, act == Act.Guard ? Clip.Ready : Clip.AtEase, t, ease);
        }

        // How far he went since the last frame, how fast that is, and how many strides it took him
        static double StrideOf(Stance o, double k) => Math.Max(1.7 * k, o.Pace * 0.55);

        static void GoTo(Stance o, double x, double d, double k, double dt, out double movedX, out double movedD)
        {
            movedX = double.IsNaN(o.LastX) ? 0 : x - o.LastX;
            movedD = double.IsNaN(o.LastD) ? 0 : d - o.LastD;
            if (dt <= 0)
                return;
            double far = Hypot(movedX, movedD);
            o.Pace = Ease(o.Pace, Math.Min(12, far / dt), 16, dt);
            o.Steps += far / StrideOf(o, k);
            o.Sway = Ease(o.Sway, Clamp(movedX / dt * 0.03, -0.18, 0.18), 14, dt);
            o.LastX = x;
            o.LastD = d;
        }

        static void Walk(Figure f, Stance o, double movedX, double movedD) // whichever way he goes, he keeps facing you
        {
            bool aside = Math.Abs(movedX) > Math.Abs(movedD) * 1.4;
            var way = aside
                ? movedX > 0
                    ? Clip.StrafeLeft
                    : Clip.StrafeRight
                : movedD > 0
                    ? Clip.Back
                    : Clip.Jog;
            Play(f, way, (o.Steps - Math.Floor(o.Steps)) * Clips.LengthOf(way), 0.18);
            f.Planted = false;
        }
    }
}
