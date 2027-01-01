namespace RealmRun
{
    sealed class GoonVoice : Voice
    {
        public override Cue Swing => Cues.WindLight;
        protected override Cue Effort => Cues.GruntEffort;
        protected override double Often => 0.4;

        public override void Dies(Ears ears, double x)
        {
            ears.Say(Cues.Cut, 1, x, ears.Heft);
            ears.Say(Cues.GruntDie, 2, x, delay: 0.03);
        }
    }
}
