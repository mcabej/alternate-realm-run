using System;

namespace RealmRun
{
    /// <summary>A gate of iron bars that comes down as you run at it. It sticks for a moment just over the floor: slide under it before it falls shut behind you.</summary>
    public sealed class Portcullis : Item
    {
        /// <summary>How high the gate itself is, and how high its points hang at first and where it sticks.</summary>
        public const double Tall = 2.75,
            Open = 4.6,
            Stuck = 1.05;
        const double Early = 1.35,
            Shutting = 0.12;

        // It drops in two jerks: when each begins and is over, in seconds, and how high it hangs after it
        static readonly (double From, double To, double High)[] jerks = { (0, 0.22, 2.9), (0.42, 0.62, Stuck) };

        internal static readonly Advice Tip = new Advice("portcullis", "It is coming down! Slide under it");

        readonly double early; // seconds before you reach it that it lets go
        double since = -1, // seconds since it let go, or less than 0
            shutting = -1; // and since it began to fall shut

        /// <summary>notice: seconds more than usual that you see it coming.</summary>
        public Portcullis(double notice = 0) => early = Early + notice;

        /// <summary>It is on its way down, and you have not passed it yet.</summary>
        public bool Falls => since >= 0 && !Shut;

        /// <summary>You are past it, and it falls all the way.</summary>
        public bool Shut => shutting >= 0;

        /// <summary>How high its points are over the floor.</summary>
        public double Up => Shut ? Stuck * (1 - Square(Math.Min(1, shutting / Shutting))) : Hangs();

        static double Square(double k) => k * k;

        double Hangs()
        {
            double high = Open;
            foreach (var jerk in jerks)
                if (since > jerk.From)
                    high += (jerk.High - high) * Square(Math.Min(1, (since - jerk.From) / (jerk.To - jerk.From)));
            return high;
        }

        internal override Advice Advice => Falls ? Tip : null;

        internal override bool NeedsWall => true;

        internal override double Strikes(double x) => x;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (since >= 0)
                since += dt;
            else if (away / Math.Max(8, run.You.Speed) < early)
            {
                since = 0;
                Spring(run);
            }
            if (Shut)
                shutting += dt;
            else if (away < -0.8)
            {
                shutting = 0;
                Spring(run);
            }
            if (!Shut && Math.Abs(away) < 0.45 && run.You.Y + run.You.Height > Up + 0.05 && run.You.Y < Up + Tall)
                run.Health.Hurt("The gate came down on you. Flick down to slide under it.");
        }

        void Spring(Run run) =>
            run.Moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Trap,
                    Item = this,
                    Z = D,
                }
            );

        internal override bool Blocks(Mob who, double x, double d) => Math.Abs(D - d) < 1.2;

        internal override void Springs(Ears ears) => ears.Say(Shut ? TrapCues.GateShut : TrapCues.GateDrop);
    }
}
