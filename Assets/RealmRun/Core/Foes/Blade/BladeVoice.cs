namespace RealmRun
{
    sealed class BladeVoice : Voice
    {
        public override Cue Swing => Cue.WindBlade;
        protected override Cue Effort => Cue.BladeEffort;
        protected override double Often => 0.7;

        public override void Hurts(Ears ears, double x, double louder) => ears.Say(Cue.BladeEffort, louder, x, 1);

        public override void Dies(Ears ears, double x) => ears.Say(Cue.BladeDie, 1, x, delay: 0.05);
    }
}
