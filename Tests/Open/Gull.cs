using System;
using RealmRun;

/// <summary>It flies at you, cries, and swoops down the line it is on. Get off that line and you cut it as it comes past, or slide under it.</summary>
sealed class Gull : Mob
{
    public const double High = 1.4,
        Cries = 0.45; // seconds
    const double low = 0.6;
    double lowest;

    public static readonly Advice Warning = new Advice("gull", "It swoops. Get off its line, or slide under");

    public override double Flies => High;

    /// <summary>Seconds since it cried. 0 until then.</summary>
    public double Since { get; private set; }

    internal override void Come(Crowd crowd, double away, double soon, double dt)
    {
        if (Since > 0)
            return;
        if (soon < Cries + 0.3)
        {
            Since = dt;
            lowest = Y - Flies + low;
        }
        else
            crowd.Shift(this, 0, -6 * dt);
    }

    internal override void Meet(Run run, double away, double gap, double dt)
    {
        if (Since > 0)
            Since += dt;
        bool swoops = Since > Cries;
        if (swoops)
            Y = Math.Max(lowest, Y - 4 * dt);
        if (swoops && gap < 0.7 && Math.Abs(run.You.Y - Y) < 1.2 && run.You.SlideLeft <= 0)
        {
            if (away < 1 && away > -0.6 && run.Health.Hurt("A gull hit you."))
                Done = true;
        }
        else if (InReach(run, away, gap))
            run.Cutter.Cut(this);
    }

    internal override Advice Advice => Since > 0 ? Warning : null;

    internal override Cue Cry => Since > 0 ? Cues.Charge : null;

    internal override void Dies(Ears ears, double x) => ears.Say(Cues.Cut, 0, x);

    internal override bool Busy(Runner you, double from, double to) => D > from && D < to + 12;
}
