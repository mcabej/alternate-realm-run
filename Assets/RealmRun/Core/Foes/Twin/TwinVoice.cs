namespace RealmRun
{
    sealed class TwinVoice : Voice
    {
        public override Cue Swing => Cue.WindLight;
        protected override Cue Effort => Cue.TwinEffort;
        protected override double Often => 0.6;

        public override void Dies(Ears ears, double x) => ears.Say(Cue.TwinDie, 1, x, delay: 0.05);
    }
}
