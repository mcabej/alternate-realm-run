using System;

namespace RealmRun
{
    /// <summary>A wheel of brambles, and the rut it has worn.</summary>
    sealed class ForestSawLook : ItemLook<Saw>
    {
        const double Round = 0.62; // from its middle to the ground

        protected override void Draw(Cast cast, Pen pen, Run s, Saw saw)
        {
            pen.Home();
            double rut = saw.Swing * 2 + 0.5;
            int n = Math.Max(1, (int)Math.Round(rut));
            for (int k = 0; k < n; k++)
                pen.Put(ForestParts.Rut, saw.Middle - rut / 2 + (k + 0.5) * rut / n, saw.Y, -saw.D, rut / n);
            pen.At(saw.X, saw.Y + Round, saw.D, 0, 0, -(saw.X - saw.Middle) / Round);
            pen.Put(ForestParts.Bramble, 0, 0, 0);
        }
    }
}
