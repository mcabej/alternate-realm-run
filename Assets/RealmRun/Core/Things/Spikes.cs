using System;

namespace RealmRun
{
    /// <summary>A bed of spikes that shoots up out of the floor as you come near. Jump over all of it, or go round.</summary>
    public sealed class Spikes : Span
    {
        public const double High = 0.9;

        internal static readonly Advice Tip = new Advice("spikes", "Spikes! Jump over them");

        readonly Trigger trigger;

        /// <summary>notice: seconds more than usual that you see it coming.</summary>
        public Spikes(double notice = 0) => trigger = new Trigger(early: 0.45, warning: 0.55 + notice, stays: 1);

        /// <summary>0 to 1, how close they are to striking.</summary>
        public double Warning => trigger.Warning;

        public bool Warns => trigger.Warns;

        /// <summary>0 to 1, how far they are out.</summary>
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
            if (trigger.Deadly && away < 0.1 && away > -Len && run.You.X > From - 0.1 && run.You.X < To + 0.1 && run.You.Y < High * 0.75)
                run.Health.Hurt("You ran onto spikes. Flick up to jump them.");
        }

        internal override bool Blocks(Mob who, double x, double d) => d > D - 0.9 && d < D + Len + 0.9 && x > From - 0.4 && x < To + 0.4;

        internal override void Springs(Ears ears) => ears.Say(TrapCues.SpikesUp, 0, (From + To) / 2);
    }
}
