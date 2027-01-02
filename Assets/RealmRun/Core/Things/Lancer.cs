using System;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>He marks a line at where you are, then charges down it. Slip past him close enough and you cut him. Stone does not stop him, as in the prototype.</summary>
    public sealed class Lancer : Mob
    {
        static readonly Advice advice = new Advice("black-lancer", "Stones lift in his way. Get out of it", turn: 70);

        internal override Advice Advice => Charge > 0 ? advice : null;

        // 0 waiting, 1 aiming, 2 charging
        public int Charge;
        public double Aimed,
            Aim; // seconds spent aiming, and the line he charges down

        internal override void Come(Crowd crowd, double away, double soon, double dt) { }

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (Charge == 0 && away < run.You.Speed * 1.35)
            {
                Charge = 1;
                Aimed = 0;
                Aim = Clamp(run.You.X, -2.9, 2.9);
                run.Moment.Add(new GameEvent { Kind = EventKind.Aim, Mob = this });
            }
            if (Charge == 1)
            {
                Aimed += dt;
                X = Lerp(X, Aim, 1 - Math.Exp(-12 * dt));
                if (Aimed > 0.5)
                    Charge = 2;
            }
            if (Charge == 2)
                D -= 11 * dt;
            double a = D - run.You.D;
            if (a >= 1.2 || a <= -1)
                return;
            if (gap < 0.75 && run.You.Y < 1.15 && a < 0.9)
            {
                if (run.Health.Hurt("A lancer ran you down. Get out of his way."))
                    Done = true;
            }
            else if (gap < Math.Max(1.75, run.Gear.Reach) && a < 0.35)
                run.Cutter.Cut(this);
        }

        // He aims and aims
        public override void Calm()
        {
            if (Charge == 0)
                return;
            Charge = 1;
            Aimed = -1;
        }

        internal override void Aims(Ears ears) => ears.Say(Cues.BladeEffort, -4);

        internal override Cue Cry => Charge == 2 ? Cues.Charge : null;

        internal override void Dies(Ears ears, double x)
        {
            ears.Say(Cues.CutPlate, 1, x, ears.Heft - 1);
            ears.Say(Cues.BladeDie, -1, x, 1, 0.03);
        }

        internal override bool Busy(Runner you, double from, double to) => D > from && D < to + 12; // he comes to meet you
    }
}
