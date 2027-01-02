using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>His moves one after another, always in the same order, so you can learn him.</summary>
    sealed class Routine
    {
        readonly IReadOnlyList<Move> moves;
        int step;

        public Routine(params Move[] moves) => this.moves = moves;

        public Move Next() => moves[step++ % moves.Count];

        /// <summary>He never got to finish that one, so it comes again.</summary>
        public void Again()
        {
            if (step > 0)
                step--;
        }
    }
}
