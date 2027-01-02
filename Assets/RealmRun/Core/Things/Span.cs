using System;

namespace RealmRun
{
    /// <summary>Something that lies across the hall, from one spot to another.</summary>
    public abstract class Span : Item
    {
        public double From,
            To;

        internal override void Mirror() => (From, To) = (-To, -From);

        internal override bool Blocks(Mob who, double x, double d) => Math.Abs(D - d) < 0.9 && x > From - 0.4 && x < To + 0.4;

        internal override double Strikes(double x) => Maths.Clamp(x, From, To);

        /// <summary>You will soon run into it, unless you do something.</summary>
        internal bool LiesAhead(Runner you) => you.Nears(D) && you.X > From - 0.5 && you.X < To + 0.5;
    }
}
