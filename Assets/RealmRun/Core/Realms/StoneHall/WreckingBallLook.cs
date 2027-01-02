using System;

namespace RealmRun
{
    /// <summary>The ball, its chain and the beam it hangs from.</summary>
    sealed class WreckingBallLook : ItemLook<WreckingBall>
    {
        protected override void Draw(Look look, Pen pen, Run s, WreckingBall b)
        {
            pen.Home();
            pen.Put(TrapParts.Gantry, 0, WreckingBall.Hook, -b.D);
            // the chain would go right through the camera
            if (b.D < s.You.D - 3)
                return;
            look.Flat(Parts.Shade, b.X, 0.05, b.D, WreckingBall.Radius * 2 + 1.4, 3.4, 0); // its shadow
            pen.At(0, WreckingBall.Hook, b.D, 0, 0, b.Angle);
            double length = WreckingBall.Chain - WreckingBall.Radius;
            int n = (int)Math.Round(length);
            for (int k = 0; k < n; k++)
                pen.Put(TrapParts.ChainLinks, 0, -k * length / n, 0, 1, length / n);
            pen.Put(TrapParts.Ball, 0, -WreckingBall.Chain, 0);
        }
    }
}
