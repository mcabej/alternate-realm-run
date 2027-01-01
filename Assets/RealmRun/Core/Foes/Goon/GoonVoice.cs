namespace RealmRun
{
    sealed class GoonVoice : Voice
    {
        public override Cue Swing => Cue.WindLight;
        protected override Cue Effort => Cue.GruntEffort;
        protected override double Often => 0.4;

        public override void Dies(Ears ears, double x)
        {
            ears.Say(Cue.Cut, 1, x, ears.Heft);
            ears.Say(Cue.GruntDie, 2, x, delay: 0.03);
        }
    }
}
