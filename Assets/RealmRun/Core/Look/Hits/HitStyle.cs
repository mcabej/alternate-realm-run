namespace RealmRun
{
    /// <summary>What you see of every hit, whoever gives it, apart from how the bodies move.</summary>
    abstract class HitStyle
    {
        /// <summary>Another run begins.</summary>
        public abstract void Clear();

        /// <summary>Something just happened. way: the one your blade last went, l, r, u or d.</summary>
        public abstract void Seen(Run s, GameEvent e, char way);

        /// <summary>Steel on steel, where they met. along: how fast you run.</summary>
        public abstract void Ring(Clash met, bool good, double along);

        public abstract void Draw(Run s, FrameTime time);

        /// <summary>Who goes down on the run by this, or nobody.</summary>
        public abstract Mob Downs(Run s, GameEvent e);

        /// <summary>How he is thrown.</summary>
        public abstract Throw Tosses(Run s, GameEvent e);

        /// <summary>How somebody goes down who was beaten in a fight, and how fast he goes sideways.</summary>
        public abstract (Downfall Fall, double Aside) Fells(Foe foe);

        /// <summary>You are not to be seen this frame, because you blink after a hit.</summary>
        public abstract bool Blinks(Run s);

        /// <summary>Seconds since a hit that still makes you reel, or -1.</summary>
        public abstract double Reels { get; }

        /// <summary>The side the last one that hurt you came from: -1 left, 1 right, 0 from ahead. Nothing: it does not say.</summary>
        public abstract double? HurtFrom { get; }
    }
}
