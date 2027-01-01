using System;

namespace RealmRun
{
    /// <summary>
    /// Who waits at the end of a realm. He has a stage for every list of moves he is given and goes through each list in order, so you can learn
    /// him. Some of his moves he throws from away down the hall, and comes back from there with a leap.
    /// </summary>
    public abstract class Boss : Relentless
    {
        readonly Move[][] moves;
        int step;

        /// <summary>moves: one list for each stage.</summary>
        private protected Boss(double x, double z, double size, double hp, double guard, Move[][] moves)
            : base(x, z, size, hp, guard) => this.moves = moves;

        public abstract override string Name { get; }
        public abstract override string StageWords { get; }
        public sealed override int Stages => moves.Length;
        internal sealed override bool Alone => true;

        internal sealed override Move Next(GateTuning gate, Chance chance)
        {
            var list = moves[Stage];
            return list[step++ % list.Length];
        }

        // He does it again next
        internal sealed override void CutShort() => step = Math.Max(0, step - 1);

        internal sealed override void NextStage()
        {
            base.NextStage();
            step = 0;
        }

        internal sealed override void Step(Fight fight, Runner you, double dt)
        {
            if (fight.IsAway(this))
                Footwork.LeapIn(this, fight, you, dt);
            else
                base.Step(fight, you, dt);
        }
    }
}
