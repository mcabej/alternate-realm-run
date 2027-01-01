using System;
using System.Collections.Generic;
using RealmRun;

/// <summary>He runs you down. Jump over him or step aside, or you are thrown against the wall.</summary>
sealed class Charge : BlowKind
{
    public const string Why = "He ran you down. Jump over him or step aside.",
        Hint = "Jump over his charge, or step aside";
    public const int Near = 0x12ab34,
        Afar = 0x34ab12;
    public static readonly Cue Horn = new Cue("Horn")
        {
            Bus = Bus.Threats,
            Takes = 2,
            Peak = 0.4,
        },
        Hooves = new Cue("Hooves")
        {
            Bus = Bus.Threats,
            Takes = 2,
            Peak = 0.3,
        },
        Crash = new Cue("Crash") { Bus = Bus.Blows, Takes = 2 };

    public Charge()
        : base(Answer.Jump, Answer.Aside(1)) { }

    public override double Commits => 0.45;
    public override bool Leaps => true;

    internal override BlowLook Look { get; } = new Line();
    internal override BlowSound Sound { get; } = new BlowSound(Horn, lands: Crash, swing: Hooves);
    internal override IReadOnlyList<BlowAdvice> Hints { get; } = new[] { new BlowAdvice(0.9, new Advice("charge", Hint)) };

    internal override bool Harm(Health health, Runner you)
    {
        if (!health.Hurt(Why))
            return false;
        you.TargetX = you.X < 0 ? -2.9 : 2.9;
        return true;
    }

    sealed class Line : BlowLook
    {
        public override void Warn(Look look, Attack a, double d, double go) => look.Flat(Parts.Strip, a.Aim, 0.05, d + 1, 1.8, 4, Near);

        public override void Come(Look look, Attack a, double d, double left) =>
            look.Flat(Parts.Strip, a.Aim, 0.05, d + 4, 1.8, 8, Afar, Math.Max(0, 1 - left));
    }
}
