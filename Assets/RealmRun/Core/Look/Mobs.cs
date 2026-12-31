using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    public sealed partial class Look
    {
        sealed class Mob : Stance
        {
            public readonly Moves Moves = new Moves();
            public double Winding, Clash = -1, Settling, Ahead, Up; // Clash: seconds since your blades met. Settling: seconds until he is drawn just where the rules have him again. Ahead: how far in front of you he is drawn
            public bool Beaten, Bounced, Rang, Clean, Caught;       // Beaten, Bounced: last frame's, to see when it starts. Caught: he stopped your cut, instead of you his
            public Mob(double x, double d) : base(x, d) { }
        }
        readonly Dictionary<Item, Mob> crowd = new Dictionary<Item, Mob>();

        static readonly Pose behindShield = Hold(-0.5, 1.34, -0.02, -0.1, 0.95, 0.25, 0, 0.12).Free(0.18, 1.05, 0.34), crossed = Crossed();
        static Pose Crossed() { var p = Hold(-0.2, 1.16, 0.42, 0.7, 0.7, 0.2, 0, 0.1, 0, 0.1).Free(0.2, 1.16, 0.48); p.OffBlade = new Vec(-0.7, 0.7, 0.2).Normal; return p; }
        static readonly Arm bothHands = new Arm(Part.Cleaver, 1.1, true);

        // One of the crowd on the run, on his own two feet. The rules are in Rules/Mobs.cs
        void DrawMob(Run s, Item i)
        {
            if (i.Mood == Mood.Duel || i.Mood == Mood.Block) { DrawDuel(s, i); return; }
            bool strike = i.Mood == Mood.Strike, shield = i.Kind == ItemKind.Shield, red = strike && i.Alert; double away = i.D - s.D, breath = Math.Sin(s.Time * 3 + i.Nerve * 9);
            double leap = i.Leap > 0 ? Math.Sin(i.Leap / SpringTime * Math.PI) : 0, y = i.Y + leap * (i.Mood == Mood.Dodge ? 0.35 : 0.6);
            if (!crowd.TryGetValue(i, out var o)) crowd[i] = o = new Mob(i.X, i.D);
            double vx = tick > 0 ? (i.X - o.X) / tick : 0, vd = tick > 0 ? (i.D - o.D) / tick : 0; Footwork(o, i.X, i.D, y, tick, 1, shield ? 0.28 : 0.2);
            if (leap > 0.05) foreach (var t in o.Feet) { t.X = i.X + t.Q * 0.2; t.D = i.D + 0.2 + t.Q * 0.25; t.Y = y + (t.Q > 0 ? 0.4 : 0.1); t.T = 1; }
            o.Sway = Ease(o.Sway, Clamp(vx * 0.07, -0.45, 0.45), 14, tick);

            if (red) // where his swing will land. It fills as you get there
            {
                Pen.Home(); double part = Clamp(1 - away / (Math.Max(8, s.Speed) * 1.3), 0, 1), len = StrikeLong, mid = i.D - 0.3 - len / 2;
                Flat(Part.Strip, i.X, i.Y + 0.05, mid, StrikeWide * 2, len, Palette.Pale, 0.7); if (part > 0.02) Flat(Part.Strip, i.X, i.Y + 0.065, i.D - 0.3 - len * part / 2, StrikeWide * 2, len * part, Palette.Red);
            }

            // He lifts his weapon when he sees you, draws it back as you come and brings it down as you meet
            var m = o.Moves; var keys = strike ? slam : oneRight;
            if (i.Swung > 0 && !shield)
            {
                if (m.Act != Act.Strike && m.Act != Act.Follow) { m.Start(Act.Strike); m.Cut(keys); }
                if (i.Swung < 1 && m.Act == Act.Strike) m.GoTo(2 * (strike ? Math.Min(1, i.Swung * 2.2) : Math.Pow(i.Swung, 1.6))); else { m.Act = Act.Follow; m.GoTo(Math.Max(2, m.At) + tick / 0.1); }
            }
            else m.Now = shield ? behindShield : Pose.Mix(waitOne, strike ? keys[0] : Pose.Mix(readyOne, keys[0], Smooth(1.6 - away / 9)), Smooth(i.Raise));

            double face = i.Alert ? Math.Atan2(s.X - i.X, Math.Max(-3, away)) : 0, run = Clamp(-vd * 0.06, 0, 0.4), coil = i.Mood == Mood.Dodge && i.Alert && !i.Sprung ? Clamp(1.2 - away / Math.Max(8, s.Speed), 0, 0.4) : 0;
            var p = m.Now; p.Hand.Y += breath * 0.014; p.Off.Y += breath * 0.014; AtHip(i.X, y, i.D, run + p.Lean * 0.25, face, -o.Sway, 0.8 - p.Sink - coil * 0.6 + breath * 0.012);
            var who = Enter(i, shield ? Role.Shieldman : Role.Grunt, Pen.Base); Planted(who, o); who.Floor = i.Y; if (shield) Pen.Put(Part.Shield, 0, 0.92, 0.46);
            Strike(who, strike ? bothHands : arms[0], p); who.Bow += run * 0.4; if (strike) who.Long = 1.3; if (red) { who.Heat = 0.45 + 0.55 * i.Raise; who.Trail = Palette.Fire; }
            who.TrailRight = m.Act == Act.Strike && m.At > 0.3 || m.Act == Act.Follow && m.At < 3;
        }

        // A real fighter on the run, drawn as the ones you meet in the group fights. The rules are in Rules/Duels.cs
        void DrawDuel(Run s, Item i)
        {
            bool twin = i.Mood == Mood.Block, coming = i.Coming; double k = twin ? 1.02 : 1.08, lead = s.Gate.Lead, left = coming ? Math.Max(0, i.Due) : 9, breath = Math.Sin(s.Time * 3 + i.Nerve * 9), u = coming ? 1 - left / i.Span : 0;
            double go = coming && left < lead ? Math.Pow(1 - left / lead, 2.2) : 0, thrown = coming && i.Bounced ? Clamp(1 - u * 2.4, 0, 1) : 0; int hand = twin || i.Nerve < 0.5 ? 1 : -1;
            var keys = twin ? pairRight : hand > 0 ? fromRight : fromLeft; var arm = arms[twin ? 2 : 1];
            if (!crowd.TryGetValue(i, out var o)) crowd[i] = o = new Mob(i.X, i.D); var m = o.Moves;

            // The blades meet, lock and part. While they do he is drawn right in front of you, wherever the rules have him
            bool beaten = i.Beaten > 0, met = beaten && !o.Beaten, caught = i.Bounced && !o.Bounced; o.Beaten = beaten; o.Bounced = i.Bounced;
            if (met || caught) { o.Clash = 0; o.Rang = false; o.Clean = clean; o.Caught = caught; m.Start(Act.Clash); } else if (o.Clash >= 0 && (o.Clash += beat) > HoldFor(o.Clean)) { o.Clash = -1; o.Settling = 0.3; }
            bool locked = o.Clash >= 0; double x = i.X, ahead = i.D - s.D;
            if (locked) { x = Ease(o.X, s.X + Clamp(i.X - s.X, -0.35, 0.35), 60, beat); ahead = Ease(o.Ahead, o.Caught ? 1.6 : 1 + 0.6 * k, 60, beat); }
            else if (o.Settling > 0) { o.Settling -= tick; x = Ease(o.X, x, 24, tick); ahead = Ease(o.Ahead, ahead, 24, tick); }
            double d = s.D + ahead, vx = tick > 0 ? (x - o.X) / tick : 0; o.Ahead = ahead;
            o.Up = coming ? Math.Sin(Clamp(left / 0.42, 0, 1) * Math.PI) * 0.55 + thrown * u * 2.2 : Ease(o.Up, 0, 40, beat); if (locked) o.Up = Ease(o.Up, 0, 40, beat); double y = i.Y + o.Up;

            Footwork(o, x, d, y, tick, k, 0.26); bool skid = locked || thrown > 0 || beaten;
            if (skid || o.Up > 0.08) // skidding back with his heels dug in, or in the air
            {
                foreach (var t in o.Feet) { t.X = x + t.Q * (skid ? 0.3 : 0.2) * k; t.D = d - (locked ? 0 : skid ? 0.35 : -0.2) + t.Q * 0.22; t.Y = y + (skid ? 0 : t.Q > 0 ? 0.36 : 0.08); t.T = 1; }
                if (thrown > 0 && tick > 0 && random() < 0.5) Dust(x, i.Y, d - 0.3, 1, 2, s.Speed * 0.6, 0.16);
            }
            o.Sway = Ease(o.Sway, Clamp(vx * 0.05, -0.4, 0.4), 14, tick);

            var act = locked ? Act.Clash : beaten || thrown > 0 ? Act.Stagger : go > 0 ? Act.Strike : i.Past ? Act.Follow : coming && left < 0.95 ? Act.Wind : Act.Guard; var rest = twin ? crossed : Pose.Mix(waitTwo, readyTwo, Smooth(i.Raise)); // the twin waits behind two crossed blades, which is how you know he will catch your cut
            if (m.Act == Act.None) m.Now = rest;
            if (act != m.Act) { if (act != Act.Clash) m.Start(act); if (act == Act.Strike || act == Act.Follow && m.Swing == null) m.Cut(keys); if (act == Act.Wind) o.Winding = Math.Max(0.1, (left - lead) * 0.75); }
            switch (act)
            {
                case Act.Strike: m.GoTo(go * 2); break;
                case Act.Follow: m.GoTo(Math.Max(2, m.At) + tick / 0.1); break;
                case Act.Wind: m.Become(Pose.Mix(rest, keys[0], 1 + 0.07 * Clamp((m.Since - o.Winding) / 0.2, 0, 1)), o.Winding, tick); break;
                case Act.Clash: var stopped = o.Caught ? crossed : Pose.Mix(keys[1], keys[2], 0.55); stopped.Aimed = o.Caught ? 0 : 1; m.Become(stopped, Snap, beat); break;
                case Act.Stagger: m.Become(hand > 0 ? thrownRight : thrownLeft, 0.07, tick); break;
                default: m.Become(rest, 0.2, tick); break;
            }

            double face = i.Alert ? Clamp(Math.Atan2(s.X - x, Math.Max(1, ahead)), -0.7, 0.7) : 0; var p = m.Now; p.Hand.Y += breath * 0.014; p.Off.Y += breath * 0.014;
            AtHip(x, y, d, p.Lean * 0.25 + (coming && !skid ? 0.12 : 0) - thrown * 0.25, face, -o.Sway, 0.8 - p.Sink + breath * 0.012, k);
            var who = Enter(i, twin ? Role.Twin : Role.Blade, Pen.Base, k); Planted(who, o); who.Floor = i.Y;
            if (locked) // where they meet: on his crossed blades, or in front of you on the side it came from
            {
                double gapX = x - s.X, apart = Math.Max(0.4, Hypot(gapX, ahead)), ux = gapX / apart, ud = ahead / apart, wide = hand * (0.3 + (k - 1) * 0.35); clashHand = hand; who.Beat = beat;
                clashAt = o.Caught ? who.Body.Apply(0, 1.38, 0.5) : new Vec(s.X + ux * 0.66 - ud * wide, s.Y + 1.5 + (k - 1) * 0.85, -(s.D + ud * 0.66 + ux * wide));
            }
            Strike(who, arm, p, clashAt); if (locked && !o.Caught) m.Settle(pointed); var tip = tipAt; Pen.Home();
            who.TrailRight = act == Act.Strike && go > 0.12 || act == Act.Follow && m.At < 3 || locked && !o.Caught && !o.Rang; if (locked && !o.Rang && o.Clash >= Snap - 0.002) { o.Rang = true; Ring(o.Clean || o.Caught, s.Speed); }
            if (!coming || locked) return;

            // The mark says his blow is yours to answer. The flash says now, nearly
            double pop = 0.8 + 0.5 * Clamp(1 - u * 6, 0, 1); if (left > 0.02) Pen.Put(Part.Alert, x, y + 2.45 * k, -d, pop, pop, 1, 0, 0, 0, 0xffffff, 1);
            double flash = left < lead + 0.03 ? Clamp((left - lead + 0.13) / 0.16, 0, 1) : 0; if (flash > 0) Pen.Put(Part.Glint, tip.X, tip.Y, tip.Z + 0.15, 1.2 + flash, 1.2 + flash, 1, 0, 0, 0, 0xffffff, 1);
        }
    }
}
