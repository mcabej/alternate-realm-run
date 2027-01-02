using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>
    /// Who waits at the end of a realm. Nobody else fights beside him. Some of his moves he throws from away down the hall, and comes back from
    /// there with a leap.
    /// </summary>
    public abstract class Boss : Champion
    {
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
            : base(x, z, size, hp, guard, first, later, flies) { }

        internal sealed override bool Alone => true;
        internal sealed override bool PaysInLives => false;

        internal override void Step(Fight fight, Runner you, double dt)
        {
            if (fight.IsAway(this))
                Footwork.LeapIn(this, fight, you, dt);
            else
                base.Step(fight, you, dt);
        }
    }
}
