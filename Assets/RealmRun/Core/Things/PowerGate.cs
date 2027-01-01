using System;

namespace RealmRun
{
    /// <summary>One of the two gates side by side after a fight. Run through it and its power is yours.</summary>
    public sealed class PowerGate : Item
    {
        // Side: which half of the hall, -1 or 1
        public int Side;
        public Power Power;

        internal override void Mirror() => Side = -Side;

        internal override void Meet(Run run, double away, double gap, double dt)
        {
            if (away >= 0 || (run.You.X < 0 ? -1 : 1) != Side)
                return;
            foreach (var o in run.Course.Items) // this one and the one beside it
                if (o is PowerGate && Math.Abs(o.D - D) < 1)
                    o.Done = true;
            run.Gain(Power);
        }

        internal override bool Blocks(Mob who, double x, double d) => Math.Abs(D - d) < 2;
    }
}
