using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>A stage a champion goes into: what the game says as it begins, and the moves he then goes through in order.</summary>
    sealed class BossStage
    {
        public readonly string Words;
        public readonly IReadOnlyList<Move> Moves;

        public BossStage(string words, params Move[] moves)
        {
            Words = words;
            Moves = moves;
        }
    }
}
