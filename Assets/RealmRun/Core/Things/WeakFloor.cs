using System;

namespace RealmRun
{
    /// <summary>A cracked stretch of floor that falls away as you come near, and leaves a pit. Run where it holds.</summary>
    public sealed class WeakFloor : Span
    {
        internal static readonly Advice Tip = new Advice("weakfloor", "The floor gives way. Run where it holds");

        readonly Trigger trigger;

        /// <summary>notice: seconds more than usual that you see it coming.</summary>
        public WeakFloor(double notice = 0) => trigger = new Trigger(early: 0.6, warning: 0.8 + notice, stays: 1);

        /// <summary>0 to 1, how close it is to falling.</summary>
        public double Warning => trigger.Warning;

        public bool Warns => trigger.Warns;

        /// <summary>How long it has been falling, in seconds. Less than 0 while it holds.</summary>
        internal double Falling => trigger.Struck;

        internal override Advice Advice => Warns ? Tip : null;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (!trigger.Pass(away / Math.Max(8, run.You.Speed), dt))
                return;
            run.Course.Pits.Add(
                new Pit
                {
                    D = D,
                    From = From,
                    To = To,
                    Len = Len,
                }
            );
            run.Moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Trap,
                    Item = this,
                    X = (From + To) / 2,
                    Z = D,
                }
            );
        }

        internal override bool Blocks(Mob who, double x, double d) => d > D - 0.9 && d < D + Len + 0.9 && x > From - 0.4 && x < To + 0.4;

        internal override void Springs(Ears ears) => ears.Say(TrapCues.FloorFalls, 0, (From + To) / 2);
    }
}
