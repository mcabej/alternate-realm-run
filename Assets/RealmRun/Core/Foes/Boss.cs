using System;
using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>
    /// Who waits at the end of a realm. In every stage he goes through a list of moves in order, so you can learn him. Some of his moves he throws
    /// from away down the hall, and comes back from there with a leap.
    /// </summary>
    public abstract class Boss : Relentless
    {
        readonly IReadOnlyList<Move> first;
        readonly BossStage[] later;
        int step;

        /// <summary>first: his moves as the fight begins. later: the stages after that.</summary>
        private protected Boss(
            double x,
            double z,
            double size,
            double hp,
            double guard,
            IReadOnlyList<Move> first,
            BossStage[] later,
            double flies = 0
        )
            : base(x, z, size, hp, guard, flies)
        {
            this.first = first;
            this.later = later;
        }

        public abstract override string Name { get; }
        public sealed override int Stages => 1 + later.Length;
        public sealed override string StageWords => Stage == 0 ? "" : later[Stage - 1].Words;
        internal sealed override bool Alone => true;

        /// <summary>What he has to choose from in the stage he is in now.</summary>
        private protected IReadOnlyList<Move> Moves => Stage == 0 ? first : later[Stage - 1].Moves;

        internal override Move Next(GateTuning gate, Chance chance) => Moves[step++ % Moves.Count];

        // He does it again next
        internal override void CutShort() => step = Math.Max(0, step - 1);

        internal override void NextStage()
        {
            base.NextStage();
            step = 0;
        }

        internal override void Step(Fight fight, Runner you, double dt)
        {
            if (fight.IsAway(this))
                Footwork.LeapIn(this, fight, you, dt);
            else
                base.Step(fight, you, dt);
        }
    }
}
