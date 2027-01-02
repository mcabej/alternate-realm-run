using System;

namespace RealmRun
{
    /// <summary>The line he will charge down, and him.</summary>
    sealed class LancerLook : ItemLook<Lancer>
    {
        const double Far = 18; // metres of his way that show

        protected override void Draw(Look look, Pen pen, Run s, Lancer man)
        {
            if (man.Charge > 0)
            {
                pen.Home();
                var way = Swath.Floor(man.Aim, man.Y, man.D - Far, 1.5, Far);
                Eclipse.Lift(look, way, man.Charge == 1 ? 0.35 + man.Aimed : 1, s.Time);
                Eclipse.DrawAlong(look, Swath.Floor(man.Aim, man.Y + 0.9, man.D - Far, 1.3, Far), new Vec(0, 0.2, -6), 40, s.Time, 1);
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
                f.Eclipsed = runs ? 1 : 0.6;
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
