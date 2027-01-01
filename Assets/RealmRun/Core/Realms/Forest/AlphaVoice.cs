namespace RealmRun
{
    sealed class AlphaVoice : BossVoice
    {
        public override Cue Swing => AlphaCues.Swing;
        protected override Cue Effort => AlphaCues.Effort;
        protected override double Often => 0.8;
        protected override Cue Roar => AlphaCues.Roar;
        protected override Cue Hurt => AlphaCues.Hurt;
        protected override Cue Breath => AlphaCues.Growl;
        protected override Cue Die => AlphaCues.Die;
        public override Cue Landing => AlphaCues.Land;

        public override void Steps(Ears ears, double x) => ears.Say(AlphaCues.Step, 0, x);
    }
}
