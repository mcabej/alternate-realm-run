namespace RealmRun
{
    /// <summary>What you hear of a boss. He has one throat: he does not strain over a cry, and nothing goes over a roar.</summary>
    abstract class BossVoice : Voice
    {
        protected abstract Cue Roar { get; }
        protected abstract Cue Hurt { get; }
        protected abstract Cue Breath { get; }
        protected abstract Cue Die { get; }

        public abstract override Cue Landing { get; }
        public sealed override bool Treads => true;
        public abstract override void Steps(Ears ears, double x);

        public override bool Comes(Ears ears)
        {
            ears.Say(Roar, delay: 0.2);
            return true;
        }

        public sealed override void Strains(Ears ears, double x, double share)
        {
            if (!ears.Lately(Roar, 1) && !ears.Lately(Hurt, 0.5))
                base.Strains(ears, x, share);
        }

        public sealed override void Hurts(Ears ears, double x, double louder)
        {
            if (!ears.Lately(Roar, 1))
                ears.Say(Hurt, louder, x);
        }

        public sealed override void Dies(Ears ears, double x)
        {
            ears.Hush = true;
            ears.Say(Die, delay: 0.1);
        }

        public sealed override void Breathes(Ears ears, double x)
        {
            if (!ears.Lately(Roar, 4))
                ears.Say(Breath, 0, x);
        }

        public sealed override void Rages(Ears ears) => ears.Say(Roar, delay: 0.3);
    }
}
