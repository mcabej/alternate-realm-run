namespace RealmRun
{
    sealed class AlphaVoice : Voice
    {
        public override Cue Swing => AlphaCues.Swing;
        protected override Cue Effort => AlphaCues.Effort;
        protected override double Often => 0.8;
        public override Cue Landing => AlphaCues.Land;
        public override bool Treads => true;

        public override bool Comes(Ears ears)
        {
            ears.Say(AlphaCues.Roar, delay: 0.2);
            return true;
        }

        // One throat: no snarl over a cry, and nothing over a roar
        public override void Strains(Ears ears, double x, double share)
        {
            if (!ears.Lately(AlphaCues.Roar, 1) && !ears.Lately(AlphaCues.Hurt, 0.5))
                base.Strains(ears, x, share);
        }

        public override void Hurts(Ears ears, double x, double louder)
        {
            if (!ears.Lately(AlphaCues.Roar, 1))
                ears.Say(AlphaCues.Hurt, louder, x);
        }

        public override void Dies(Ears ears, double x)
        {
            ears.Hush = true;
            ears.Say(AlphaCues.Die, delay: 0.1);
        }

        public override void Steps(Ears ears, double x) => ears.Say(AlphaCues.Step, 0, x);

        public override void Breathes(Ears ears, double x)
        {
            if (!ears.Lately(AlphaCues.Roar, 4))
                ears.Say(AlphaCues.Growl, 0, x);
        }

        public override void Rages(Ears ears) => ears.Say(AlphaCues.Roar, delay: 0.3);
    }
}
