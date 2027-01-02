using RealmRun;

/// <summary>Who the king fights.</summary>
abstract class Rival
{
    public abstract void Play(Run run, Foe king, double clock);
}

/// <summary>Takes every blow.</summary>
sealed class Idler : Rival
{
    public override void Play(Run run, Foe king, double clock) { }
}

/// <summary>Parries, dodges, hits back and makes his combos.</summary>
sealed class Regular : Rival
{
    readonly GateTest.Fighter fighter;

    public Regular(int seed) =>
        fighter = new GateTest.Fighter(
            new GateTest.Player
            {
                Name = "regular",
                Slow = 0.1,
                Off = 0.04,
                Wrong = 0.05,
            },
            seed
        );

    public override void Play(Run run, Foe king, double clock) => fighter.Play(run, clock);
}

/// <summary>Breaks his guard whenever he is high up in the air, and then only watches.</summary>
sealed class Spoiler : Rival
{
    public override void Play(Run run, Foe king, double clock)
    {
        if (run.Fight.Combo != null || king.Y < 1.5 || king.Z > 5)
            return;
        king.Guard = 0.01;
        run.Tap();
    }
}
