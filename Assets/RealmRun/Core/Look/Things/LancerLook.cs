using System;

namespace RealmRun
{
    /// <summary>The line he will charge down, and him.</summary>
    sealed class LancerLook : ItemLook<Lancer>
    {
        protected override void Draw(Look look, Pen pen, Run s, Lancer man)
        {
            if (man.Charge > 0)
            {
                pen.Home();
                double from = Math.Max(s.You.D - 1, 0),
                    len = man.D - from;
                if (len > 0)
                {
                    int color = man.Charge == 1 && s.Time * 12 % 2 < 1 ? Palette.Pale : Palette.Red;
                    look.Flat(Parts.Strip, man.Aim, 0.05, from + len / 2, 1.5, len, color, 0.8);
                }
            }
            pen.At(man.X, man.Y, man.D);

            // the lance points where he will run, whatever the rest of him does
            bool runs = man.Charge == 2;
            double beat = s.Time * 2;
            var f = look.Stand(man, Roles.Lancer, man.Y);
            f.Planted = !runs;
            f.Right = Parts.Lance;
            f.Gaze = 0.6;
            f.Bow = man.Charge == 1 ? 0.2 : 0;
            if (man.Charge > 0)
                f.Heat = runs ? 1 : 0.6;
            if (runs)
                f.Loop(Clips.PoleRun, beat * 0.792, 0.12);
            else
                f.Loop(Clips.ReadyPole, s.Time + man.D, 0.2);
            double b = runs ? Math.Cos(beat * Math.PI * 4) * 0.03 : 0;
            Look.Hold(f, false, new Vec(-0.36, 1.0 + b, -0.1), new Vec(0, 0, 1));
            Look.Hold(f, true, new Vec(-0.2, 1.02 + b, 0.42), default);
        }
    }
}
