namespace RealmRun
{
    public sealed class WeaponTuning
    {
        // Price: coins, in the forge
        public string Name,
            Text;
        public int Price;

        // On the run
        public double Reach,
            Turn,
            Hold;
        public bool Smash; // goes through shields

        // In fights
        public double Hit; // guard a tap wears off, scaled by the three below
        public double Guarded; // while he is covered
        public double Parried; // once you have parried him
        public double Dodged; // once you have dodged a black blow
        public double Beat; // seconds between taps
        public double Commit; // how much of that you cannot parry in
        public double Parry; // scales the parry window
    }

    /// <summary>Every weapon.</summary>
    public static partial class Tuning
    {
        static readonly WeaponTuning[] weapons =
        {
            new WeaponTuning
            {
                Name = "Sword",
                Text = "Easiest to parry with, and hits hardest after a parry.",
                Reach = 1.35,
                Turn = 21,
                Hold = 1.35,
                Hit = 1,
                Guarded = 0.5,
                Parried = 2.3,
                Dodged = 1.7,
                Beat = 0.27,
                Commit = 0,
                Parry = 1.15,
            },
            new WeaponTuning
            {
                Name = "Hammer",
                Price = 2000,
                Text = "Batters guards and shields, but you can’t parry mid-swing.",
                Reach = 1.25,
                Turn = 14,
                Hold = 1,
                Hit = 2,
                Guarded = 0.62,
                Parried = 1.7,
                Dodged = 1.7,
                Beat = 0.5,
                Commit = 0.2,
                Parry = 0.95,
                Smash = true,
            },
            new WeaponTuning
            {
                Name = "Hook",
                Price = 1000,
                Text = "Cuts from far away. Deadly after you dodge a black blow.",
                Reach = 2.5,
                Turn = 19,
                Hold = 1,
                Hit = 0.8,
                Guarded = 0.5,
                Parried = 1.9,
                Dodged = 2.8,
                Beat = 0.2,
                Commit = 0,
                Parry = 1,
            },
        };
    }
}
