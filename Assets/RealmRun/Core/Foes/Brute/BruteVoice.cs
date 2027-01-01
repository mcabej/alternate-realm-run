namespace RealmRun
{
    sealed class BruteVoice : Voice
    {
        public override Cue Swing => Cue.WindHeavy;
        protected override Cue Effort => Cue.BruteEffort;
        protected override double Often => 0.8;
        public override bool Treads => true;

        public override bool Comes(Ears ears)
        {
            ears.Say(Cue.BruteEffort, 1, delay: 0.45);
            return true;
        }

        // One throat: no grunt over a cry
        public override void Strains(Ears ears, double x, double share)
        {
            if (!ears.Lately(Cue.BruteHurt, 0.5))
                base.Strains(ears, x, share);
        }

        public override void Hurts(Ears ears, double x, double louder) => ears.Say(Cue.BruteHurt, louder, x);

        public override void Dies(Ears ears, double x) => ears.Say(Cue.BruteDie, 0, x, delay: 0.08);

        public override void Steps(Ears ears, double x) => ears.Say(Cue.GiantStep, 0, x, 0.5);
    }
}
