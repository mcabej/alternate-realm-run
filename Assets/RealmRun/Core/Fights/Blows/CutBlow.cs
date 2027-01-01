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

        internal override bool Harm(Health health, Runner you) => health.Hurt("You were cut. Tap just as the blow lands to parry it.");
    }
}
