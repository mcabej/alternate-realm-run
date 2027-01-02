using System;

namespace RealmRun
{
    /// <summary>A block of stone that shoots out of the wall as you come near. Be on the other side.</summary>
    public sealed class Ram : Span
    {
        public const double High = 2;
        const double Thick = 0.8; // half of it, along the hall

        internal static readonly Advice Tip = new Advice("ram", "The wall strikes. Get to the other side");

        readonly Trigger trigger;

        /// <summary>notice: seconds more than usual that you see it coming.</summary>
        public Ram(double notice = 0) => trigger = new Trigger(early: 0.5, warning: 0.65 + notice, stays: 0.9);

        /// <summary>The wall it comes out of: -1 or 1.</summary>
        public int Side => From + To < 0 ? -1 : 1;

        /// <summary>0 to 1, how close it is to striking.</summary>
        public double Warning => trigger.Warning;

        public bool Warns => trigger.Warns;

        /// <summary>0 to 1, how far it is out.</summary>
        public double Out => trigger.Out;

        internal double Shows(double peep, double whole) => trigger.Shows(peep, whole);

        internal override Advice Advice => Warns ? Tip : null;

        internal override bool NeedsWall => true;

        internal override double Strikes(double x) => Side * Tuning.HalfWidth;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (trigger.Pass(away / Math.Max(8, run.You.Speed), dt))
                run.Moment.Add(
                    new GameEvent
                    {
                        Kind = EventKind.Trap,
                        Item = this,
                        X = Side < 0 ? To : From,
                        Z = D,
                    }
                );
            if (trigger.Deadly && Math.Abs(away) < Thick && run.You.X > From - 0.25 && run.You.X < To + 0.25 && run.You.Y < High)
                run.Health.Hurt("The wall struck you. Get to the other side.");
        }

        internal override void Springs(Ears ears) => ears.Say(TrapCues.RamStrike, 0, X + Side * 2);
    }
}
