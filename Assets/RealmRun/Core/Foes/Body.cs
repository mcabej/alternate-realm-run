namespace RealmRun
{
    /// <summary>How one kind of foe looks and moves, on however many legs. What a frame of it needs is in his Fighter.</summary>
    abstract class Body
    {
        public readonly Role Role;

        protected Body(Role role) => Role = role;

        /// <summary>Metres from the floor to the top of him, when his Size is 1.</summary>
        public abstract double Tall { get; }

        /// <summary>Where your cut stops when he holds it off: to his left, up and ahead of him, when his Size is 1.</summary>
        public abstract Vec Shield { get; }

        /// <summary>How he goes down for good.</summary>
        public abstract Downfall Downfall { get; }

        /// <summary>What he throws this blow with. nth: how many blows of this attack came before. leaps: he comes down from far away with it.</summary>
        public abstract Swing SwingOf(BlowKind blow, int nth, bool leaps);

        /// <summary>The clip for what he is doing. time: seconds into the gate.</summary>
        public abstract void Pose(Figure f, Foe foe, Fighter stance, double time);

        /// <summary>What he has in his hands, on his feet and on the floor.</summary>
        public virtual void Arm(Figure f) { }

        /// <summary>You parried him: his weapon and yours meet at this spot.</summary>
        public virtual void Lock(Figure f, Fighter stance, Vec at) { }

        /// <summary>What his blow leaves behind in the air. cuts: it is under way. red: it is one you cannot parry.</summary>
        public virtual void Streak(Figure f, Fighter stance, bool cuts, bool red) { }
    }
}
