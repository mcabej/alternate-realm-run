using System;
using static RealmRun.FightTuning;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>The ways they move in a fight.</summary>
    static class Footwork
    {
        const double goes = 13, // metres a second on his way off down the hall
            gathers = 0.06; // seconds he needs to get ready for the next leap once he is there

        /// <summary>Seconds from one leap landing to the next starting: he has to get all the way back first, and he only sets off when it is too late to parry.</summary>
        public static double Between(Foe e) => LateBy + (AwayAt - Landed(e)) / goes + gathers;

        /// <summary>Away down the hall, then back through the air onto the spot you stood on.</summary>
        public static void LeapIn(Foe e, Fight fight, Runner you, double dt)
        {
            var a = fight.Attack;
            if (a != null && a.Now.Leaps && a.Left < LeapTime)
            {
                double p = Clamp(1 - a.Left / LeapTime, 0, 1);
                e.X = Lerp(e.X, a.Aim, p);
                e.Z = Lerp(AwayAt, Landed(e), p);
                e.Y = e.Flies + Math.Sin(p * Math.PI) * 3.2;
                return;
            }
            e.X = Toward(e.X, Clamp(you.X, -1.6, 1.6), 3 * dt);
            e.Z = Toward(e.Z, AwayAt, goes * dt);
            e.Y = e.Flies + (e.Z < AwayAt - 0.05 ? Math.Sin(Clamp((e.Z - 2) / (AwayAt - 2), 0, 1) * Math.PI) * 1.3 : 0);
        }

        /// <summary>Always on you. Thrown off by a combo he comes running back in, and between attacks he prowls.</summary>
        public static void Press(Foe e, Fight fight, Runner you, double dt)
        {
            bool attacks = Attacks(e, fight);
            e.Y = e.Flies;
            if (e.Thrown > 0)
                e.Z = Lerp(e.Z, 5.2, 1 - Math.Exp(-13 * dt));
            else if (attacks)
            {
                e.X = Toward(e.X, Clamp(you.X, -2.6, 2.6), 7.5 * dt);
                e.Z = Lerp(e.Z, Deep(e), 1 - Math.Exp(-7 * dt));
            }
            else if (e.Open > 0)
                e.Z = Lerp(e.Z, Math.Min(e.Z, 2.6), 1 - Math.Exp(-3.5 * dt));
            else
            {
                e.X = Toward(e.X, Clamp(you.X * 0.8 + Math.Sin(fight.Time * 2.1) * 1.3, -2.3, 2.3), 4.5 * dt);
                e.Z = Lerp(e.Z, fight.Attack != null ? 3.5 : 2.7 + Math.Cos(fight.Time * 2.7) * 0.4, 1 - Math.Exp(-5 * dt));
            }
        }

        /// <summary>One in front of you, the others waiting at the sides.</summary>
        public static void TakeTurns(Foe e, Fight fight, Runner you, double dt)
        {
            bool front = fight.Front == e,
                attacks = Attacks(e, fight);
            double x,
                z,
                fast = 2.6;
            if (attacks)
            {
                x = front ? Clamp(you.X, -2.6, 2.6) : Clamp(you.X + e.Side * 1.15, -3, 3);
                z = front ? Deep(e) : Deep(e) - 0.15;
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
            e.Y = e.Flies;
        }

        static bool Attacks(Foe e, Fight fight) => fight.Attack != null && fight.Attack.Foe == e;

        // How far in front of you he stands to strike
        static double Deep(Foe e) => 1.75 + (e.Size - 1);

        // and where a leap brings him down
        static double Landed(Foe e) => Deep(e) + 0.2;

        static double Toward(double v, double to, double by) => v + Clamp(to - v, -by, by);
    }
}
