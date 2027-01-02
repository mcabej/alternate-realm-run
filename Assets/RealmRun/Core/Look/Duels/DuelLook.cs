using System;
using static RealmRun.Maths;
using static RealmRun.Moves;

namespace RealmRun
{
    /// <summary>The real fighters on the run: how a duel goes, from the first sight of him until he is cut down. His Duellist says what is his own about it.</summary>
    sealed class DuelLook
    {
        const double Springs = 0.44; // seconds he is in the air before his blow lands

        readonly Pen pen;
        readonly Cast cast;
        readonly Luck luck;
        readonly Debris debris;
        readonly Clash clash;

        public DuelLook(Pen pen, Cast cast, Luck luck, Debris debris, Clash clash)
        {
            this.pen = pen;
            this.cast = cast;
            this.luck = luck;
            this.debris = debris;
            this.clash = clash;
        }

        public void Draw(Run s, Mob i, Duellist who)
        {
            bool coming = i.Coming;
            double beat = cast.Time.Beat,
                tick = cast.Time.Tick,
                k = who.Size,
                lead = s.Gate.Lead,
                left = coming ? Math.Max(0, i.Due) : 9,
                t = s.Time + i.Nerve * 9,
                u = coming ? 1 - left / i.Span : 0;
            double go = coming && left < lead ? Math.Pow(1 - left / lead, 2.2) : 0,
                thrown = coming && i.Bounced ? Clamp(1 - u * 2.4, 0, 1) : 0;
            var o = cast.StanceOf<DuelStance>(i);
            if (o.Swing == null)
            {
                o.Swing = who.SwingOf(i);
                o.X = i.X;
            }
            var m = o.Moves;
            var swing = o.Swing;
            bool flies = who.Leaps(swing);
            int hand = swing.From;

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
                o.Clean = clash.Clean;
                o.Caught = caught;
                m.Start(Act.Clash);
            }
            else if (o.Clash >= 0 && (o.Clash += beat) > Clash.HoldFor(o.Clean))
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
            o.GoTo(x, d, k, tick);
            bool leaps = coming && !locked && thrown <= 0 && left < Springs && flies;
            double up = thrown * u * 2.2 + (leaps ? Math.Sin(left / Springs * Math.PI) * who.Hop : 0);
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
                    o.Winding = Math.Max(0.1, (left - (flies ? Springs : lead)) * 0.75);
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
                        i.Due <= 0 ? Swing.Along(2, -i.Due, 0.09)
                        : swing.Springs ? 2 - left / Springs
                        : 1 + go;
                    break;
                case Act.Follow:
                    m.Follow(tick);
                    break;
                case Act.Clash:
                    m.At = 1.86;
                    break;
            }

            o.Face = Ease(o.Face, i.Alert ? Clamp(Math.Atan2(s.You.X - x, Math.Max(1, ahead)), -0.7, 0.7) : 0, 14, locked ? beat : tick);
            double y = i.Y + o.Up;
            pen.At(x, y, d, 0, o.Face, -o.Sway, k);
            var f = cast.Enter(i, who.Role, pen.Base, k);
            f.Floor = i.Y;
            f.Aloft = o.Up > 0.05;
            f.Right = who.Right;
            f.Left = who.Left;
            f.Cue = m.Cue;
            f.Gaze = 0.5;
            bool runs = o.Walks && !i.Bounced,
                slides = i.Bounced && coming && !locked; // sent back down the hall he goes as fast as you do, with his heels dug in
            if (slides && !leaps && tick > 0 && luck.Next() < (thrown > 0 ? 0.5 : 0.25))
                debris.Dust(x, i.Y, d - 0.3, 1, 2, s.You.Speed * 0.6, 0.16);
            switch (act)
            {
                case Act.Clash:
                    f.Beat = beat;
                    if (o.Caught)
                    {
                        Duellist.Cross(f, m.Since, Snap);
                        break;
                    }
                    f.Play(swing.Clip, swing.Time(m.At), Snap);
                    f.Through = clash.At;
                    f.Aimed = 1;
                    break;
                case Act.Stagger:
                    f.Play(Clips.Recoil, 0.05 + m.Since, 0.07);
                    break;
                case Act.Wind:
                case Act.Strike:
                    if (leaps && who.Hop > 0)
                    {
                        f.Play(Clips.JumpDown, 0.5, 0.12);
                        f.Above(swing.Clip, swing.Time(m.At));
                    }
                    else if (runs && !leaps)
                    {
                        o.Go(f, k);
                        f.Above(swing.Clip, swing.Time(m.At));
                    }
                    else
                    {
                        f.Play(swing.Clip, swing.Time(m.At), 0.12);
                        f.Planted = !slides;
                    }
                    break;
                case Act.Follow:
                    f.Play(swing.Clip, swing.Time(m.At), 0.12);
                    f.Planted = true;
                    break;
                default:
                    if (runs)
                        o.Go(f, k);
                    else
                        f.Planted = !slides;
                    who.Guard(f, i, t);
                    break;
            }

            if (locked) // where they meet: on his crossed blades, or in front of you on the side it came from
            {
                double gapX = x - s.You.X,
                    apart = Math.Max(0.4, Hypot(gapX, ahead)),
                    ux = gapX / apart,
                    ud = ahead / apart,
                    wide = hand * (0.3 + (k - 1) * 0.35);
                var at = o.Caught
                    ? f.Body.Apply(0, 1.75, 0.4)
                    : new Vec(s.You.X + ux * 0.66 - ud * wide, s.You.Y + 1.5 + (k - 1) * 0.85, -(s.You.D + ud * 0.66 + ux * wide));
                clash.Meet(at, hand);
                if (!o.Caught)
                    f.Through = at;
                if (!o.Rang && o.Clash >= Snap - 0.002)
                {
                    o.Rang = true;
                    clash.Ring(o.Clean || o.Caught, s.You.Speed);
                }
            }
            pen.Home();
            f.TrailRight = act == Act.Strike && go > 0.12 || act == Act.Follow && m.At < 3 || locked && !o.Caught && !o.Rang;
            if (!coming || locked)
                return;

            // The mark says his blow is yours to answer. The flash says now, nearly
            var tip = f.Body.Apply(-swing.Point.X, swing.Point.Y, swing.Point.Z);
            double pop = 0.8 + 0.5 * Clamp(1 - u * 6, 0, 1);
            if (left > 0.02)
                pen.Put(Parts.Alert, x, y + 2.45 * k, -d, pop, pop, 1, 0, 0, 0, 0xffffff, 1);
            double flash = left < lead + 0.03 ? Clamp((left - lead + 0.13) / 0.16, 0, 1) : 0;
            if (flash > 0)
                pen.Put(Parts.Glint, tip.X, tip.Y, tip.Z + 0.15, 1.2 + flash, 1.2 + flash, 1, 0, 0, 0, 0xffffff, 1);
        }
    }
}
