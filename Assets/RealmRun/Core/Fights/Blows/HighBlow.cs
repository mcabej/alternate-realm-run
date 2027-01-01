namespace RealmRun
{
    /// <summary>At your head, all across the hall.</summary>
    sealed class HighBlow : BlowKind
    {
        public HighBlow()
            : base(Answer.Slide) { }

        public override double Commits => 0.16;

        internal override bool Harm(Health health, Runner you) => health.Hurt("A high red blow caught you. Flick down to slide under it.");
    }
}
