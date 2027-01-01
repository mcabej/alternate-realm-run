using System;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Where each of them wants to stand.</summary>
    sealed class Footwork
    {
        readonly Fight fight;
        readonly Runner you;

        public Footwork(Fight fight, Runner you)
        {
            this.fight = fight;
            this.you = you;
        }

        public void Step(Foe e, double dt)
        {
            double deep = 1.75 + (FightTuning.Of(e.Kind).Size - 1);
            bool attacks = fight.Attack != null && fight.Attack.Foe == e;
            if (fight.Far && e.Kind == FoeKind.King)
                Away(e, deep, dt);
            else if (fight.Front == e && e.Big)
                Press(e, deep, attacks, dt);
            else
                TakeTurns(e, deep, attacks, dt);
        }

        // Away down the hall, then back through the air onto the spot you stood on
        void Away(Foe e, double deep, double dt)
        {
            var a = fight.Attack;
            if (a != null && a.Now.Kind == BlowKind.Slam && a.Left < LeapTime)
            {
                double p = Clamp(1 - a.Left / LeapTime, 0, 1);
                e.X = Lerp(e.X, a.Aim, p);
                e.Z = Lerp(AwayAt, deep + 0.2, p);
                e.Y = Math.Sin(p * Math.PI) * 3.2;
                return;
            }
            e.X = Toward(e.X, Clamp(you.X, -1.6, 1.6), 3 * dt);
            e.Z = Toward(e.Z, AwayAt, 13 * dt);
            e.Y = e.Z < AwayAt - 0.05 ? Math.Sin(Clamp((e.Z - 2) / (AwayAt - 2), 0, 1) * Math.PI) * 1.3 : 0;
        }

        // Always on you: thrown off by a combo he comes running back in, and between attacks he prowls
        void Press(Foe e, double deep, bool attacks, double dt)
        {
            e.Y = 0;
            if (e.Thrown > 0)
                e.Z = Lerp(e.Z, 5.2, 1 - Math.Exp(-13 * dt));
            else if (attacks)
            {
                e.X = Toward(e.X, Clamp(you.X, -2.6, 2.6), 7.5 * dt);
                e.Z = Lerp(e.Z, deep, 1 - Math.Exp(-7 * dt));
            }
            else if (e.Open > 0)
                e.Z = Lerp(e.Z, Math.Min(e.Z, 2.6), 1 - Math.Exp(-3.5 * dt));
            else
            {
                e.X = Toward(e.X, Clamp(you.X * 0.8 + Math.Sin(fight.Time * 2.1) * 1.3, -2.3, 2.3), 4.5 * dt);
                e.Z = Lerp(e.Z, fight.Attack != null ? 3.5 : 2.7 + Math.Cos(fight.Time * 2.7) * 0.4, 1 - Math.Exp(-5 * dt));
            }
        }

        // One in front of you, the others waiting at the sides
        void TakeTurns(Foe e, double deep, bool attacks, double dt)
        {
            bool front = fight.Front == e;
            double x,
                z,
                fast = 2.6;
            if (attacks)
            {
                x = front ? Clamp(you.X, -2.6, 2.6) : Clamp(you.X + e.Side * 1.15, -3, 3);
                z = front ? deep : deep - 0.15;
                fast = 6.5;
            }
            else if (e.Open > 0)
            {
                x = e.X;
                z = Math.Min(e.Z, 2.6);
            }
            else if (front)
            {
                x = Clamp(you.X * 0.8, -2, 2);
                z = fight.Attack != null ? 3.5 : 2.8;
                fast = 3.4;
            }
            else
            {
                x = e.Side * (2.45 + Math.Sin(fight.Time * 0.9 + e.Side) * 0.3);
                z = 4.7 + Math.Cos(fight.Time * 0.7 + e.Side) * 0.25;
            }
            e.X = Toward(e.X, x, fast * dt);
            e.Z = Lerp(e.Z, z, 1 - Math.Exp(-(attacks ? 5 : 3.5) * dt));
            e.Y = 0;
        }

        static double Toward(double v, double to, double by) => v + Clamp(to - v, -by, by);
    }
}
