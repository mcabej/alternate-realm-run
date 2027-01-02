using System;

namespace RealmRun
{
    /// <summary>Grates in the floor that blow fire as you come near, too high to jump. Run where there are none.</summary>
    public sealed class FireJets : Span
    {
        public const double High = 2.9,
            Deep = 1.3; // how high the fire is that hurts, and how far down the hall a row of grates reaches

        internal static readonly Advice Tip = new Advice("fire", "Fire! Run through the gap");

        readonly Trigger trigger;

        /// <summary>notice: seconds more than usual that you see it coming.</summary>
        public FireJets(double notice = 0) => trigger = new Trigger(early: 0.55, warning: 0.75 + notice, stays: 0.9);

        /// <summary>0 to 1, how close they are to going off.</summary>
        public double Warning => trigger.Warning;

        public bool Warns => trigger.Warns;

        /// <summary>0 to 1, how high it burns.</summary>
        public double Out => trigger.Out;

        internal double Shows(double peep, double whole) => trigger.Shows(peep, whole);

        internal override Advice Advice => Warns ? Tip : null;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (trigger.Pass(away / Math.Max(8, run.You.Speed), dt))
                run.Moment.Add(
                    new GameEvent
                    {
                        Kind = EventKind.Trap,
                        Item = this,
                        X = (From + To) / 2,
                        Z = D,
                    }
                );
            if (trigger.Deadly && Math.Abs(away) < Deep / 2 && run.You.X > From - 0.1 && run.You.X < To + 0.1 && run.You.Y < High)
                run.Health.Hurt("Fire caught you. Run where there are no grates.");
        }

        internal override void Springs(Ears ears) => ears.Say(TrapCues.FireBlows, 0, (From + To) / 2);
    }
}
