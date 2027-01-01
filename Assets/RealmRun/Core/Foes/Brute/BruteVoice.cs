namespace RealmRun
{
    sealed class BruteVoice : Voice
    {
        public override Cue Swing => Cues.WindHeavy;
        protected override Cue Effort => BruteCues.Effort;
        protected override double Often => 0.8;
        public override bool Treads => true;

        public override bool Comes(Ears ears)
        {
            ears.Say(BruteCues.Effort, 1, delay: 0.45);
            return true;
        }

        // One throat: no grunt over a cry
        public override void Strains(Ears ears, double x, double share)
        {
            if (!ears.Lately(BruteCues.Hurt, 0.5))
                base.Strains(ears, x, share);
        }

        public override void Hurts(Ears ears, double x, double louder) => ears.Say(BruteCues.Hurt, louder, x);

        public override void Dies(Ears ears, double x) => ears.Say(BruteCues.Die, 0, x, delay: 0.08);

        public override void Steps(Ears ears, double x) => ears.Say(Cues.GiantStep, 0, x, 0.5);
    }
}
