using System;
using System.Collections.Generic;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    public sealed partial class Look
    {
        readonly Dictionary<Foe, Fighter> stances = new Dictionary<Foe, Fighter>(); readonly List<Foe> gone = new List<Foe>();

        sealed class Fighter : Stance
        {
            public readonly Moves Moves = new Moves();
            public Blow Blow; public int Hand = 1;                   // the blow his arms are busy with, and which side it comes from: 1 his right, -1 his left
            public double Winding, Face, Step, Shove, Jolt, JoltSide;  // seconds he takes to wind up. Step: towards you. Shove: away from you. Jolt: shaken by a hit
            public double Clash = -1, Reel, Struck, After, Down = -1, Drift; public bool Rang, Clean, Guarded; public double Caught; // Caught: seconds left of him holding your blade off. Clash: seconds since you parried him. Down: seconds since he fell
            public Pose Kneels; public double Recoil, Flinch, Tall = 0.8;                  // Recoil, Flinch: last frame's, to see when a new one starts
            public Fighter(double x, double d) : base(x, d) { }
        }

        // ---------- Standing about ----------
        static readonly Pose
            readyTwo = Hold(-0.12, 1.04, 0.4, 0.34, 0.86, 0.42, -0.25, 0.08, 0, 0.05), readyOne = Hold(-0.36, 1.12, 0.34, 0.24, 0.86, 0.4, -0.35, 0.08, 0, 0.05).Free(0.3, 1.12, 0.36), readyPair = Hold(-0.34, 1.04, 0.36, 0.3, 0.8, 0.5, -0.2, 0.12, 0, 0.08).Free(0.3, 1.2, 0.38),
            waitTwo = Hold(-0.2, 0.86, 0.32, 0.55, -0.42, 0.6, -0.1), waitOne = Hold(-0.48, 0.84, 0.16, -0.12, -0.35, 0.9, -0.1).Free(0.47, 0.82, 0.12), waitPair = Hold(-0.48, 0.86, 0.18, 0.15, -0.35, 0.9).Free(0.48, 0.86, 0.18), shouldered = Hold(-0.32, 1.12, 0.26, -0.24, 0.62, -0.72, -0.1),
            blockTwo = Hold(-0.32, 1.24, 0.42, 0.88, 0.42, 0.16, 0.1, -0.1, 0, 0.1), blockOne = Hold(-0.3, 1.3, 0.42, 0.82, 0.52, 0.16, 0.2, -0.12, 0, 0.1).Free(0.42, 1.05, 0.05), blockPair = Hold(-0.2, 1.2, 0.44, 0.7, 0.7, 0.2, 0, -0.1, 0, 0.1).Free(0.2, 1.2, 0.48),
            sprawled = Hold(-0.66, 1.3, 0.02, -0.75, 0.65, -0.05).Free(0.66, 1.5, 0.04), // flat on his back
            hurt = Hold(-0.56, 0.98, 0.05, -0.6, 0.25, 0.4, 0.25, -0.35, 0.1, 0.1, -0.3).Free(0.56, 1.02, 0.1),
            // knocked off a parry: the weapon thrown back over the shoulder it came from, chest wide open
            thrownRight = Hold(-0.56, 1.66, -0.16, -0.5, 0.5, -0.7, -0.75, -0.5, 0.12, 0.1, -0.25).Free(0.6, 1.2, 0.16), thrownLeft = Hold(0.1, 1.64, 0.2, 0.8, 0.5, -0.4, 0.75, -0.45, -0.12, 0.1, -0.25).Free(0.56, 1.5, -0.1),
            // spent: bent over with the point hanging
            openPose = Hold(-0.44, 0.78, 0.26, -0.4, -0.62, 0.62, -0.25, 0.42, 0.08, 0.14, 0.35).Free(0.32, 0.86, 0.36),
            brokenPose = Hold(-0.4, 1.1, 0.4, -0.3, -0.9, 0.2, -0.15, 0.38, 0.1, 0.34, 0.45).Free(0.36, 0.84, 0.36);
        static readonly double[] throwsBack = { 0.4, 0.62 }; // how far a parry sends him, and a perfect one

        static Pose[] SwingOf(FoeKind who, BlowKind k, int hand)
        {
            if (who == FoeKind.Goon) return k == BlowKind.Cut ? hand > 0 ? oneRight : oneLeft : k == BlowKind.Low ? oneLow : k == BlowKind.High ? oneHigh : oneSlam;
            if (who == FoeKind.Twin) return k == BlowKind.Cut ? hand > 0 ? pairRight : pairLeft : k == BlowKind.Low ? pairLow : k == BlowKind.High ? pairHigh : pairSlam;
            return k == BlowKind.Cut ? hand > 0 ? fromRight : fromLeft : k == BlowKind.Low ? low : k == BlowKind.High ? high : slam;
        }
        static Pose For(FoeKind who, Pose one, Pose pair, Pose two) => who == FoeKind.Goon ? one : who == FoeKind.Twin ? pair : two;

        static readonly Role[] roles = { Role.Grunt, Role.Blade, Role.Twin, Role.Brute, Role.King };
        static readonly Arm[] arms = { new Arm(Part.Cleaver, 0.85), new Arm(Part.Saber, 1.25, true), new Arm(Part.TwinBlade, 0.9, false, true), new Arm(Part.Greatsword, 1.4, true), new Arm(Part.KingSword, 1.6, true) };

        // The next blow he still has to land, and the seconds left. One you parried is over, and a wave has left his hands well before it reaches you
        static Blow NextOf(Attack a, Foe e, out double left, out int nth)
        {
            left = 9; nth = 0; if (a == null || a.Foe != e) return null; double t = a.Left; Blow last = null;
            for (int j = a.Index; j < a.Blows.Count; j++)
            {
                var b = a.Blows[j]; if (j > a.Index) t += b.After; if (b.Foe != e) break; if (j == a.Index && a.Parried) continue;
                last = b; nth = j; left = b.Far && b.Kind != BlowKind.Slam ? t - WaveTime : t; if (left > -LateBy) return b;
            }
            return last;
        }

        const double Snap = 0.03; // seconds for two blades to meet once you parry
        static double HoldFor(bool clean) => clean ? 0.15 : 0.085; // and how long they stay locked
        Vec clashAt; int clashHand = 1; bool clean, returned; Foe blocker; // returned: you sent his wave back, so no blades met. blocker: who has just knocked your cut aside

        void DrawFoe(Run s, Fight f, Foe e, double d) // no fight yet if he is still waiting down the hall
        {
            double k = Of(e.Kind).Size, lead = s.Gate.Lead, dt = tick, D = d + e.Z; bool king = e.Kind == FoeKind.King, brute = e.Kind == FoeKind.Brute;
            if (!stances.TryGetValue(e, out var o)) { stances[e] = o = new Fighter(e.X, D); o.Moves.Now = StandingOf(e, false); }
            var m = o.Moves; bool parried = e.Recoil > o.Recoil + 1e-6, struck = !parried && e.Flinch > o.Flinch + 1e-6; o.Recoil = e.Recoil; o.Flinch = e.Flinch;
            bool sent = parried && returned; if (sent) parried = false; if (blocker == e) { blocker = null; o.Caught = Snap + HoldFor(false); o.Rang = false; }
            if (parried) { o.Clash = 0; o.Rang = false; o.Clean = clean; o.Reel = o.After = o.Struck = 0; m.Start(Act.Clash); }
            if (e.Dead && o.Clash < 0) { if (o.Down == -1) Fall(e, o, D); return; }

            // What the rules say he is doing, for the marks on the floor and the colours
            var a = f?.Attack != null && f.Attack.Foe == e ? f.Attack : null; Blow now = a?.Now, warn = now; double warnLeft = a != null ? a.Left : 9;
            if (warn != null && warn.Far) { int j = a.Index; while (j < a.Blows.Count - 1 && warn.Kind != BlowKind.Slam && warnLeft < WaveTime - 0.12) { warn = a.Blows[++j]; warnLeft += warn.After; } if (warn.Kind != BlowKind.Slam) warnLeft -= WaveTime; }
            bool broken = f?.Combo != null && f.Combo.Foe == e, red = warn != null && warn.Kind != BlowKind.Cut, isOpen = !broken && e.Open > 0, front = f == null || f.Front == e || king;
            double warnGo = warn != null && warnLeft < lead ? Math.Pow(1 - Math.Max(0, warnLeft) / lead, 2.2) : 0;
            double warnWind = warn != null ? Clamp(a.Time / Math.Max(0.1, (warn.After - lead) * 0.75), 0, 1) : 0; bool idle = f != null && !front && a == null && e.Open == 0 && o.Clash < 0; // those waiting their turn are pale, so the one to watch stands out

            // What his arms are doing
            var blow = NextOf(a, e, out double left, out int nth); double go = blow != null && left < lead ? Math.Pow(1 - Math.Max(0, left) / lead, 2.2) : 0;
            if (struck) { o.Struck = 0.2; o.Guarded = !isOpen && !broken && e.MaxGuard > 0 && !s.CanPress(e); o.Jolt = o.Guarded ? 0.45 : 1; o.JoltSide = s.SwingSide; }
            if (o.Clash >= 0) { o.Clash += o.Clash < HoldFor(o.Clean) ? beat : dt; if (o.Clash > HoldFor(o.Clean) + 0.01) { o.Clash = -1; if (e.Dead) { Fall(e, o, D); return; } o.Jolt = 1; o.JoltSide = o.Hand; o.Reel = blow != null ? 0 : broken ? 0.26 : 0.4; } }
            if (sent) { o.Clean = clean; o.Jolt = 1; o.JoltSide = -o.Hand; o.Reel = blow != null ? 0 : 0.4; }
            o.Reel = Math.Max(0, o.Reel - dt); o.Struck = Math.Max(0, o.Struck - dt);
            if (m.Act == Act.Strike && (blow != o.Blow || go == 0)) { if (m.At > 1.2) { o.After = o.Blow.Kind == BlowKind.Slam ? 0.34 : 0.2; m.Act = Act.Follow; } }
            o.After = blow != null && left < lead ? 0 : Math.Max(0, o.After - dt);
            var act = o.Clash >= 0 ? Act.Clash : o.Caught > 0 ? Act.Block : o.Reel > 0 || e.Thrown > 0 ? Act.Stagger : broken ? Act.Broken : go > 0 ? Act.Strike : o.After > 0 ? Act.Follow : blow != null ? Act.Wind : o.Struck > 0 ? o.Guarded ? Act.Block : Act.Hurt : isOpen ? Act.Open : f == null || !front ? Act.Wait : Act.Guard;
            if (act != m.Act || blow != o.Blow && (act == Act.Wind || act == Act.Strike))
            {
                if (blow != null && blow != o.Blow) o.Hand = nth % 2 == 0 || blow.Kind != BlowKind.Cut ? 1 : -1;
                m.Start(act); if (blow != null) o.Blow = blow; if (act == Act.Wind) o.Winding = Math.Max(0.1, (left - lead) * 0.75); if (act == Act.Strike) { m.Cut(SwingOf(e.Kind, blow.Kind, o.Hand)); }
            }
            double breath = Math.Sin(s.Time * 3 + e.HomeX * 2);
            switch (act)
            {
                case Act.Strike: m.GoTo(go * 2 + (left < 0 ? Math.Min(1, -left / 0.1) : 0)); break;
                case Act.Follow: m.GoTo(Math.Max(2, m.At) + dt / 0.1); break;
                case Act.Wind: var wound = SwingOf(e.Kind, blow.Kind, o.Hand)[0]; m.Become(Pose.Mix(StandingOf(e, true), wound, 1 + 0.07 * Clamp((m.Since - o.Winding) / 0.2, 0, 1)), o.Winding, dt); break; // draws back a touch further before it comes
                case Act.Clash: var swing = SwingOf(e.Kind, BlowKind.Cut, o.Hand); var locked = Pose.Mix(swing[1], swing[2], 0.55); locked.Aimed = 1; if (e.Kind == FoeKind.Twin && o.Hand < 0) { locked = locked.Flip(); } m.Become(locked, Snap, beat); break;
                case Act.Stagger: m.Become(Thrown(e.Kind, o), 0.1, dt); break;
                case Act.Broken: m.Become(brokenPose, 0.24, dt); break;
                case Act.Block: m.Become(For(e.Kind, blockOne, blockPair, blockTwo), o.Caught > 0 ? Snap : 0.04, o.Caught > 0 ? beat : dt); break;
                case Act.Hurt: m.Become(hurt, 0.05, dt); break;
                case Act.Open: m.Become(openPose, 0.3, dt); break;
                default: m.Become(StandingOf(e, act == Act.Guard), act == Act.Guard ? 0.26 : 0.4, dt); break;
            }

            // Where he stands. He steps into a swing, and a parry sends him back
            double hx = s.X + (me?.Ox ?? 0), hd = s.D + (me?.Oz ?? 0), gapX = e.X - hx, gapD = Math.Max(0.4, D - hd), apart = Hypot(gapX, gapD);
            if (act == Act.Clash) o.Step = Ease(o.Step, Clamp(apart - 1 - 0.6 * k, -0.5, 0.9), 60, beat); else o.Step = act == Act.Strike ? Math.Max(o.Step, go * 0.35) : Ease(o.Step, act == Act.Follow ? 0.35 : 0, act == Act.Stagger ? 14 : 7, dt);
            o.Shove = Ease(o.Shove, act == Act.Stagger || act == Act.Broken && e.Open == 0 && m.Since < 0.3 ? throwsBack[o.Clean ? 1 : 0] : 0, act == Act.Stagger ? 13 : 4, dt); o.Jolt = Ease(o.Jolt, 0, 11, dt);
            double move = o.Shove - o.Step + (act == Act.Clash ? 0 : o.Jolt * 0.14), px = e.X + gapX / apart * move * (act == Act.Clash ? 1 : 0.6), pd = D + move;
            Footwork(o, px, pd, e.Y, dt, k, 0.24);
            if (e.Y > 0.05) foreach (var t in o.Feet) { t.X = px + t.Q * 0.2 * k; t.D = pd + 0.25 * k + t.Q * 0.2; t.Y = e.Y + (t.Q > 0 ? 0.35 : 0.1) * k; t.T = 1; }
            double movedX = double.IsNaN(o.LastX) ? 0 : px - o.LastX, movedD = double.IsNaN(o.LastD) ? 0 : pd - o.LastD, pace = Math.Min(1, Hypot(movedX, movedD) / Math.Max(0.001, dt) / 5);
            if (dt > 0) { o.Sway = Ease(o.Sway, Clamp(movedX / dt * 0.05, -0.3, 0.3), 14, dt); o.LastX = px; o.LastD = pd; o.Face = Ease(o.Face, f == null ? 0 : Clamp(Math.Atan2(-gapX, gapD), -0.95, 0.95), 12, dt); }

            Pen.Home(); if (f != null && f.Combo == null && s.Target() == e && e.Z < 5) Flat(Part.Reticle, px, 0.05, pd, 1.7 * k, 1.7 * k, Palette.White);
            var p = m.Now; p.Lean -= o.Jolt * 0.3; p.Twist += o.Jolt * o.JoltSide * -0.3; p.Nod -= o.Jolt * 0.25; p.Hand.Y += breath * 0.014; p.Off.Y += breath * 0.014; o.Tall = 0.8 - p.Sink;
            AtHip(px, e.Y, pd, p.Lean * 0.25 + pace * 0.1 * (act == Act.Stagger ? -1 : 1), o.Face, -o.Sway, o.Tall + breath * 0.01, k);
            var who = Enter(e, roles[(int)e.Kind], Pen.Base, k); Planted(who, o); who.Floor = e.Y > 0.05 ? 0 : e.Y; who.Heat = red ? 0.35 + 0.65 * Math.Max(warnWind, warnGo) : 0;
            who.Tint = broken ? Palette.Gold : isOpen ? 0xe0b84a : 0xc4c9d6; who.Tinted = broken ? 0.55 : isOpen ? 0.35 : idle ? 0.55 : 0;
            var aim = new Vec();
            if (o.Caught > 0) { clashAt = who.Body.Apply(0, 1.38, 0.5); who.Beat = beat; if (!o.Rang && m.Since >= Snap - 0.002) { o.Rang = true; Ring(true, 0); } o.Caught -= beat; } // your cut stops on his blade
            if (act == Act.Clash) // where the blades meet: in front of you, on the side it came from
            {
                double ux = gapX / apart, ud = gapD / apart, wide = o.Hand * (0.3 + (k - 1) * 0.35); clashAt = new Vec(hx + ux * 0.66 - ud * wide, s.Y + 1.5 + (k - 1) * 0.85, -(hd + ud * 0.66 + ux * wide)); clashHand = o.Hand; aim = clashAt;
                if (e.Kind == FoeKind.Twin && o.Hand < 0) { p.OffBlade = m.Now.OffBlade = who.Body.Undo(aim) - p.Off; p.Aimed = 0; }
            }
            Strike(who, arms[(int)e.Kind], p, aim); if (act == Act.Clash) m.Settle(pointed); var tip = tipAt; Pen.Home();
            bool cuts = act == Act.Clash && !o.Rang || act == Act.Strike && go > 0.12 || act == Act.Follow && m.At < 3, both = o.Blow != null && o.Blow.Kind != BlowKind.Cut; who.TrailRight = cuts && (e.Kind != FoeKind.Twin || o.Hand > 0 || both); who.TrailLeft = cuts && e.Kind == FoeKind.Twin && (o.Hand < 0 || both); who.Trail = both && act != Act.Clash ? Palette.Fire : Palette.Steel; if (act == Act.Clash) who.Beat = beat;
            if (act == Act.Clash && !o.Rang && o.Clash >= Snap - 0.002) { o.Rang = true; Ring(o.Clean, 0); }
            if (warn != null && !red && s.Gate.Glint && warnLeft < lead + 0.02 && warnLeft > lead - 0.11 && o.Clash < 0) Pen.Put(Part.Glint, tip.X, tip.Y, tip.Z + 0.12, 1.1, 1.1, 1, 0, 0, 0, 0xffffff, 1);
            if (f == null || e.Dead) return;

            double top = 2.35 * k + 0.1;
            if (a != null && f.Front != e && !broken) // one cutting in from the side gets a mark and a line to you
            {
                Pen.Put(Part.Alert, px, top + 0.28, -pd, 0.8, 0.8, 1, 0, 0, 0, 0xffffff, 1); Pen.Put(Part.Strip, (e.X + s.X) / 2, 0.05, -(d + e.Z / 2), 0.42, Hypot(s.X - e.X, e.Z), 1, -Quarter, Math.Atan2(s.X - e.X, e.Z), 0, 0xffffff, 0.55);
            }
            else if (e.MaxGuard > 0 && !broken && !king && !idle) { Bar(Palette.Gold, px, top, pd, 0.13, e.Guard / e.MaxGuard); Bar(Palette.Red, px, top - 0.19, pd, 0.07, e.Hp / e.MaxHp); }
            if (now != null && now.Far) DrawWaves(a, d); else if (red) DrawWarning(a, warn, d, warnLeft < lead, warnGo);
            if (broken) DrawBeat(s, f.Combo, px, 1.1 * k, pd);
        }

        static Pose StandingOf(Foe e, bool ready) => ready || e.Kind == FoeKind.King ? For(e.Kind, readyOne, readyPair, readyTwo) : e.Kind == FoeKind.Brute ? shouldered : For(e.Kind, waitOne, waitPair, waitTwo);
        static Pose Thrown(FoeKind who, Fighter o)
        {
            var p = who == FoeKind.Twin ? o.Hand > 0 ? thrownRight : thrownRight.Flip() : o.Hand > 0 ? thrownRight : thrownLeft; if (!o.Clean) p = Pose.Mix(For(who, readyOne, readyPair, readyTwo), p, 0.8);
            return p;
        }

        // ---------- Falling ----------
        void Fall(Foe e, Fighter o, double D) { o.Down = 0; o.X = e.X; o.D = D + o.Shove - o.Step; o.Drift = e.Kind == FoeKind.King ? 2 : 4.5; }

        // Knocked flat on his back, then he crumbles into light. The king drops to his knees first
        void DrawFallen(Foe e, Fighter o)
        {
            bool king = e.Kind == FoeKind.King; double k = Of(e.Kind).Size, dt = tick, t = o.Down += dt, late = king ? 0.75 : 0, stays = king ? 1.6 : 0.5, fades = king ? 1.3 : 0.6; o.D += o.Drift * dt; o.Drift *= Math.Exp(-5 * dt); if (t > stays + fades) { gone.Add(e); return; }
            double over = Clamp((t - late) / 0.38, 0, 1); over *= over; if (o.Moves.Act != Act.None) o.Moves.Start(Act.None); var p = Pose.Mix(o.Moves.From, king && t < late ? brokenPose : sprawled, Smooth((king && t >= late ? t - late : t) / (king ? 0.3 : 0.2))); if (king && t < late) o.Kneels = p; else if (king) p = Pose.Mix(o.Kneels, sprawled, Smooth((t - late) / 0.38));
            double tall = Lerp(king ? Lerp(o.Tall, 0.44, Smooth(t / 0.3)) : o.Tall, 0.19, over), sin = Math.Sin(o.Face), cos = Math.Cos(o.Face);
            for (int i = 0; i < 2; i++) { var g = o.Feet[i]; double ahead = Lerp(king ? i == 0 ? -0.45 : 0.25 : 0.1, 0.85, over); g.X = Ease(g.X, o.X + (g.Q * 0.2 + sin * ahead) * k, 16, dt); g.D = Ease(g.D, o.D - cos * ahead * k, 16, dt); g.Y = 0; }
            if (over >= 1 && o.After >= 0) { o.After = -1; Dust(o.X, 0, o.D + 0.6 * k, king ? 26 : 9, king ? 4 : 2.5, 1, king ? 0.22 : 0.14); if (king) Shake(0.25); }
            AtHip(o.X, 0, o.D, -1.42 * over, o.Face, 0, tall, k); var who = Enter(e, roles[(int)e.Kind], Pen.Base, k); Planted(who, o); p.Lean *= 1 - over; p.Sink = 0; Strike(who, arms[(int)e.Kind], p); who.Gone = Clamp((t - stays) / fades, 0, 1); who.Floor = who.Gone > 0 ? -99 : 0;
        }

        void DrawTheFallen()
        {
            foreach (var pair in stances) if (pair.Key.Dead && pair.Value.Down >= 0) DrawFallen(pair.Key, pair.Value);
            foreach (var e in gone) stances[e].Down = -2; gone.Clear();
        }

        // ---------- The moment two blades meet ----------
        double sparkAlong; // how fast it goes down the hall, to keep up with you on the run
        void Ring(bool good, double along)
        {
            sparkOn = true; sparkAge = 0; sparkBig = good; sparkAt = clashAt; sparkAlong = along; punch = Math.Max(punch, good ? 0.2 : 0.12); Shake(good ? 0.16 : 0.08);
            for (int i = 0; i < (good ? 18 : 9); i++)
            {
                double w = 0.06 + random() * 0.07; bits.Add(new Bit { X = clashAt.X, Y = clashAt.Y, D = -clashAt.Z, W = w, H = w, L = w * 2.5, Color = good && i % 2 == 0 ? Palette.Gold : Palette.White, Part = Part.Gem, Vx = Off(9) - clashHand * 2, Vy = 1.5 + random() * 5, Vd = along * 0.8 + Off(7), Vr = Off(24), T = 0.25 + random() * 0.25 });
            }
        }

        void DrawSpark(double dt, double live)
        {
            if (!sparkOn) return; double t = sparkAge / (sparkBig ? 0.3 : 0.2); sparkAge += dt; if (t >= 1) { sparkOn = false; return; }
            sparkAt.Z -= sparkAlong * live;
            Pen.Home(); double r = (sparkBig ? 2.9 : 1.8) * (0.7 + 0.3 * t); Pen.Put(Part.Burst, sparkAt.X, sparkAt.Y, sparkAt.Z + 0.1, r, r, 1, 0, 0, sparkAt.X, sparkBig ? 0xffd24a : 0xbfe8ff, t);
            if (t < 0.4) { double g = (sparkBig ? 1.9 : 1.2) * (1 - t * 2); Pen.Put(Part.Glint, sparkAt.X, sparkAt.Y, sparkAt.Z + 0.14, g, g, 1, 0, 0, 0.5, 0xffffff, 1); }
        }

        void Bar(int color, double x, double y, double d, double h, double part)
        {
            const double w = 1.15; Pen.Put(Part.Bar, x, y, -d + 0.03, w + 0.06, h + 0.06, 1, 0, 0, 0, color, Clamp(part, 0, 1)); Pen.Box(Palette.Abyss, x, y, -d, w + 0.06, h + 0.06, 0.02); if (part > 0) Pen.Box(color, x - w * (1 - part) / 2, y, -d + 0.03, w * part, h, 0.02);
        }

        // Red blows show where they will pass, pale first and then red
        static double HeightOf(BlowKind k) => k == BlowKind.Low ? 0.28 : k == BlowKind.Cut ? 1.05 : 1.62;

        void DrawWaves(Attack a, double d)
        {
            double t = a.Left;
            for (int j = a.Index; j < a.Blows.Count; j++)
            {
                var w = a.Blows[j]; if (j > a.Index) t += w.After; if (j == a.Index && a.Parried) continue; // you have sent that one back
                if (w.Kind == BlowKind.Slam) { if (t < 1.25) { double g = Clamp(1 - t / 1.25, 0, 1); Flat(Part.Strip, a.Aim, 0.05, d + 0.9, 2.1, 3.4, Palette.Pale, 0.7); Flat(Part.Strip, a.Aim, 0.065, d + 0.9, 2.1 * g, 3.4 * g, Palette.Red); Pen.Box(Palette.Pale, a.Aim, 0.05, -(d + 0.9), 2.1, 0.03, 3.4); Pen.Box(Palette.Red, a.Aim, 0.065, -(d + 0.9), 2.1 * g, 0.03, 3.4 * g); } }
                else if (t < WaveTime) { double z = Lerp(0.75, AwayAt - 1, t / WaveTime); Pen.Put(Part.Wave, 0, HeightOf(w.Kind), -(d + z), Room * 2, 1.0, 1, 0, 0, 0, w.Kind == BlowKind.Cut ? 0xe6f4ff : 0xff2a1c, 1); if (w.Kind == BlowKind.Low) Flat(Part.Wave, 0, 0.04, d + z, Room * 2, 1.2, 0xff5a4a, 0.5); Pen.Box(w.Kind == BlowKind.Cut ? Palette.White : Palette.Red, 0, HeightOf(w.Kind), -(d + z), Room * 2, 0.34, 0.24); if (w.Kind == BlowKind.Low) Pen.Box(Palette.Pale, 0, 0.02, -(d + z), Room * 2, 0.02, 0.7); }
            }
        }

        void DrawWarning(Attack a, Blow b, double d, bool on, double go)
        {
            if (b.Kind == BlowKind.Slam) { double g = Clamp(a.Time / b.After, 0, 1); Flat(Part.Strip, a.Aim, 0.05, d + 0.4, 1.9, 3.6, Palette.Pale, 0.7); if (g > 0.01) Flat(Part.Strip, a.Aim, 0.065, d + 2.2 - 1.8 * g, 1.9, 3.6 * g, Palette.Red); Pen.Box(Palette.Pale, a.Aim, 0.05, -(d + 0.4), 1.9, 0.03, 3.6); Pen.Box(Palette.Red, a.Aim, 0.065, -(d + 2.2 - 1.8 * g), 1.9, 0.03, 3.6 * g); return; }
            double w = Room * 2 * (on ? Clamp(go * 1.5 + 0.15, 0, 1) : 1); Pen.Put(Part.Wave, on ? -Room + w / 2 : 0, HeightOf(b.Kind), -(d + 0.75), w, on ? 1.1 : 0.34, 1, 0, 0, 0, on ? 0xff2a1c : 0xff8a7c, on ? 1 : 0.55); Pen.Box(on ? Palette.Red : Palette.Pale, on ? -Room + w / 2 : 0, HeightOf(b.Kind), -(d + 0.75), w, on ? 0.3 : 0.07, 0.1);
        }

        void Ring(int color, double x, double y, double d, double r, double t) => Pen.Put(Part.Ring, x, y, -d + 0.76, r * 2.4, r * 2.4, 1, 0, 0, 0, color, t / r);

        // The beat: a ring closing on him. Flick when it meets the inner one
        void DrawBeat(Run s, Combo c, double x, double y, double d)
        {
            Ring(Palette.White, x, y, d, 0.85, 0.07); if (c.Keys != "" && c.Time < BeatTime + s.Gate.Beat) Ring(Math.Abs(c.Time - BeatTime) <= s.Gate.Beat ? Palette.Gold : 0x39c6ff, x, y, d, 0.85 + Math.Max(0, BeatTime - c.Time) * 2.6, 0.09);
            Square(Palette.White, x, y, d, 0.85, 0.07); if (c.Keys != "" && c.Time < BeatTime + s.Gate.Beat) Square(Math.Abs(c.Time - BeatTime) <= s.Gate.Beat ? Palette.Gold : Palette.Hero, x, y, d, 0.85 + Math.Max(0, BeatTime - c.Time) * 2.6, 0.09);
        }

        void Square(int color, double x, double y, double d, double r, double t)
        {
            for (int q = -1; q < 2; q += 2) { Pen.Box(color, x + q * r, y, -d + 0.75, t, r * 2 + t, 0.04); Pen.Box(color, x, y + q * r, -d + 0.75, r * 2 + t, t, 0.04); }
        }
    }
}
