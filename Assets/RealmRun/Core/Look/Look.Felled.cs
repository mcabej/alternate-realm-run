using System;
using static RealmRun.FightTuning;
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
            o.Drift = e.Kind == FoeKind.King ? 1 : 4.5;
        }

        // Knocked flat on his back, then he crumbles into light. The king goes down slowly
        void DrawFallen(Foe e, Fighter o)
        {
            bool king = e.Kind == FoeKind.King;
            double k = Of(e.Kind).Size,
                dt = tick,
                t = o.Down += dt,
                lands = king ? 1.5 : 0.42,
                stays = king ? 1.9 : 0.75,
                fades = king ? 1.3 : 0.6;
            o.D += o.Drift * dt;
            o.Drift *= Math.Exp(-5 * dt);
            if (t > stays + fades)
            {
                gone.Add(e);
                return;
            }
            if (o.Moves.Act != Act.None)
            {
                o.Moves.Start(Act.None);
                o.After = 0;
            }
            if (t >= lands && o.After >= 0)
            {
                o.After = -1;
                Dust(o.X, 0, o.D + 0.6 * k, king ? 26 : 9, king ? 4 : 2.5, 1, king ? 0.22 : 0.14);
                if (king)
                    Shake(0.25);
            }
            Pen.At(o.X, 0, o.D, 0, o.Face, 0, k);
            var who = Enter(e, roles[(int)e.Kind], Pen.Base, k);
            Carried(who, e.Kind);
            who.Cue = o.Moves.Cue;
            who.Floor = 0;
            if (king)
                Play(who, Clip.Crumple, t, 0.25);
            else
                Play(who, Clip.Fall, 0.1 + t * 1.25, 0.08);
            who.Gone = Clamp((t - stays) / fades, 0, 1);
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
