using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Straight down on the spot where you stand.</summary>
    sealed class SlamBlow : BlowKind
    {
        public SlamBlow()
            : base(Answer.Aside(0.95)) { }

        public override double Commits => 0.5;
        public override bool Leaps => true;

        internal override BlowLook Look { get; } = new SlamLook();
        internal override BlowSound Sound { get; } = new BlowSound(Cues.Warn, lands: Cues.Slam);

        internal override IReadOnlyList<BlowAdvice> Hints { get; } =
            new[] { new BlowAdvice(0.9, new Advice("black-slam", "Stones lift where it lands. Drag away!")) };

        internal override bool Harm(Health health, Runner you) => health.Hurt("A slam caught you. Drag away from the lifting stones.");
    }
}
