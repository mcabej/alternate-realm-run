using RealmRun;

/// <summary>It flies well over your head, and it may be given any mood. Nothing but a duel is asked of it here.</summary>
sealed class Jay : Mob
{
    public const double High = 1.5;

    public override double Flies => High;
    internal override bool Moody => true;

    internal override void Come(Crowd crowd, double away, double soon, double dt) { }

    internal override void Dies(Ears ears, double x) { }
}
