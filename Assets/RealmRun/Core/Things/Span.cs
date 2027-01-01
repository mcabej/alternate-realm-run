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

        internal override bool Faces(Run run) => run.You.X > From - 0.5 && run.You.X < To + 0.5;
    }
}
