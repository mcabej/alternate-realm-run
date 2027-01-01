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

        internal override bool Harm(Health health, Runner you) => health.Hurt("A slam caught you. Drag off the red floor.");
    }
}
