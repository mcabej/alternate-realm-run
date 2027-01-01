using System;

namespace RealmRun
{
    /// <summary>The saw, and the rail it runs on.</summary>
    sealed class SawLook : ItemLook<Saw>
    {
        protected override void Draw(Look look, Pen pen, Run s, Saw saw)
        {
            pen.Home();
            double rail = saw.Swing * 2 + 0.5;
            int n = Math.Max(1, (int)Math.Round(rail));
            for (int k = 0; k < n; k++)
                pen.Put(Part.Track, saw.Middle - rail / 2 + (k + 0.5) * rail / n, saw.Y, -saw.D, rail / n);
            if (saw.Y == 0)
                pen.Box(Palette.ManDark, saw.Middle, 0.02, -saw.D, rail, 0.05, 0.16);
            pen.At(saw.X, saw.Y + 0.55, saw.D, 0, 0, s.Time * 9);
            pen.Put(Part.Saw, 0, 0, 0);
            pen.Disc(Palette.Red, 0, 0, 0, 1.6, 1.6, 0.1);
            for (int k = 0; k < 3; k++)
                pen.Box(Palette.Red, 0, 0, 0, 1.3, 1.3, 0.09, 0, 0, k * 0.52);
            pen.Disc(Palette.ManDark, 0, 0, 0, 0.6, 0.6, 0.2);
        }
    }
}
