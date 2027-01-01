using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>How somebody beaten in a fight falls.</summary>
    public sealed partial class Look
    {
        // ---------- Falling ----------
        void Fall(Foe e, Fighter o, double D)
        {
            o.Down = 0;
            o.X = e.X;
            o.D = D + o.Shove - o.Step;
            o.Drift = e.Body.Downfall.Drift;
            o.Drop = new Drop(e.Flies > 0 ? e.Y : 0); // one that walks is down at once, in the middle of a leap as well
        }

        void DrawFallen(Course course, Foe e, Fighter o)
        {
            var fall = e.Body.Downfall;
            double k = e.Size,
                dt = tick,
                t = o.Down += dt;
            o.D += o.Drift * dt;
            o.Drift *= Math.Exp(-5 * dt);
            o.Drop.Step(new[] { course.FloorAt(o.X, o.D) }, dt);
            if (!o.Drop.Over)
                o.Falling += dt;
            double lain = t - o.Falling;
            if (lain > fall.Stays + fall.Fades)
            {
                gone.Add(e);
                return;
            }
            if (o.Moves.Act != Act.None)
            {
                o.Moves.Start(Act.None);
                o.After = 0;
            }
            if (o.Drop.Over && lain >= fall.Lands && o.After >= 0)
            {
                o.After = -1;
                Dust(o.X, o.Drop.Height, o.D + 0.6 * k, fall.Heavy ? 26 : 9, fall.Heavy ? 4 : 2.5, 1, fall.Heavy ? 0.22 : 0.14);
                if (fall.Heavy)
                    Shake(0.25);
            }
            Pen.At(o.X, o.Drop.Height, o.D, 0, o.Face, 0, k);
            var who = Enter(e, e.Body.Role, Pen.Base, k);
            e.Body.Arm(who);
            who.Cue = o.Moves.Cue;
            who.Floor = o.Drop.Floor;
            who.Aloft = !o.Drop.Over;
            who.Beaten = true;
            who.Play(fall.Clip, fall.From + t * fall.Pace, fall.Ease);
            who.Gone = Clamp((lain - fall.Stays) / fall.Fades, 0, 1);
        }

        void DrawTheFallen(Course course)
        {
            foreach (var pair in stances)
                if (pair.Key.Dead && pair.Value.Down >= 0)
                    DrawFallen(course, pair.Key, pair.Value);
            foreach (var e in gone)
                stances[e].Down = -2;
            gone.Clear();
        }
    }
}
