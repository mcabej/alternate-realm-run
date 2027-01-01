using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>
    /// One who fights on instead of taking turns. He hardly rests between attacks, so the next one is already coming while you hit him.
    /// Hit his closed guard too often and he knocks your blade away and cuts straight back. A combo throws him off you, and he comes
    /// running back in.
    /// </summary>
    public abstract class Relentless : Foe
    {
        protected Relentless(double x, double z, double size, double hp, double guard, double flies = 0)
            : base(x, z, size, hp, guard, temper: 3, flies) { }

        public override bool Presses => true;
        internal override double FirstWait => 0.5;
        internal override double BrokenFor => 2.2;

        // The wind-up of the next one comes on top
        internal override double RestAfter(bool beaten, GateTuning gate, Chance chance) =>
            beaten ? chance.Between(0.2, 0.35) : chance.Between(0.05, 0.25);

        static readonly Move[] ripostes = { new Move((BlowKind.Cut, 0.62)), new Move((BlowKind.Cut, 0.62), (BlowKind.Cut, 0.5)) };
        internal virtual IReadOnlyList<Move> Ripostes => ripostes;

        internal override void StrikeBack(Attacks attacks) => attacks.Clash(this, Ripostes);

        internal override void Survive(Fight fight)
        {
            Thrown = 0.3;
            fight.Wait = 0.12;
        }

        internal override void Step(Fight fight, Runner you, double dt)
        {
            if (fight.Front == this)
                Footwork.Press(this, fight, you, dt);
            else
                base.Step(fight, you, dt);
        }
    }
}
