namespace RealmRun
{
    sealed class BladeVoice : Voice
    {
        public override Cue Swing => Cues.WindBlade;
        protected override Cue Effort => Cues.BladeEffort;
        protected override double Often => 0.7;

        public override void Hurts(Ears ears, double x, double louder) => ears.Say(Cues.BladeEffort, louder, x, 1);

        public override void Dies(Ears ears, double x) => ears.Say(Cues.BladeDie, 1, x, delay: 0.05);
    }
}
