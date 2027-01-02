using System;

namespace RealmRun
{
    /// <summary>A saw that swings from side to side on its rail.</summary>
    public sealed class Saw : Item
    {
        // the middle of its rail, how far it swings and where in the swing it starts. Put it down by its Middle: X is where the blade is now
        public double Middle,
            Swing,
            Phase;

        static readonly Hum hum = new Hum(Loop.Saw, ahead: 26, behind: 9);

        internal override Hum Hum => hum;

        internal override void Mirror() => Middle = -Middle;

        internal override void Placed(Chance chance)
        {
            X = Middle;
            Phase = chance.Next() * 6.28;
        }

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            X = Middle + Math.Sin(Phase + run.Time * 2.3) * Swing;
            if (Math.Abs(away) < 0.55 && Math.Abs(X - run.You.X) < 0.95 && run.You.Y - Y < 1.35 && run.You.Y - Y > -1)
                run.Health.Hurt("You ran into a saw.");
        }

        internal override bool Blocks(Mob who, double x, double d) =>
            Math.Abs(D - d) < 1.1 && Math.Abs(Y - who.Y) < 1 && Math.Abs(x - Middle) < Swing + 1;
    }
}
