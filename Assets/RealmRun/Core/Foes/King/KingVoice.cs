namespace RealmRun
{
    sealed class KingVoice : Voice
    {
        public override Cue Swing => KingCues.Swing;
        protected override Cue Effort => KingCues.Effort;
        protected override double Often => 0.75;
        public override Cue Landing => KingCues.Land;
        public override bool Treads => true;

        public override bool Comes(Ears ears)
        {
            ears.Say(KingCues.Comes);
            ears.Say(KingCues.Roar, delay: 0.5);
            return true;
        }

        // One throat: no grunt over a cry, and nothing over a roar
        public override void Strains(Ears ears, double x, double share)
        {
            if (!ears.Lately(KingCues.Roar, 1) && !ears.Lately(KingCues.Hurt, 0.5))
                base.Strains(ears, x, share);
        }

        public override void Hurts(Ears ears, double x, double louder)
        {
            if (!ears.Lately(KingCues.Roar, 1))
                ears.Say(KingCues.Hurt, louder, x);
        }

        public override void Dies(Ears ears, double x)
        {
            ears.Hush = true;
            ears.Say(KingCues.Die, delay: 0.1);
        }

        public override void Steps(Ears ears, double x) => ears.Say(Cues.GiantStep, 1, x, -1);

        public override void Breathes(Ears ears, double x)
        {
            if (!ears.Lately(KingCues.Roar, 4))
                ears.Say(KingCues.Breath, 0, x);
        }

        public override void Rages(Ears ears) => ears.Say(KingCues.Roar, delay: 0.3);
    }
}
