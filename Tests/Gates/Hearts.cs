using System;
using RealmRun;

/// <summary>
/// The lives of a made-up player who runs on after the last one is gone, so that the rest of the gate can be counted too. Lives won back count as
/// they do in the game, except where you have room for no more than two: there a life won back on the last one is missed.
/// </summary>
sealed class Hearts
{
    readonly Health health;
    int left,
        set;

    public Hearts(Health health)
    {
        this.health = health;
        left = health.Lives;
    }

    /// <summary>The last life is gone.</summary>
    public bool Fell { get; private set; }

    /// <summary>Call this before the player does anything, and Count after the run has taken its step.</summary>
    public void Hold() => health.Lives = set = Fell ? 50 : Math.Max(2, left);

    public void Count()
    {
        left += health.Lives - set;
        Fell |= left <= 0;
    }
}
