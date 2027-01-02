namespace RealmRun
{
    /// <summary>How one kind of foe looks and moves, on however many legs. What a frame of it needs is in his Fighter.</summary>
    abstract class Body
    {
        public readonly Role Role;

        protected Body(Role role) => Role = role;

        /// <summary>Metres from the floor to the top of him, when his Size is 1.</summary>
        public abstract double Tall { get; }

        /// <summary>Metres from the floor to the middle of him, where you aim your combo.</summary>
        public abstract double Middle { get; }

        /// <summary>Where your cut stops when he holds it off: to his left, up and ahead of him, when his Size is 1.</summary>
        public abstract Vec Shield { get; }

        /// <summary>Metres he keeps from your locked blades. You are another metre away.</summary>
        public virtual double Locks(double size) => 0.6 * size;

        /// <summary>How he goes down for good.</summary>
        public abstract Downfall Downfall { get; }

        /// <summary>How he goes down under Trials.HeavyHits.</summary>
        public virtual Downfall Flung => Downfall;

        /// <summary>What he throws this blow with. nth: how many blows of this attack came before. far: he throws it from down the hall.</summary>
        public abstract Swing SwingOf(BlowKind blow, int nth, bool far);

        /// <summary>Somebody with this body comes into sight. What he is in the middle of is kept there, from one frame to the next.</summary>
        internal virtual Fighter Appear() => new Fighter();

        /// <summary>The clip for what he is doing. time: seconds into the gate.</summary>
        public abstract void Pose(Figure f, Foe foe, Fighter stance, double time);

        /// <summary>He goes down for good with the clip he plays now, and this puts him as high as it needs.</summary>
        public virtual void Lay(Figure f, Fighter stance) { }

        /// <summary>What he holds, whether he stands or has fallen.</summary>
        public virtual void Arm(Figure f) { }

        /// <summary>You parried him: his weapon and yours meet at this spot.</summary>
        public virtual void Lock(Figure f, Fighter stance, Vec at) { }

        /// <summary>He holds off your cut: it stops on what he carries at this spot.</summary>
        public virtual void Ward(Figure f, Vec at) { }

        /// <summary>What his blow leaves behind in the air. cuts: it is under way. dark: it is one you cannot parry.</summary>
        public virtual void Streak(Figure f, Fighter stance, bool cuts, bool dark) { }
    }
}
