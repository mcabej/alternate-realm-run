using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The floor where it will come down. It fills with red until it does.</summary>
    sealed class SlamLook : BlowLook
    {
        public override double Stays => 0.34;

        public override void Warn(Pen pen, Attack a, double d, double go)
        {
            double g = Clamp(a.Time / a.Now.After, 0, 1);
            pen.Flat(Parts.Strip, a.Aim, 0.05, d + 0.4, 1.9, 3.6, Palette.Pale, 0.7);
            if (g > 0.01)
                pen.Flat(Parts.Strip, a.Aim, 0.065, d + 2.2 - 1.8 * g, 1.9, 3.6 * g, Palette.Red);
        }

        public override void Come(Pen pen, Attack a, double d, double left)
        {
            if (left >= 1.25)
                return;
            double g = Clamp(1 - left / 1.25, 0, 1);
            pen.Flat(Parts.Strip, a.Aim, 0.05, d + 0.9, 2.1, 3.4, Palette.Pale, 0.7);
            pen.Flat(Parts.Strip, a.Aim, 0.065, d + 0.9, 2.1 * g, 3.4 * g, Palette.Red);
        }

        public override void Land(Debris debris, CameraWork camera, double x, double d, bool leapt)
        {
            camera.Shake(leapt ? 0.32 : 0.2);
            if (leapt)
                debris.Dust(x, 0, d + 1.6, 18, 4, 0, 0.2);
            else
                debris.Dust(x, 0, d + 0.7, 10, 3, 0, 0.16);
        }
    }
}
