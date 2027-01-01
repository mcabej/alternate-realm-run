using System;
using System.Collections.Generic;
using RealmRun;

/// <summary>He dives at you, and you can parry it.</summary>
sealed class Dive : BlowKind
{
    public const int Near = 0x56cd78,
        Afar = 0x78cd56;

    public Dive()
        : base(Answer.Parry) { }

    public override double Commits => 0.2;
    public override bool Leaps => true;

    internal override BlowLook Look { get; } = new Shadow();
    internal override BlowSound Sound { get; } = new BlowSound(warning: null, lands: null);
    internal override IReadOnlyList<BlowAdvice> Hints { get; } =
        new[] { new BlowAdvice(0.6, new Advice("dive", "Tap as he comes down on you")) };

    internal override bool Harm(Health health, Runner you) => health.Hurt("He dived at you. Tap just as he comes down.");

    sealed class Shadow : BlowLook
    {
        public override void Warn(Look look, Attack a, double d, double go) => look.Flat(Parts.Strip, a.Aim, 0.05, d + 0.6, 1, 1, Near);

        public override void Come(Look look, Attack a, double d, double left) =>
            look.Flat(Parts.Strip, a.Aim, 0.05, d + 0.6, 1, 1, Afar, Math.Max(0, 1 - left));
    }
}
