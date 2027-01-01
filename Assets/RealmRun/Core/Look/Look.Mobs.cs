using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    /// <summary>The crowd on the run, and the real fighters among them.</summary>
    public sealed partial class Look
    {
        sealed class Walker : Stance
        {
            // Clash: seconds since your blades met. Settling: seconds until he is drawn just where the rules have him again. Ahead: how far in front of you he is drawn
            public Swing Swing;
            public double Winding,
                Face,
                Clash = -1,
                Settling,
                Ahead,
                Up;

            // Beaten, Bounced: last frame's, to see when it starts. Caught: he stopped your cut, instead of you his
            public double X;
            public bool Beaten,
                Bounced,
                Rang,
                Clean,
                Caught;
        }

        readonly Dictionary<Mob, Walker> crowd = new Dictionary<Mob, Walker>();

        // Coming at you he really runs. Any other way he goes, he walks
        static void Legs(Figure f, Stance o, double movedX, double movedD, double k)
        {
            if (o.Pace > 3.2 && movedD < 0 && Math.Abs(movedD) > Math.Abs(movedX))
                Play(f, Clip.Run, Clips.RunAt(o.Steps, StrideOf(o, k) / k), 0.16);
            else
                Walk(f, o, movedX, movedD);
        }

        // his legs go on, and the rest of him does this
        static void Above(Figure f, Clip clip, double at)
        {
            f.Arms = clip;
            f.ArmsAt = at;
        }

        // One of the crowd on the run, on his own two feet. The rules are in Rules/Run.Mobs.cs
        internal void DrawMob(Run s, Mob i)
        {
            if (i.Mood == Mood.Duel || i.Mood == Mood.Block)
            {
                DrawDuel(s, i);
                return;
            }
            bool strike = i.Mood == Mood.Strike,
                shield = i is Shieldman,
                red = strike && i.Alert,
                springs = i.Leap > 0 && i.Mood == Mood.Dodge;
            double away = i.D - s.You.D,
                y = i.Y + (i.Leap > 0 ? Math.Sin(i.Leap / SpringTime * Math.PI) * (springs ? 0.12 : 0.3) : 0),
                t = s.Time + i.Nerve * 9;
            if (!crowd.TryGetValue(i, out var o))
                crowd[i] = o = new Walker();
            var m = o.Moves;
            GoTo(o, i.X, i.D, 1, tick, out double movedX, out double movedD);

            if (red) // where his swing will land. It fills as you get there
            {
                Pen.Home();
                double part = Clamp(1 - away / (Math.Max(8, s.You.Speed) * 1.3), 0, 1),
                    len = StrikeLong,
                    mid = i.D - 0.3 - len / 2;
                Flat(Part.Strip, i.X, i.Y + 0.05, mid, StrikeWide * 2, len, Palette.Pale, 0.7);
                if (part > 0.02)
                    Flat(Part.Strip, i.X, i.Y + 0.065, i.D - 0.3 - len * part / 2, StrikeWide * 2, len * part, Palette.Red);
            }

            o.Face = Ease(o.Face, i.Alert ? Math.Atan2(s.You.X - i.X, Math.Max(-3, away)) : 0, 12, tick);
            Pen.At(i.X, y, i.D, 0, o.Face, -o.Sway);
            var f = Stand(i, shield ? Role.Shieldman : Role.Grunt, i.Y);
            f.Right = Part.Cleaver;
            f.Gaze = 0.5;
            bool walks = o.Pace > 1.1;
            if (shield) // he keeps behind it, whether he walks or waits
            {
                if (walks)
                {
                    Legs(f, o, movedX, movedD, 1);
                    Above(f, Clip.ReadyShield, t % Clips.LengthOf(Clip.ReadyShield));
                }
                else
                    Loop(f, Clip.ReadyShield, t, 0.2);
                Hold(f, true, new Vec(0.18, 1.05, 0.34), default);
                Pen.Put(Part.Shield, 0, 0.92, 0.46);
                return;
            }

            // He lifts his weapon when he sees you, and brings it down as you meet
            if (i.Swung > 0)
            {
                if (m.Act != Act.Strike && m.Act != Act.Follow)
                {
                    m.Start(Act.Strike);
                    o.Swing =
                        strike ? slam
                        : i.Mood == Mood.Rush ? leap
                        : slashRight;
                }
                if (i.Swung < 1 && m.Act == Act.Strike)
                    m.At = 1 + (strike ? Math.Min(1, i.Swung * 2.2) : Math.Pow(i.Swung, 1.6));
                else
                {
                    m.Act = Act.Follow;
                    m.At = Math.Max(2, m.At);
                    m.At += tick / (m.At < 3 ? 0.09 : 1);
                }
                Play(f, o.Swing.Clip, o.Swing.Time(m.At), 0.08);
                f.TrailRight = m.At > 1.1 && m.At < 3;
                f.Aloft = y > i.Y + 0.05;
            }
            else if (strike)
                Play(f, slam.Clip, slam.Time(Smooth(i.Raise) * 0.97 + (i.Raise >= 1 ? Math.Sin(t * 3) * 0.03 : 0)), 0.25);
            else if (springs)
            {
                Play(f, i.LeapX > 0 ? Clip.DodgeLeft : Clip.DodgeRight, 0.1 + (1 - i.Leap / SpringTime) * 0.55, 0.06);
                f.Planted = false;
            }
            else
            {
                double near = i.Alert && i.Mood == Mood.Rush ? Smooth(1.6 - away / 9) : 0; // the closer he is, the further back it goes
                if (walks)
                {
                    Legs(f, o, movedX, movedD, 1);
                    if (near > 0)
                        Above(f, overhead.Clip, overhead.Time(near));
                    else
                        Above(f, Clip.Ready, t % Clips.LengthOf(Clip.Ready));
                }
                else if (near > 0)
                    Play(f, slashRight.Clip, slashRight.Time(near), 0.25);
                else
                    Loop(f, i.Alert ? Clip.Ready : Clip.AtEase, t, 0.25);
                // he crouches before he springs
                if (i.Mood == Mood.Dodge && i.Alert && !i.Sprung)
                    f.Sink = Clamp(1.2 - away / Math.Max(8, s.You.Speed), 0, 0.4) * 0.45;
            }
            if (strike)
            {
                f.Grip = 1;
                f.Long = 1.3;
            }
            if (red)
            {
                f.Heat = 0.45 + 0.55 * i.Raise;
                f.Trail = Palette.Fire;
            }
        }

        const double Springs = 0.44; // seconds a fighter on the run is in the air before his blow lands

        // A real fighter on the run, drawn as the ones you meet in the group fights. The rules are in Rules/Run.Duels.cs
        void DrawDuel(Run s, Mob i)
        {
            bool twin = i.Mood == Mood.Block,
                coming = i.Coming;
            double k = twin ? 1.02 : 1.08,
                lead = s.Gate.Lead,
                left = coming ? Math.Max(0, i.Due) : 9,
                t = s.Time + i.Nerve * 9,
                u = coming ? 1 - left / i.Span : 0;
            double go = coming && left < lead ? Math.Pow(1 - left / lead, 2.2) : 0,
                thrown = coming && i.Bounced ? Clamp(1 - u * 2.4, 0, 1) : 0;
            if (!crowd.TryGetValue(i, out var o))
                crowd[i] = o = new Walker
                {
                    X = i.X,
                    Swing =
                        twin ? pairRight
                        : i.Nerve < 0.5 ? pounce
                        : slashLeft,
                };
            var m = o.Moves;
            var swing = o.Swing;
            int hand = swing.From; // one kind jumps at you, the other cuts as he runs by

            // The blades meet, lock and part. While they do he is drawn right in front of you, wherever the rules have him
            bool beaten = i.Beaten > 0,
                met = beaten && !o.Beaten,
                caught = i.Bounced && !o.Bounced;
            o.Beaten = beaten;
            o.Bounced = i.Bounced;
            if (met || caught)
            {
                o.Clash = 0;
                o.Rang = false;
                o.Clean = clean;
                o.Caught = caught;
                m.Start(Act.Clash);
            }
            else if (o.Clash >= 0 && (o.Clash += beat) > HoldFor(o.Clean))
            {
                o.Clash = -1;
                o.Settling = 0.3;
            }
            bool locked = o.Clash >= 0;
            double x = i.X,
                ahead = i.D - s.You.D;
            if (locked)
            {
                x = Ease(o.X, s.You.X + Clamp(i.X - s.You.X, -0.35, 0.35), 60, beat);
                ahead = Ease(o.Ahead, o.Caught ? 1.6 : 1 + 0.6 * k, 60, beat);
            }
            else if (o.Settling > 0)
            {
                o.Settling -= tick;
                x = Ease(o.X, x, 24, tick);
                ahead = Ease(o.Ahead, ahead, 24, tick);
            }
            double d = s.You.D + ahead;
            o.X = x;
            o.Ahead = ahead;
            GoTo(o, x, d, k, tick, out double movedX, out double movedD);
            bool leaps = coming && !locked && thrown <= 0 && left < Springs && swing != slashLeft;
            double up = thrown * u * 2.2 + (leaps && twin ? Math.Sin(left / Springs * Math.PI) * 0.45 : 0);
            o.Up = coming && !locked ? up : Ease(o.Up, 0, 40, beat); // a pounce has its own height in the clip

            var act =
                locked ? Act.Clash
                : beaten || thrown > 0 ? Act.Stagger
                : go > 0 || leaps ? Act.Strike
                : i.Past ? Act.Follow
                : coming && left < 0.95 ? Act.Wind
                : Act.Guard;
            if (act != m.Act)
            {
                if (act != Act.Clash)
                    m.Start(act);
                if (act == Act.Wind)
                    o.Winding = Math.Max(0.1, (left - (swing == slashLeft ? lead : Springs)) * 0.75);
            }
            else
                m.Since += act == Act.Clash ? beat : tick;
            switch (act)
            {
                case Act.Wind:
                    m.At = 0.94 * Smooth(m.Since / o.Winding) + 0.06 * Clamp((m.Since - o.Winding) / 0.25, 0, 1);
                    break;
                case Act.Strike:
                    m.At =
                        i.Due <= 0 ? Along(2, -i.Due, 0.09)
                        : swing == pounce ? 2 - left / Springs
                        : 1 + go;
                    break;
                case Act.Follow:
                    m.At = Math.Max(2, m.At);
                    m.At += tick / (m.At < 3 ? 0.09 : 1);
                    break;
                case Act.Clash:
                    m.At = 1.86;
                    break;
            }

            o.Face = Ease(o.Face, i.Alert ? Clamp(Math.Atan2(s.You.X - x, Math.Max(1, ahead)), -0.7, 0.7) : 0, 14, locked ? beat : tick);
            double y = i.Y + o.Up;
            Pen.At(x, y, d, 0, o.Face, -o.Sway, k);
            var f = Enter(i, twin ? Role.Twin : Role.Blade, Pen.Base, k);
            f.Floor = i.Y;
            f.Aloft = o.Up > 0.05;
            f.Right = arms[twin ? 2 : 1];
            if (twin)
                f.Left = f.Right;
            f.Cue = m.Cue;
            f.Gaze = 0.5;
            bool runs = o.Pace > 1.1 && !i.Bounced,
                slides = i.Bounced && coming && !locked; // sent back down the hall he goes as fast as you do, with his heels dug in
            if (slides && !leaps && tick > 0 && random() < (thrown > 0 ? 0.5 : 0.25))
                Dust(x, i.Y, d - 0.3, 1, 2, s.You.Speed * 0.6, 0.16);
            switch (act)
            {
                case Act.Clash:
                    f.Beat = beat;
                    if (o.Caught)
                    {
                        Crossed(f, m.Since, Snap);
                        break;
                    }
                    Play(f, swing.Clip, swing.Time(m.At), Snap);
                    f.Through = clashAt;
                    f.Aimed = 1;
                    break;
                case Act.Stagger:
                    Play(f, Clip.Recoil, 0.05 + m.Since, 0.07);
                    break;
                case Act.Wind:
                case Act.Strike:
                    if (leaps && twin)
                    {
                        Play(f, Clip.JumpDown, 0.5, 0.12);
                        Above(f, swing.Clip, swing.Time(m.At));
                    }
                    else if (runs && !leaps)
                    {
                        Legs(f, o, movedX, movedD, k);
                        Above(f, swing.Clip, swing.Time(m.At));
                    }
                    else
                    {
                        Play(f, swing.Clip, swing.Time(m.At), 0.12);
                        f.Planted = !slides;
                    }
                    break;
                case Act.Follow:
                    Play(f, swing.Clip, swing.Time(m.At), 0.12);
                    f.Planted = true;
                    break;
                default:
                    if (runs)
                    {
                        Legs(f, o, movedX, movedD, k);
                        if (twin)
                            Crossed(f, t, 0.2);
                        else
                            Above(f, Clip.Ready, t % Clips.LengthOf(Clip.Ready));
                    }
                    else
                    {
                        f.Planted = !slides;
                        if (twin)
                            Crossed(f, t, 0.25);
                        else
                            Loop(f, i.Alert ? Clip.Ready : Clip.AtEase, t, 0.25);
                    }
                    break;
            }

            if (locked) // where they meet: on his crossed blades, or in front of you on the side it came from
            {
                double gapX = x - s.You.X,
                    apart = Math.Max(0.4, Hypot(gapX, ahead)),
                    ux = gapX / apart,
                    ud = ahead / apart,
                    wide = hand * (0.3 + (k - 1) * 0.35);
                clashHand = hand;
                clashAt = o.Caught
                    ? f.Body.Apply(0, 1.75, 0.4)
                    : new Vec(s.You.X + ux * 0.66 - ud * wide, s.You.Y + 1.5 + (k - 1) * 0.85, -(s.You.D + ud * 0.66 + ux * wide));
                if (!o.Caught)
                    f.Through = clashAt;
                if (!o.Rang && o.Clash >= Snap - 0.002)
                {
                    o.Rang = true;
                    Ring(o.Clean || o.Caught, s.You.Speed);
                }
            }
            Pen.Home();
            f.TrailRight = act == Act.Strike && go > 0.12 || act == Act.Follow && m.At < 3 || locked && !o.Caught && !o.Rang;
            if (!coming || locked)
                return;

            // The mark says his blow is yours to answer. The flash says now, nearly
            var tip = f.Body.Apply(-swing.Point.X, swing.Point.Y, swing.Point.Z);
            double pop = 0.8 + 0.5 * Clamp(1 - u * 6, 0, 1);
            if (left > 0.02)
                Pen.Put(Part.Alert, x, y + 2.45 * k, -d, pop, pop, 1, 0, 0, 0, 0xffffff, 1);
            double flash = left < lead + 0.03 ? Clamp((left - lead + 0.13) / 0.16, 0, 1) : 0;
            if (flash > 0)
                Pen.Put(Part.Glint, tip.X, tip.Y, tip.Z + 0.15, 1.2 + flash, 1.2 + flash, 1, 0, 0, 0, 0xffffff, 1);
        }

        // Behind two crossed blades, which is how you know he will catch your cut
        static void Crossed(Figure f, double time, double ease)
        {
            double at = 0.4 + Math.Sin(time * 3) * 0.01;
            if (f.Move != Clip.None)
                Above(f, Clip.Cross, at);
            else
                Play(f, Clip.Cross, at, ease);
        }
    }
}
