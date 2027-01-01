namespace RealmRun
{
    /// <summary>What you hear of one kind of foe. x: where he is across the hall.</summary>
    abstract class Voice
    {
        /// <summary>His weapon through the air.</summary>
        public abstract Cue Swing { get; }
        protected abstract Cue Effort { get; }

        /// <summary>How many of his swings he puts his voice into: 0 to 1.</summary>
        protected abstract double Often { get; }

        /// <summary>He is heavy enough to hear as he moves.</summary>
        public virtual bool Treads => false;

        /// <summary>A fight with him in it begins. True if he makes himself heard.</summary>
        public virtual bool Comes(Ears ears) => false;

        /// <summary>He swings. less: 1, or a part of that when he swings again and again.</summary>
        public virtual void Strains(Ears ears, double x, double less = 1)
        {
            if (ears.Chance(Often * less))
                ears.Say(Effort, 0, x);
        }

        public virtual void Hurts(Ears ears, double x, double louder) { }

        public abstract void Dies(Ears ears, double x);

        public virtual void Steps(Ears ears, double x) { }

        /// <summary>Nothing of his is on its way.</summary>
        public virtual void Breathes(Ears ears, double x) { }

        /// <summary>He has lost a stage, and the next one is worse.</summary>
        public virtual void Rages(Ears ears) { }
    }
}
