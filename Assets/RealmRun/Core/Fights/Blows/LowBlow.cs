namespace RealmRun
{
    /// <summary>At your shins, all across the hall.</summary>
    sealed class LowBlow : BlowKind
    {
        public LowBlow()
            : base(Answer.Jump) { }

        public override double Commits => 0.16;

        internal override bool Harm(Health health, Runner you) => health.Hurt("A low red blow caught you. Flick up to jump it.");
    }
}
