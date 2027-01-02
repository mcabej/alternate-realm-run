namespace RealmRun
{
    sealed class KingVoice : BossVoice
    {
        public override Cue Swing => KingCues.Swing;
        protected override Cue Effort => KingCues.Effort;
        protected override double Often => 0.75;
        protected override Cue Roar => KingCues.Roar;
        protected override Cue Hurt => KingCues.Hurt;
        protected override Cue Breath => KingCues.Breath;
        protected override Cue Die => KingCues.Die;
        public override Cue Landing => KingCues.Land;

        public override bool Comes(Ears ears)
        {
            ears.Say(KingCues.Comes);
            ears.Say(Roar, delay: 0.5);
            return true;
        }

        public override void Steps(Ears ears, double x) => ears.Say(Cues.GiantStep, 1, x, -1);
    }
}
