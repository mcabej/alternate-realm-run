using System;

namespace RealmRun
{
    /// <summary>Holes in the wall that shoot right across the hall for as long as it takes you to get past. The holes are low or high: jump, or slide.</summary>
    public sealed class Darts : Item
    {
        public const double LowAt = 0.5,
            HighAt = 1.55; // how high the middle of their holes is
        const double Over = 0.8, // jump this high over low ones
            Under = 1.1, // and stay this low under high ones
            Stays = 1.1;

        internal static readonly Advice LowTip = new Advice("dartslow", "Darts from low holes. Jump them"),
            HighTip = new Advice("dartshigh", "Darts from high holes. Slide under them");

        readonly Trigger trigger;

        /// <summary>notice: seconds more than usual that you see them coming.</summary>
        public Darts(double notice = 0) => trigger = new Trigger(early: 0.7, warning: 0.6 + notice, stays: Stays);

        /// <summary>They come from high up in the wall.</summary>
        public bool High;

        /// <summary>The wall they come out of: -1 or 1.</summary>
        public int Side = 1;

        /// <summary>0 to 1, how close they are to shooting.</summary>
        public double Warning => trigger.Warning;

        public bool Warns => trigger.Warns;

        /// <summary>The air is full of them.</summary>
        public bool Flying => trigger.Deadly;

        /// <summary>For how many seconds they shoot.</summary>
        internal double Shoots => Stays;

        /// <summary>How long they have been shooting, in seconds. Less than 0 before that.</summary>
        internal double Shooting => trigger.Struck;

        internal override Advice Advice =>
            !Warns && !Flying ? null
            : High ? HighTip
            : LowTip;

        internal override bool NeedsWall => true;

        internal override double Strikes(double x) => Side * Tuning.HalfWidth;

        internal override void Mirror() => Side = -Side;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (trigger.Pass(away / Math.Max(8, run.You.Speed), dt))
                run.Moment.Add(
                    new GameEvent
                    {
                        Kind = EventKind.Trap,
                        Item = this,
                        X = Side * Tuning.HalfWidth,
                        Z = D + Len / 2,
                    }
                );
            if (Flying && away < 0.1 && away > -Len && Hit(run.You))
                run.Health.Hurt(High ? "Darts hit you. Flick down to slide under high ones." : "Darts hit you. Flick up to jump low ones.");
        }

        bool Hit(Runner you) => High ? you.Y + you.Height > Under && you.Y < 2 : you.Y < Over;

        internal override bool Blocks(Mob who, double x, double d) => d > D - 0.9 && d < D + Len + 0.9;

        internal override void Springs(Ears ears) => ears.Say(TrapCues.DartsFly, 0, Side * 2);
    }
}
