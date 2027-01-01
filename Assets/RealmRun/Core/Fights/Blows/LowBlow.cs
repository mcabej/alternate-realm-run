using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>At your shins, all across the hall.</summary>
    sealed class LowBlow : BlowKind
    {
        public LowBlow()
            : base(Answer.Jump) { }

        public override double Commits => 0.16;

        internal override BlowLook Look { get; } = new SweepLook(0.28, glows: true);
        internal override BlowSound Sound { get; } = new BlowSound(Cues.Warn, lands: null);

        internal override IReadOnlyList<BlowAdvice> Hints { get; } =
            new[] { new BlowAdvice(0.75, new Advice("by-low", "Red can’t be parried. Flick up!")) };

        internal override bool Harm(Health health, Runner you) => health.Hurt("A low red blow caught you. Flick up to jump it.");
    }
}
