namespace RealmRun
{
    public enum Weapon { Sword, Hammer, Hook }
    public enum Power { Jump, Steady, Reach, Heavy, Smash, Blood, Greed, Bounce }

    /// <summary>One gate, from D (gentle) to S (brutal).</summary>
    public sealed class GateTuning
    {
        public string Name;
        // The run
        public double Speed;   // metres a second
        public double Level;   // how nasty the pieces of hall get
        public double Hold;    // seconds a chain lasts without a cut
        public int Lives;
        // The fights
        public double Pace;    // how slowly they swing
        public double Lead;    // when the swing itself starts, in seconds before it lands
        public double Window;  // how early a parry counts
        public double Beat;    // how far off the beat a combo flick still counts
        public bool Glint;     // a flash when the swing starts
        public double First;   // the most a first strike takes off a guard
        public double Tough;   // scales guards
        public double Rest;    // scales the breaks between attacks
        public double Twist;   // how much they vary their timing
        public double Joint;   // how often a second one follows straight on
        public bool NoHeal;    // combos on the beat give no life back
        // The duels on the run
        public double Every;   // least seconds between two blows
        public double Rebound; // seconds until one you clashed with strikes back
    }

    public sealed class WeaponTuning
    {
        public string Name, Text;
        // On the run
        public double Reach, Turn, Hold;
        public bool Smash;     // goes through shields
        // In fights
        public double Hit;     // guard a tap wears off, scaled by the three below
        public double Guarded; // while he is covered
        public double Parried; // once you have parried him
        public double Dodged;  // once you have dodged a red blow
        public double Beat;    // seconds between taps
        public double Commit;  // how much of that you cannot parry in
        public double Parry;   // scales the parry window
    }

    /// <summary>The numbers that decide how the game feels. Change these first.</summary>
    public static class Tuning
    {
        // The hall and the body. Distances are in metres: X across the hall, Y up, D along it.
        public const double HalfWidth = 3.4;             // how far from the middle he can go
        public const double Rise = 31, Fall = 47;   // gravity on the way up and down, so a jump hangs less and lands hard
        public const double JumpSpeed = 10.3;
        public const double SideSpeed = 17;         // fastest sideways, metres a second
        public const double Tall = 1.7, Low = 0.8;  // his height, standing and sliding
        public const double WallTime = 1.75;        // longest wall run, in seconds

        // The crowd on the run
        /// <summary>Off, the crowd stands still like in the web prototype. Only the parity check turns it off.</summary>
        public static bool Lively = true;
        public const double SwingTime = 0.26, SpringTime = 0.3;     // seconds a swing and a leap take
        public const double Riposte = 0.1;                          // seconds between a parry on the run and your cut
        public const double StrikeWide = 0.55, StrikeLong = 3.4;  // half the width of a red swing, and how far in front of him it is marked

        public const int Sections = 3, Pieces = 6;  // a gate is three stretches of six pieces, and each stretch ends in a fight
        public const double Gap = 7;                // room between pieces at 16 metres a second
        public const double FullCharge = 100;

        public static readonly GateTuning[] Gates =
        {
            new GateTuning { Name = "D", Speed = 14, Level = 1,   Hold = 3.6, Lives = 5, Pace = 1.15, Lead = 0.42,  Window = 0.26,  Beat = 0.17, Glint = true,  First = 0.6,  Tough = 1,    Rest = 1.2, Twist = 0,    Joint = 0, Every = 0.95, Rebound = 1.05 },
            new GateTuning { Name = "C", Speed = 16, Level = 1.6, Hold = 3.2, Lives = 4, Pace = 1,    Lead = 0.38,  Window = 0.22,  Beat = 0.15, Glint = true,  First = 0.5,  Tough = 1.1,  Rest = 1,   Twist = 0.1,  Joint = 0.15, Every = 0.8, Rebound = 0.95 },
            new GateTuning { Name = "B", Speed = 18, Level = 2.2, Hold = 2.8, Lives = 4, Pace = 0.9,  Lead = 0.34,  Window = 0.19,  Beat = 0.13, Glint = true,  First = 0.42, Tough = 1.25, Rest = 0.8, Twist = 0.2,  Joint = 0.35, Every = 0.7, Rebound = 0.88 },
            new GateTuning { Name = "A", Speed = 21, Level = 3,   Hold = 2.5, Lives = 3, Pace = 0.77, Lead = 0.3,   Window = 0.155, Beat = 0.12, Glint = false, First = 0.34, Tough = 1.45, Rest = 0.6, Twist = 0.35, Joint = 0.5, Every = 0.6, Rebound = 0.8 },
            new GateTuning { Name = "S", Speed = 25, Level = 3,   Hold = 2.2, Lives = 3, Pace = 0.64, Lead = 0.265, Window = 0.13,  Beat = 0.1,  Glint = false, First = 0.25, Tough = 1.55, Rest = 0.3, Twist = 0.6,  Joint = 0.8, Every = 0.52, Rebound = 0.72, NoHeal = true },
        };

        /// <summary>How many times the pay each gate in a row is worth.</summary>
        public static readonly int[] PayTimes = { 1, 2, 3, 5, 8 };

        static readonly WeaponTuning[] weapons =
        {
            new WeaponTuning { Name = "Sword", Text = "Easiest to parry with, and hits hardest after a parry.", Reach = 1.35, Turn = 21, Hold = 1.35, Hit = 1, Guarded = 0.5, Parried = 2.3, Dodged = 1.7, Beat = 0.27, Commit = 0, Parry = 1.15 },
            new WeaponTuning { Name = "Hammer", Text = "Batters guards and shields, but you can’t parry mid-swing.", Reach = 1.25, Turn = 14, Hold = 1, Hit = 2, Guarded = 0.62, Parried = 1.7, Dodged = 1.7, Beat = 0.5, Commit = 0.2, Parry = 0.95, Smash = true },
            new WeaponTuning { Name = "Hook", Text = "Cuts from far away. Deadly after you dodge a red blow.", Reach = 2.5, Turn = 19, Hold = 1, Hit = 0.8, Guarded = 0.5, Parried = 1.9, Dodged = 2.8, Beat = 0.2, Commit = 0, Parry = 1 },
        };

        static readonly string[,] powers =
        {
            { "Double jump", "Jump again in the air" },
            { "Steady hands", "Parries are easier to time" },
            { "Long blade", "Cut from further away on the run" },
            { "Heavy combos", "Combos hit half as hard again" },
            { "Breaker", "Run through shields, wear guards down faster" },
            { "Life steal", "A life every 25 chain" },
            { "Greed", "Double pay, one life less" },
            { "Ricochet", "Every third cut hits another" },
        };

        public const int PowerCount = 8, WeaponCount = 3;
        public static WeaponTuning Of(Weapon w) => weapons[(int)w];
        public static string NameOf(Power p) => powers[(int)p, 0];
        public static string TextOf(Power p) => powers[(int)p, 1];
    }
}
