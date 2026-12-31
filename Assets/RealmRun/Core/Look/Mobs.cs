using System;
using System.Collections.Generic;
using static RealmRun.Maths;
using static RealmRun.Tuning;

namespace RealmRun
{
    public sealed partial class Look
    {
        readonly Dictionary<Item, Stance> crowd = new Dictionary<Item, Stance>();
        static readonly Aim lowered = new Aim(2.3, 0.4), raised = new Aim(0.5, 0.5), swungDown = new Aim(2.1, -0.4), overhead = new Aim(-0.5, 0), braced = new Aim(0.9, 0.9);

        // One of the crowd on the run, on his own two feet: the figure you see, and the grey boxes it is measured by. The rules are in Rules/Mobs.cs
        void DrawMob(Run s, Item i)
        {
            if (i.Mood == Mood.Duel || i.Mood == Mood.Block) { DrawDuel(s, i); return; }
            bool strike = i.Mood == Mood.Strike, shield = i.Kind == ItemKind.Shield, red = strike && i.Alert; double away = i.D - s.D, breath = Math.Sin(s.Time * 3 + i.Nerve * 9);
            double leap = i.Leap > 0 ? Math.Sin(i.Leap / SpringTime * Math.PI) : 0, y = i.Y + leap * (i.Mood == Mood.Dodge ? 0.35 : 0.6);
            if (!crowd.TryGetValue(i, out var o)) crowd[i] = o = new Stance(i.X, i.D);
            double vx = tick > 0 ? (i.X - o.X) / tick : 0, vd = tick > 0 ? (i.D - o.D) / tick : 0; Footwork(o, i.X, i.D, y, tick, 1, shield ? 0.28 : 0.2);
            if (leap > 0.05) foreach (var t in o.Feet) { t.X = i.X + t.Q * 0.2; t.D = i.D + 0.2 + t.Q * 0.25; t.Y = y + (t.Q > 0 ? 0.4 : 0.1); t.T = 1; }
            o.Sway = Ease(o.Sway, Clamp(vx * 0.07, -0.45, 0.45), 14, tick);

            if (red) // where his swing will land. It fills as you get there
            {
                Pen.Home(); double part = Clamp(1 - away / (Math.Max(8, s.Speed) * 1.3), 0, 1), len = StrikeLong; double mid = i.D - 0.3 - len / 2;
                Pen.Box(Palette.Pale, i.X, i.Y + 0.03, -mid, StrikeWide * 2, 0.03, len); if (part > 0) Pen.Box(Palette.Red, i.X, i.Y + 0.045, -(i.D - 0.3 - len * part / 2), StrikeWide * 2, 0.03, len * part);
                Flat(Part.Strip, i.X, i.Y + 0.05, mid, StrikeWide * 2, len, Palette.Pale, 0.7); if (part > 0.02) Flat(Part.Strip, i.X, i.Y + 0.065, i.D - 0.3 - len * part / 2, StrikeWide * 2, len * part, Palette.Red);
            }
            Pen.Home(); Pen.Disc(Palette.Shade, i.X, i.Y + 0.02, -i.D, shield ? 1.3 : 0.95, shield ? 1.3 : 0.95, 0.02, Quarter);
            double face = i.Alert ? Math.Atan2(s.X - i.X, Math.Max(-3, away)) : 0, run = Clamp(-vd * 0.06, 0, 0.4), coil = i.Mood == Mood.Dodge && i.Alert && !i.Sprung ? Clamp(1.2 - away / Math.Max(8, s.Speed), 0, 0.4) : 0;
            double swung = i.Swung > 0 ? Math.Pow(i.Swung, 1.6) : 0;
            AtHip(i.X, y, i.D, run + swung * 0.3, face, -o.Sway, 0.8 - i.Raise * 0.05 - coil * 0.6 + breath * 0.012);
            var who = Enter(i, shield ? Role.Shieldman : Role.Grunt, Pen.Base); who.Face = new Vec(Math.Sin(face), 0, Math.Cos(face)); who.Floor = i.Y; who.FootLeft = new Vec(o.Feet[1].X, o.Feet[1].Y, -o.Feet[1].D); who.FootRight = new Vec(o.Feet[0].X, o.Feet[0].Y, -o.Feet[0].D);
            Legs(Palette.ManDark, o, Math.Sin(face), Math.Cos(face));
            Pen.Box(Palette.Man, 0, 1.12, 0, 0.62, 0.7, 0.36); Pen.Box(Palette.ManDark, 0, 1.65, 0.02, 0.32, 0.34, 0.32);
            if (shield) { Pen.Box(Palette.Red, 0, 0.92, 0.42, 1.44, 1.42, 0.08); Pen.Box(Palette.Plate, 0, 0.92, 0.47, 1.18, 1.16, 0.08); Pen.Put(Part.Shield, 0, 0.92, 0.46); }

            var up = Aim.Mix(lowered, strike ? overhead : i.Mood == Mood.Dodge ? braced : raised, i.Raise); var pose = i.Swung > 0 ? Aim.Mix(up, swungDown, swung) : up;
            var way = Dir(pose); double reach = 0.42 + 0.14 * swung; Hold(who, false, new Vec(-0.24, 1.40, 0) + way * reach, way, Part.Cleaver); if (strike) who.Long = 1.3; if (red) who.Heat = 0.45 + 0.55 * i.Raise;
            who.Twist = 0.25 * i.Raise - 0.75 * swung; who.Bow = 0.08 + run * 0.4 + swung * 0.35 - (strike ? i.Raise * (1 - swung) * 0.15 : 0);
            if (shield) Hold(who, true, new Vec(0.18, 1.05, 0.34), default, Part.None); // behind his shield
            else if (strike) Hold(who, true, new Vec(-0.10, 1.38, 0.06) + way * (reach - 0.06), default, Part.None); // both hands on it
            else Hold(who, true, new Vec(0.24, 1.40, 0) + Dir(new Aim(Lerp(2.6, 1.7, i.Raise), 0.3)) * 0.46, default, Part.None);
            Rod(red ? Palette.Red : Palette.White, Rod(Palette.Man, new Vec(-0.41, 1.38, 0), pose, 0.52, 0.17, 0.2), pose, strike ? 1.25 : 0.9, strike ? 0.16 : 0.09, 0.07);
            if (!shield) Rod(Palette.Man, new Vec(0.41, 1.38, 0), strike ? new Aim(pose.Pitch, -pose.Yaw - 0.5) : new Aim(Lerp(2.6, 1.7, i.Raise), -0.5), 0.58, 0.17, 0.2);
        }

