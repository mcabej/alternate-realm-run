using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>The one you can parry. Out of its reach you need not.</summary>
    sealed class CutBlow : BlowKind
    {
        public CutBlow()
            : base(Answer.Parry, Answer.Aside(1.15)) { }

        public override double Commits => 0.16;

        internal override BlowLook Look { get; } = new CutLook();
        internal override BlowSound Sound { get; } = new BlowSound(warning: null, lands: null);

        internal override IReadOnlyList<BlowAdvice> Hints { get; } =
            new[]
            {
                new BlowAdvice(0.6, new Advice("wave", "A white wave can be parried. Send it back!"), f => f.Attack.Now.IsWave),
                new BlowAdvice(0.6, new Advice("side", "One cuts in from the side. Tap as it lands"), f => f.Attack.Foe != f.Front),
                new BlowAdvice(0.5, new Advice("parry", "Tap as the blow lands to parry")),
            };

        internal override bool Harm(Health health, Runner you) => health.Hurt("You were cut. Tap just as the blow lands to parry it.");
    }
}
