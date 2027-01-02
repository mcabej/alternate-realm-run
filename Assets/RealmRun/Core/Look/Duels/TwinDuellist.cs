using static RealmRun.Swings;

namespace RealmRun
{
    /// <summary>A blade in each hand. He catches your first cut with both, and hops at you with the second.</summary>
    sealed class TwinDuellist : Duellist
    {
        public override PersonRole Role => Roles.Twin;
        public override double Size => 1.02;
        public override HeldModel Right => Parts.TwinBlade;
        public override HeldModel Left => Parts.TwinBlade;
        public override double Hop => 0.45;

        public override Swing SwingOf(Mob man) => PairRight;

        public override bool Leaps(Swing swing) => true;

        public override void Guard(Person f, Mob man, double time) => Cross(f, time, 0.25);
    }
}
