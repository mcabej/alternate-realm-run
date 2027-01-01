using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The floor where it will come down. It fills with red until it does.</summary>
    sealed class SlamLook : BlowLook
    {
        public override double Stays => 0.34;

        public override void Warn(Look look, Attack a, double d, double go)
        {
            double g = Clamp(a.Time / a.Now.After, 0, 1);
            look.Flat(Parts.Strip, a.Aim, 0.05, d + 0.4, 1.9, 3.6, Palette.Pale, 0.7);
            if (g > 0.01)
                look.Flat(Parts.Strip, a.Aim, 0.065, d + 2.2 - 1.8 * g, 1.9, 3.6 * g, Palette.Red);
        }

        public override void Come(Look look, Attack a, double d, double left)
        {
            if (left >= 1.25)
                return;
            double g = Clamp(1 - left / 1.25, 0, 1);
            look.Flat(Parts.Strip, a.Aim, 0.05, d + 0.9, 2.1, 3.4, Palette.Pale, 0.7);
            look.Flat(Parts.Strip, a.Aim, 0.065, d + 0.9, 2.1 * g, 3.4 * g, Palette.Red);
        }

        public override void Land(Look look, Run s, bool leapt)
        {
            var f = s.Fight;
            if (leapt)
            {
                look.Shake(0.32);
                look.Dust(f?.Attack?.Aim ?? f?.Front?.X ?? 0, 0, s.You.D + 1.6, 18, 4, 0, 0.2);
                return;
            }
            look.Shake(0.2);
            if (f?.Front != null)
                look.Dust(f.Front.X, 0, s.You.D + 0.7, 10, 3, 0, 0.16);
        }
    }
}
