using System;

namespace RealmRun
{
    /// <summary>A ball of rock that drops in at the far end of its lane and rolls down it to you. D is the near end, Len how long the lane is. Get out of the lane.</summary>
    public sealed class Boulder : Item
    {
        public const double Radius = 1.25;
        const double Speed = 9,
            Warning = 2, // seconds from when it drops until you meet
            Height = 8,
            Drop = 0.42; // how high it drops from, and how many seconds that takes

        static readonly Hum hum = new Hum(Loop.Boulder, ahead: 42, behind: 10);
        internal static readonly Advice Tip = new Advice("boulder", "Boulder! Get out of its way");

        double since = -1; // seconds since it was let go, or less than 0

        /// <summary>It is on its way.</summary>
        public bool Loose => since >= 0;

        bool Landed => since >= Drop;

        /// <summary>How many metres it has rolled.</summary>
        public double Rolled => Landed ? (since - Drop) * Speed : 0;

        /// <summary>How many metres down the hall it is now.</summary>
        public double At => D + Len - Rolled;

        /// <summary>How high its middle is over the floor.</summary>
        public double Up => Radius + (Landed ? 0 : Height * (1 - Math.Max(0, since) * Math.Max(0, since) / (Drop * Drop)));

        internal override Hum Hum => Landed ? hum : null;

        internal override double Heard => At;

        internal override Advice Advice => Loose ? Tip : null;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            double apart = At - run.You.D;
            if (!Loose)
            {
                if (apart < (run.You.Speed + Speed) * (Warning - Drop) + run.You.Speed * Drop)
                    since = 0;
                return;
            }
            bool flew = !Landed;
            since += dt;
            if (flew && Landed)
                run.Moment.Add(
                    new GameEvent
                    {
                        Kind = EventKind.Trap,
                        Item = this,
                        X = X,
                        Z = At,
                    }
                );
            if (Landed && Math.Abs(apart) < 1 && gap < 1.45 && run.You.Y < Radius * 1.6)
                run.Health.Hurt("A boulder ran you over. Get out of its way.");
            if (apart < -12)
                Done = true;
        }

        // nobody steps into its lane
        internal override bool Blocks(Mob who, double x, double d) => d > D - 1 && d < D + Len + 1 && Math.Abs(x - X) < Radius + 0.5;

        internal override void Springs(Ears ears) => ears.Say(TrapCues.BoulderLand, 0, X);
    }
}
