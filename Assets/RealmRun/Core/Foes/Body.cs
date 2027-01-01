namespace RealmRun
{
    /// <summary>How one kind of foe looks and moves. What a frame of it needs is in his Fighter.</summary>
    abstract class Body
    {
        public abstract PersonRole Role { get; }
        protected abstract HeldModel Right { get; }
        protected virtual HeldModel Left => null;

        /// <summary>A weapon in each hand.</summary>
        public virtual bool Pair => false;
        public virtual Downfall Downfall => Downfall.Flat;

        /// <summary>What he throws this blow with. nth: how many blows of this attack came before. leaps: he comes down from far away with it.</summary>
        public abstract Swing SwingOf(BlowKind blow, int nth, bool leaps);

        /// <summary>The clip for what he is doing. time: seconds into the gate.</summary>
        public abstract void Pose(Person f, Foe foe, Fighter stance, double time);

        public void Arm(Person f)
        {
            f.Right = Right;
            f.Left = Left;
        }
    }
}
