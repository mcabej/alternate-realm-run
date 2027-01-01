namespace RealmRun
{
    sealed class TwinVoice : Voice
    {
        public override Cue Swing => Cues.WindLight;
        protected override Cue Effort => TwinCues.Effort;
        protected override double Often => 0.6;

        public override void Dies(Ears ears, double x) => ears.Say(TwinCues.Die, 1, x, delay: 0.05);
    }
}
