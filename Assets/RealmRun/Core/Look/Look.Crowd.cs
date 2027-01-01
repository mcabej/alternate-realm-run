using System;

namespace RealmRun
{
    /// <summary>How those met on the run hold themselves.</summary>
    public sealed partial class Look
    {
        // ---------- How those met on the run hold themselves. The base is where they stand ----------
        Figure Stand(object who, Role role, double floor)
        {
            var f = Enter(who, role, Pen.Base);
            f.Floor = floor;
            f.Planted = true;
            return f;
        }

        static void Hold(Figure f, Vec hand, Vec aim, Vec edge, double weight = 1)
        {
            Hold(f, false, hand, aim, weight);
            f.EdgeRight = Turned(f.Body, edge);
        }

        static void Hold(Figure f, bool left, Vec hand, Vec aim, double weight = 1) // takes one hand out of the clip. All in his own space: +X is his left
        {
            var m = f.Body;
            hand = m.Apply(hand.X, hand.Y, hand.Z);
            if (aim.X != 0 || aim.Y != 0 || aim.Z != 0)
                aim = Turned(m, aim);
            if (left)
            {
                f.HandLeft = hand;
                f.AimLeft = aim;
                f.HoldLeft = weight;
            }
            else
            {
                f.HandRight = hand;
                f.AimRight = aim;
                f.HoldRight = weight;
            }
        }

        void Crawler(Run s, Item i) // climbs the wall and turns to look at you, and scrambles once he has seen you
        {
            int side = Math.Sign(i.X);
            Pen.At(ToWall(i.X) - side * 0.5, i.Y - 0.75, i.D, 0, side * 1.25);
            var f = Enter(i, Role.Climber, Pen.Base);
            Loop(f, Clip.Climb, s.Time * (Tuning.Lively && i.Alert ? 2 : 1.2) + i.Nerve * 9, 0.2);
            f.Bow = -0.7;
            f.Nod = -0.5; // he is made with a hunch, and the clip bends him once more
        }

        void Lancer(Run s, Item i) // the lance points where he will run, whatever the rest of him does
        {
            bool runs = i.Charge == 2;
            double beat = s.Time * 2;
            var f = Stand(i, Role.Lancer, i.Y);
            f.Planted = !runs;
            f.Right = Part.Lance;
            f.Gaze = 0.6;
            f.Bow = i.Charge == 1 ? 0.2 : 0;
            if (i.Charge > 0)
                f.Heat = runs ? 1 : 0.6;
            if (runs)
                Loop(f, Clip.PoleRun, beat * 0.792, 0.12);
            else
                Loop(f, Clip.ReadyPole, s.Time + i.D, 0.2);
            double b = runs ? Math.Cos(beat * Math.PI * 4) * 0.03 : 0;
            Hold(f, false, new Vec(-0.36, 1.0 + b, -0.1), new Vec(0, 0, 1));
            Hold(f, true, new Vec(-0.2, 1.02 + b, 0.42), default);
        }
    }
}
