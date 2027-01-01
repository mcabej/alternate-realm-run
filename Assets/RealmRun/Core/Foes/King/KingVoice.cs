namespace RealmRun
{
    sealed class KingVoice : Voice
    {
        public override Cue Swing => Cue.WindKing;
        protected override Cue Effort => Cue.KingEffort;
        protected override double Often => 0.75;
        public override Cue Landing => Cue.KingLand;
        public override bool Treads => true;

        public override bool Comes(Ears ears)
        {
            ears.Say(Cue.KingComes);
            ears.Say(Cue.KingRoar, delay: 0.5);
            return true;
        }

        // One throat: no grunt over a cry, and nothing over a roar
        public override void Strains(Ears ears, double x, double share)
        {
            if (!ears.Lately(Cue.KingRoar, 1) && !ears.Lately(Cue.KingHurt, 0.5))
                base.Strains(ears, x, share);
        }

        public override void Hurts(Ears ears, double x, double louder)
        {
            if (!ears.Lately(Cue.KingRoar, 1))
                ears.Say(Cue.KingHurt, louder, x);
        }

        public override void Dies(Ears ears, double x)
        {
            ears.Hush = true;
            ears.Say(Cue.KingDie, delay: 0.1);
        }

        public override void Steps(Ears ears, double x) => ears.Say(Cue.GiantStep, 1, x, -1);

        public override void Breathes(Ears ears, double x)
        {
            if (!ears.Lately(Cue.KingRoar, 4))
                ears.Say(Cue.KingBreath, 0, x);
        }

        public override void Rages(Ears ears) => ears.Say(Cue.KingRoar, delay: 0.3);
    }
}
