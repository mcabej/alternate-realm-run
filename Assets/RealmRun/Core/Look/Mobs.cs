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

        // One of the crowd on the run, on his own two feet. The rules are in Rules/Mobs.cs
        void DrawMob(Run s, Item i)
        {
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
            }
            Pen.Home(); Pen.Disc(Palette.Shade, i.X, i.Y + 0.02, -i.D, shield ? 1.3 : 0.95, shield ? 1.3 : 0.95, 0.02, Quarter);
            double face = i.Alert ? Math.Atan2(s.X - i.X, Math.Max(-3, away)) : 0, run = Clamp(-vd * 0.06, 0, 0.4), coil = i.Mood == Mood.Dodge && i.Alert && !i.Sprung ? Clamp(1.2 - away / Math.Max(8, s.Speed), 0, 0.4) : 0;
            double swung = i.Swung > 0 ? Math.Pow(i.Swung, 1.6) : 0;
            AtHip(i.X, y, i.D, run + swung * 0.3, face, -o.Sway, 0.8 - i.Raise * 0.05 - coil * 0.6 + breath * 0.012);
            Legs(Palette.ManDark, o, Math.Sin(face), Math.Cos(face));
            Pen.Box(Palette.Man, 0, 1.12, 0, 0.62, 0.7, 0.36); Pen.Box(Palette.ManDark, 0, 1.65, 0.02, 0.32, 0.34, 0.32);
            if (shield) { Pen.Box(Palette.Red, 0, 0.92, 0.42, 1.44, 1.42, 0.08); Pen.Box(Palette.Plate, 0, 0.92, 0.47, 1.18, 1.16, 0.08); }

            var up = Aim.Mix(lowered, strike ? overhead : i.Mood == Mood.Dodge ? braced : raised, i.Raise); var pose = i.Swung > 0 ? Aim.Mix(up, swungDown, swung) : up;
            Rod(red ? Palette.Red : Palette.White, Rod(Palette.Man, new Vec(-0.41, 1.38, 0), pose, 0.52, 0.17, 0.2), pose, strike ? 1.25 : 0.9, strike ? 0.16 : 0.09, 0.07);
            if (!shield) Rod(Palette.Man, new Vec(0.41, 1.38, 0), strike ? new Aim(pose.Pitch, -pose.Yaw - 0.5) : new Aim(Lerp(2.6, 1.7, i.Raise), -0.5), 0.58, 0.17, 0.2);
        }
    }
}
