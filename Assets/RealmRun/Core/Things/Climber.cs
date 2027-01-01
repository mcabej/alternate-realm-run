namespace RealmRun
{
    /// <summary>He hangs on the wall over a pit. Run along it and through him.</summary>
    public sealed class Climber : Mob
    {
        internal override bool NeedsWall => true;

        internal override void Come(Crowd crowd, double away, double soon, double dt)
        {
            if (soon < 1.6)
                D -= 2.5 * dt;
        }

        internal override void Swings(Ears ears, double aside) => ears.Say(Cues.MinionHiss, 0, X);

        internal override void Dies(Ears ears, double x)
        {
            ears.Say(Cues.Cut, 0, x, ears.Heft + 1.5);
            ears.Say(Cues.MinionDie, 0, x, delay: 0.02);
        }

        internal override bool Blocks(Mob who, double x, double d) => false;

        internal override bool Busy(Runner you, double from, double to) => false;
    }
}