        static readonly Aim ready = new Aim(1.0, 0.75), woundUp = new Aim(-0.7, 0.85), cutDown = new Aim(2.05, -0.7), flung = new Aim(-0.8, 1.5), crossed = new Aim(0.75, 1.15), wideOpen = new Aim(1.3, -1.7), closing = new Aim(1.75, 1.0);

        // A real fighter on the run, drawn as the ones you meet in the group fights. The rules are in Rules/Duels.cs
        void DrawDuel(Run s, Item i)
        {
            bool twin = i.Mood == Mood.Block, coming = i.Coming; double k = twin ? 1.02 : 1.08, away = i.D - s.D, lead = s.Gate.Lead, left = coming ? Math.Max(0, i.Due) : 9, breath = Math.Sin(s.Time * 3 + i.Nerve * 9), u = coming ? 1 - left / i.Span : 0;
            double go = coming && left < lead ? Math.Pow(1 - left / lead, 2.2) : i.Past ? 1 : 0, wind = coming ? Clamp((0.95 - left) / Math.Max(0.1, (0.95 - lead) * 0.75), 0, 1) : i.Past ? 1 : 0, reel = i.Beaten > 0 ? 1 - i.Beaten / Riposte * 0.5 : 0, thrown = coming && i.Bounced ? Clamp(1 - u * 2.4, 0, 1) : 0;
            double leap = coming ? Math.Sin(Clamp(left / 0.42, 0, 1) * Math.PI) * 0.55 + thrown * u * 2.2 : 0, y = i.Y + leap;
            if (!crowd.TryGetValue(i, out var o)) crowd[i] = o = new Stance(i.X, i.D);
            double vx = tick > 0 ? (i.X - o.X) / tick : 0; Footwork(o, i.X, i.D, y, tick, k, 0.26);
            if (thrown > 0 || reel > 0 || leap > 0.08) // skidding back with his heels dug in, or in the air
            {
                bool skid = thrown > 0 || reel > 0; foreach (var t in o.Feet) { t.X = i.X + t.Q * (skid ? 0.34 : 0.2) * k; t.D = i.D - (skid ? 0.35 : -0.2) + t.Q * 0.22; t.Y = y + (skid ? 0 : t.Q > 0 ? 0.36 : 0.08); t.T = 1; }
                if (thrown > 0 && random() < 0.5) Dust(i.X, i.Y, i.D - 0.3, 1, 2, s.Speed * 0.6, 0.16);
            }
            o.Sway = Ease(o.Sway, Clamp(vx * 0.05, -0.4, 0.4), 14, tick);
            Pen.Home(); Pen.Disc(Palette.Shade, i.X, i.Y + 0.02, -i.D, k, k, 0.02, Quarter); double face = i.Alert ? Clamp(Math.Atan2(s.X - i.X, Math.Max(1, away)), -0.7, 0.7) : 0;
            AtHip(i.X, y, i.D, go * 0.36 - thrown * 0.35 - reel * 0.5 + (coming && thrown == 0 ? 0.12 : 0), face, -o.Sway, 0.8 - wind * (1 - go) * 0.14 - thrown * 0.12 + breath * 0.012, k);
            var who = Enter(i, twin ? Role.Twin : Role.Blade, Pen.Base, k); who.Face = new Vec(Math.Sin(face), 0, Math.Cos(face)); who.Floor = i.Y; who.FootLeft = new Vec(o.Feet[1].X, o.Feet[1].Y, -o.Feet[1].D); who.FootRight = new Vec(o.Feet[0].X, o.Feet[0].Y, -o.Feet[0].D);
            Legs(Palette.ManDark, o, Math.Sin(face), Math.Cos(face), k); Pen.Box(Palette.Man, 0, 1.12, 0, 0.62, 0.7, 0.38); Pen.Box(Palette.ManDark, 0, 1.65, 0.03, 0.33, 0.34, 0.33);

            var blade = twin ? Part.TwinBlade : Part.Saber; var rest = twin ? crossed : ready; // the twin waits behind two crossed blades, which is how you know he will catch your cut
            var pose = reel > 0 ? Aim.Mix(cutDown, flung, reel) : thrown > 0 ? Aim.Mix(rest, wideOpen, thrown * 0.8) : go > 0 ? Aim.Mix(twin ? wideOpen : woundUp, twin ? closing : cutDown, go) : Aim.Mix(rest, twin ? wideOpen : woundUp, wind);
            var way = Dir(pose); double reach = 0.42 + 0.16 * go; var hand = new Vec(-0.24, 1.40, 0) + way * reach; Hold(who, false, hand, way, blade);
            if (twin) { var other = Dir(new Aim(pose.Pitch, -pose.Yaw)); Hold(who, true, new Vec(0.24, 1.40, 0) + other * reach, other, blade); Rod(Palette.White, Rod(Palette.Man, new Vec(0.41, 1.38, 0), new Aim(pose.Pitch, -pose.Yaw), 0.55, 0.18, 0.2), new Aim(pose.Pitch, -pose.Yaw), 0.85, 0.1, 0.07); }
            else { Hold(who, true, new Vec(0.24, 1.40, 0) + Dir(new Aim(reel > 0 ? 1.2 : 2, reel > 0 ? 1.4 : 0.3)) * 0.46, default, Part.None); Rod(Palette.Man, new Vec(0.41, 1.38, 0), new Aim(2, -0.5), 0.6, 0.18, 0.2); }
            Rod(Palette.White, Rod(Palette.Man, new Vec(-0.41, 1.38, 0), pose, 0.55, 0.18, 0.2), pose, twin ? 0.85 : 1.2, 0.1, 0.07);
            who.Twist = twin ? 0 : Clamp(-pose.Yaw * 0.32, -0.6, 0.6); who.Bow = 0.06 + go * 0.25 - reel * 0.5 - thrown * 0.3;
            if (!coming) return;

            // The mark says his blow is yours to answer. The flash says now, nearly
            var tip = Pen.Base.Apply(hand.X + way.X * 0.9, hand.Y + way.Y * 0.9, hand.Z + way.Z * 0.9); Pen.Home(); double pop = 0.8 + 0.5 * Clamp(1 - u * 6, 0, 1);
            if (left > 0.02) Pen.Put(Part.Alert, i.X, y + 2.45 * k, -i.D, pop, pop, 1, 0, 0, 0, 0xffffff, 1);
            double flash = left < lead + 0.03 ? Clamp((left - lead + 0.13) / 0.16, 0, 1) : 0; if (flash > 0) Pen.Put(Part.Glint, tip.X, tip.Y, tip.Z + 0.15, 1.2 + flash, 1.2 + flash, 1, 0, 0, 0, 0xffffff, 1);
        }
    }
}
