using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>You were hit: who did it, and from which side.</summary>
    sealed class Wound
    {
        public const double Lasts = 0.4; // seconds you reel

        Foe striker; // whoever was at you in the last frame, because by the time a blow has landed the next one is at it

        /// <summary>-1 from the left, 1 from the right, 0 from ahead.</summary>
        public double From { get; private set; }

        /// <summary>What did it on the run, or nothing.</summary>
        public Item Culprit { get; private set; }

        /// <summary>Seconds since.</summary>
        public double Age { get; private set; } = Lasts;

        public bool Fresh => Age < Lasts;

        public void Clear()
        {
            striker = null;
            Culprit = null;
            Age = Lasts;
        }

        /// <summary>by: what did it, or nothing, as when you fell.</summary>
        public void Strike(Run s, Item by)
        {
            Culprit = by;
            double x = striker?.X ?? Culprit?.Strikes(s.You.X) ?? s.You.X;
            From = Clamp((x - s.You.X) / 1.2, -1, 1);
            Age = 0;
        }

        public void Pass(Run s, double dt)
        {
            striker = s.Fight?.Attack?.Foe;
            Age += dt;
        }
    }
}
