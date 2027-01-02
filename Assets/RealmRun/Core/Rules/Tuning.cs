using System;

namespace RealmRun
{
    public enum Weapon
    {
        Sword,
        Hammer,
        Hook,
    }

    public enum Power
    {
        Jump,
        Steady,
        Reach,
        Heavy,
        Smash,
        Blood,
        Greed,
        Bounce,
    }

    /// <summary>The numbers that decide how the game feels. Change these first.</summary>
    public static partial class Tuning
    {
        // The hall and the body. Distances are in metres: X across the hall, Y up, D along it.
        public const double HalfWidth = 3.4; // how far from the middle he can go
        public const double Rise = 31,
            Fall = 47; // gravity on the way up and down, so a jump hangs less and lands hard
        public const double JumpSpeed = 10.3;

        /// <summary>Seconds in the air, from a floor to one just as high.</summary>
        public static readonly double JumpTime = JumpSpeed / Rise + Math.Sqrt(JumpSpeed * JumpSpeed / Rise / Fall);

        /// <summary>Whether one jump at this speed gets you over a gap of so many metres.</summary>
        public static bool CanJump(double gap, double speed) => gap <= speed * JumpTime;

        public const double SideSpeed = 17; // fastest sideways, metres a second
        public const double Tall = 1.7,
            Low = 0.8; // his height, standing and sliding
        public const double WallTime = 1.75; // longest wall run, in seconds

        // The crowd on the run
        public const double SwingTime = 0.26,
            SpringTime = 0.3; // seconds a swing and a leap take
        public const double Riposte = 0.1; // seconds between a parry on the run and your cut
        public const double StrikeWide = 0.55,
            StrikeLong = 3.4; // half the width of a black swing, and how far in front of him the stones lift

        public const double FullCharge = 100;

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

        public const int PowerCount = 8,
            WeaponCount = 3;

        public static WeaponTuning Of(Weapon w) => weapons[(int)w];

        public static string NameOf(Power p) => powers[(int)p, 0];

        public static string TextOf(Power p) => powers[(int)p, 1];
    }
}
