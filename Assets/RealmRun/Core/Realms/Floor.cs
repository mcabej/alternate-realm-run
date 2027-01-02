namespace RealmRun
{
    /// <summary>A hole in the floor.</summary>
    public struct Pit
    {
        static readonly Advice jump = new Advice("pit", "Jump the gap", turn: 50),
            wall = new Advice("wall", "Too wide. Jump, then push into a side wall to run on it", turn: 60);

        public double D,
            From,
            To,
            Len;

        /// <summary>What you need to know about it at this moment. Null if nothing, or if there is a way round it.</summary>
        internal Advice AdviceFor(Run run) =>
            To - From <= 6 || !run.You.Nears(D) ? null
            : CanJump(run) ? jump
            : wall;

        // Without walls there are only gaps you can jump: see Piece.NeedsWall
        bool CanJump(Run run) => !run.Realm.Walled || Tuning.CanJump(Len, run.Gate.Speed);
    }

    /// <summary>A raised floor, with a ramp up to it unless Ramp is 0.</summary>
    public struct Deck
    {
        public double D,
            From,
            To,
            Len,
            Height,
            Ramp;
    }
}
