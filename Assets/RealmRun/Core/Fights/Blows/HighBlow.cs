using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>At your head, all across the hall.</summary>
    sealed class HighBlow : BlowKind
    {
        public HighBlow()
            : base(Answer.Slide) { }

        public override double Commits => 0.16;

        internal override BlowLook Look { get; } = new SweepLook(1.62);
        internal override BlowSound Sound { get; } = new BlowSound(Cues.Warn, lands: null);

        internal override IReadOnlyList<BlowAdvice> Hints { get; } =
            new[] { new BlowAdvice(0.75, new Advice("black-high", "Black can’t be parried. Flick down!")) };

        internal override bool Harm(Health health, Runner you) =>
            health.Hurt("A high black blow caught you. Flick down to slide under it.");
    }
}
