namespace RealmRun
{
    /// <summary>He hangs on the wall over a pit. Run along it and through him.</summary>
    public sealed class Climber : Mob
    {
        internal override void Come(Crowd crowd, double away, double soon, double dt)
        {
            if (soon < 1.6)
                D -= 2.5 * dt;
        }

        internal override bool Blocks(Mob who, double x, double d) => false;

        internal override bool Busy(Runner you, double from, double to) => false;
    }
}
