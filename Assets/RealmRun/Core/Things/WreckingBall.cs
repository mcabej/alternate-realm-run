using System;

namespace RealmRun
{
    /// <summary>An iron ball on a chain that swings from wall to wall. One jump does not clear it: pass on the side it has just left.</summary>
    public sealed class WreckingBall : Item
    {
        public const double Hook = 8.4,
            Chain = 7.1,
            Radius = 0.95; // how high it hangs from, and how long its chain is down to its middle
        const double Widest = 0.42,
            Pace = 1.9, // radians
            Ahead = 0.25; // seconds its whoosh starts before it goes through the middle, where it is loudest

        internal static readonly Advice Tip = new Advice("ball", "Wrecking ball: pass behind its swing");

        double phase;

        /// <summary>How far its chain is from straight down.</summary>
        public double Angle { get; private set; }

        /// <summary>How high its middle is over the floor.</summary>
        public double Up => Hook - Math.Cos(Angle) * Chain;

        bool near;

        internal override Advice Advice => near ? Tip : null;

        // it swings both ways, so the other way round is half a swing on
        internal override void Mirror() => phase += Math.PI;

        internal override void Placed(Chance chance) => phase += chance.Next() * Math.PI * 2;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            double turn = phase + run.Time * Pace,
                soon = turn + Ahead * Pace;
            Angle = Widest * Math.Sin(turn);
            X = Math.Sin(Angle) * Chain;
            near = away > 2 && away < run.You.Speed * 1.7;
            if (near && Math.Sin(soon) * Math.Sin(soon - dt * Pace) < 0)
                run.Moment.Add(
                    new GameEvent
                    {
                        Kind = EventKind.Trap,
                        Item = this,
                        X = X,
                        Z = D,
                    }
                );
            if (Math.Abs(away) < 0.9 && Math.Abs(X - run.You.X) < 1.2 && run.You.Y < Up + Radius * 0.7)
                run.Health.Hurt("A wrecking ball hit you. Pass on the side it has just left.");
        }

        internal override bool Blocks(Mob who, double x, double d) => Math.Abs(D - d) < 1.6;

        internal override void Springs(Ears ears) => ears.Say(TrapCues.BallSwing, 0, X);
    }
}
