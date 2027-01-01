using System;

namespace RealmRun
{
    /// <summary>The saw, and the rail it runs on.</summary>
    sealed class StoneSawLook : ItemLook<Saw>
    {
        protected override void Draw(Look look, Pen pen, Run s, Saw saw)
        {
            pen.Home();
            double rail = saw.Swing * 2 + 0.5;
            int n = Math.Max(1, (int)Math.Round(rail));
            for (int k = 0; k < n; k++)
                pen.Put(StoneParts.Track, saw.Middle - rail / 2 + (k + 0.5) * rail / n, saw.Y, -saw.D, rail / n);
            pen.At(saw.X, saw.Y + 0.55, saw.D, 0, 0, s.Time * 9);
            pen.Put(StoneParts.Saw, 0, 0, 0);
        }
    }
}
