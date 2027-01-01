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
        }

        void DrawFallen(Foe e, Fighter o)
        {
            var fall = e.Body.Downfall;
            double k = e.Size,
                dt = tick,
                t = o.Down += dt;
            o.D += o.Drift * dt;
            o.Drift *= Math.Exp(-5 * dt);
            if (t > fall.Stays + fall.Fades)
            {
                gone.Add(e);
                return;
            }
            if (o.Moves.Act != Act.None)
            {
                o.Moves.Start(Act.None);
                o.After = 0;
            }
            if (t >= fall.Lands && o.After >= 0)
            {
                o.After = -1;
                Dust(o.X, 0, o.D + 0.6 * k, fall.Heavy ? 26 : 9, fall.Heavy ? 4 : 2.5, 1, fall.Heavy ? 0.22 : 0.14);
                if (fall.Heavy)
                    Shake(0.25);
            }
            Pen.At(o.X, 0, o.D, 0, o.Face, 0, k);
            var who = Enter(e, e.Body.Role, Pen.Base, k);
            e.Body.Arm(who);
            who.Cue = o.Moves.Cue;
            who.Floor = 0;
            who.Beaten = true;
            who.Play(fall.Clip, fall.From + t * fall.Pace, fall.Ease);
            who.Gone = Clamp((t - fall.Stays) / fall.Fades, 0, 1);
        }

        void DrawTheFallen()
        {
            foreach (var pair in stances)
                if (pair.Key.Dead && pair.Value.Down >= 0)
                    DrawFallen(pair.Key, pair.Value);
            foreach (var e in gone)
                stances[e].Down = -2;
            gone.Clear();
        }
    }
}
