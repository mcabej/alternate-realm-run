using System.Collections.Generic;
using static RealmRun.BlowKind;
using static RealmRun.FoeKind;

namespace RealmRun
{
    public enum FoeKind { Goon, Blade, Twin, Brute, King }

    /// <summary>A Cut can be parried. The others are red: jump a Low one, slide under a High one, step off a Slam.</summary>
    public enum BlowKind { Cut, Low, High, Slam }

    public enum ComboKind { Flurry, Launcher, Sweep, Shove, Sunder, Drain }

    public struct FoeTuning
    {
        public double Hp;    // what combos take off once he is broken
        public double Guard; // how much it takes to break him
        public double Size;  // how big he is drawn
        public FoeTuning(double hp, double guard, double size) { Hp = hp; Guard = guard; Size = size; }
    }

    /// <summary>One blow in an attack: what it is, and seconds since the one before. The gate's pace scales the seconds.</summary>
    public struct BlowPlan
    {
        public BlowKind Kind; public double After;
        public BlowPlan(BlowKind kind, double after) { Kind = kind; After = after; }
    }

    public sealed class KingMove
    {
        public BlowPlan[] Blows;
        public bool Far;    // he jumps away, sends waves down the hall and comes back with a leap. A Cut is a white wave: parry it back at him
        public bool Flurry; // parry every cut of it and his guard breaks on the spot
    }

    public sealed class ComboTuning
    {
        public string Name, Text; public int Price; // Price: coins, in the forge
        public string Keys;         // l, r, u and d. l and r may be swapped
        public double Damage, Sharp; // off the beat and on it
    }

    public static class FightTuning
    {
        static readonly FoeTuning[] foes = { new FoeTuning(2, 0, 0.95), new FoeTuning(3, 13, 1.08), new FoeTuning(3, 14, 1.02), new FoeTuning(6, 17, 1.35), new FoeTuning(18, 23, 1.55) };
        public static FoeTuning Of(FoeKind k) => foes[(int)k];

        static BlowPlan[] Blows(params (BlowKind kind, double after)[] list)
        {
            var made = new BlowPlan[list.Length]; for (int i = 0; i < list.Length; i++) made[i] = new BlowPlan(list[i].kind, list[i].after); return made;
        }

        static readonly BlowPlan[][][] moves =
        {
            new[] { Blows((Cut, 1.15)) },
            new[] { Blows((Cut, 1)), Blows((Cut, 1), (Cut, 0.62)), Blows((Cut, 1), (High, 0.95)) },
            new[] { Blows((Cut, 0.9), (Cut, 0.44), (Cut, 0.44)), Blows((Cut, 0.9), (Cut, 0.44), (Low, 0.95)), Blows((Cut, 0.9), (Cut, 0.44)) },
            new[] { Blows((Slam, 1.1), (Cut, 0.75)), Blows((Cut, 1.25), (Cut, 0.6)), Blows((Low, 1), (Slam, 0.95)), Blows((Cut, 1.05), (Low, 0.85), (Cut, 0.7)) },
        };
        public static BlowPlan[][] MovesOf(FoeKind k) => moves[(int)k];

        /// <summary>The blade's moves on the easiest gate: no red ones.</summary>
        public static readonly BlowPlan[][] EasyBlade = { moves[1][0], moves[1][1] };

        /// <summary>Whoever cuts in from the side: always one blow, and you can always parry it.</summary>
        public static readonly BlowPlan[] FromTheSide = Blows((Cut, 1.15));

        /// <summary>How the brute and the king answer when you hit a closed guard once too often: at once.</summary>
        public static readonly BlowPlan[][] Ripostes = { Blows((Cut, 0.62)), Blows((Cut, 0.62), (Cut, 0.5)) };

        /// <summary>The king has three stages and goes through each list in order, so you can learn him.</summary>
        public static readonly KingMove[][] King =
        {
            new[]
            {
                new KingMove { Blows = Blows((Cut, 0.95), (Cut, 0.55)) },
                new KingMove { Blows = Blows((Low, 0.95), (Cut, 0.8)) },
                new KingMove { Blows = Blows((Cut, 0.9), (Cut, 0.5), (Cut, 0.5)) },
                new KingMove { Blows = Blows((Slam, 1), (Cut, 0.75)) },
            },
            new[]
            {
                new KingMove { Far = true, Blows = Blows((Low, 1.35), (Cut, 0.7), (Low, 0.75), (Slam, 1.1)) },
                new KingMove { Blows = Blows((Cut, 0.85), (Cut, 0.46), (High, 0.8)) },
                new KingMove { Blows = Blows((Cut, 1.25), (Cut, 0.44), (Cut, 0.44)) },
                new KingMove { Far = true, Blows = Blows((Cut, 1.3), (High, 0.75), (Cut, 0.7), (Slam, 1.1)) },
                new KingMove { Blows = Blows((Slam, 0.95), (Cut, 0.7), (Cut, 0.46)) },
            },
            new[]
            {
                new KingMove { Flurry = true, Blows = Blows((Cut, 1.1), (Cut, 0.46), (Cut, 0.46), (Cut, 0.46), (Cut, 0.75)) },
                new KingMove { Blows = Blows((High, 0.85), (Low, 0.75), (Cut, 0.7)) },
                new KingMove { Far = true, Blows = Blows((High, 1.3), (Cut, 0.65), (Low, 0.75), (Slam, 1.1)) },
                new KingMove { Blows = Blows((Slam, 0.9), (Slam, 0.8), (Cut, 0.65)) },
                new KingMove { Blows = Blows((Cut, 0.8), (Cut, 0.44), (Low, 0.75), (Cut, 0.7)) },
            },
        };

        public const double WaveTime = 0.85, LeapTime = 0.62, AwayAt = 8.5; // seconds a wave takes to reach you, seconds he is in the air, and how far off he goes

        public static readonly ComboTuning[] Combos =
        {
            new ComboTuning { Name = "Flurry", Keys = "lrl", Damage = 3, Sharp = 4, Text = "fast cuts" },
            new ComboTuning { Name = "Launcher", Keys = "ddu", Damage = 4, Sharp = 6, Text = "hits hardest" },
            new ComboTuning { Name = "Sweep", Price = 600, Keys = "llr", Damage = 2, Sharp = 3, Text = "hits them all" },
            new ComboTuning { Name = "Shove", Price = 1000, Keys = "ud", Damage = 1, Sharp = 2, Text = "breaks the next one" },
            new ComboTuning { Name = "Sunder", Price = 3000, Keys = "dlr", Damage = 2, Sharp = 3, Text = "his guard stays cracked" },
            new ComboTuning { Name = "Drain", Price = 6000, Keys = "uud", Damage = 1, Sharp = 2, Text = "on the beat, a life back" },
        };
        public static ComboTuning Of(ComboKind k) => Combos[(int)k];

        public const double LateBy = 0.06;      // a parry still counts this long after the blow lands
        public const double Spoil = 0.48;       // tap this long before a blow, but outside the parry window, and the window shrinks. Do it twice and it is gone
        public const double OpenGood = 0.95, OpenPerfect = 1.35, OpenDodge = 1.15; // how long he stays open, in seconds
        public const double BeatTime = 0.42;    // seconds between combo flicks
        public const double BrokenTime = 2.8, BigBrokenTime = 2.2; // how long you have to start a combo, and on the brute or the king
        public const double Pressed = 1;        // scales a hit on the brute or the king while he winds up, whatever the weapon

        /// <summary>Who waits at the first and second stop, by how nasty the gate is.</summary>
        public static readonly FoeKind[][][][] Groups =
        {
            new[] { new[] { new[] { Goon, Blade, Goon } }, new[] { new[] { Goon, Brute, Goon }, new[] { Goon, Twin, Goon } } },
            new[] { new[] { new[] { Goon, Blade, Goon }, new[] { Goon, Twin, Goon } }, new[] { new[] { Goon, Brute, Blade }, new[] { Blade, Twin, Goon } } },
            new[] { new[] { new[] { Blade, Twin, Goon }, new[] { Goon, Brute, Goon } }, new[] { new[] { Blade, Brute, Goon }, new[] { Twin, Brute, Goon } } },
            new[] { new[] { new[] { Blade, Twin, Goon }, new[] { Blade, Brute, Goon } }, new[] { new[] { Twin, Brute, Blade }, new[] { Blade, Brute, Twin } } },
            new[] { new[] { new[] { Blade, Twin, Blade }, new[] { Blade, Brute, Twin } }, new[] { new[] { Twin, Brute, Twin }, new[] { Blade, Brute, Twin } } },
            new[] { new[] { new[] { Twin, Brute, Blade }, new[] { Twin, Brute, Twin } }, new[] { new[] { Brute, Twin, Brute }, new[] { Twin, Brute, Brute } } },
        };

        /// <summary>Who steps in as others fall.</summary>
        public static readonly FoeKind[][][] More =
        {
            new[] { new[] { Goon, Goon }, new[] { Goon, Blade } },
            new[] { new[] { Goon, Blade }, new[] { Goon, Twin } },
            new[] { new[] { Goon, Twin }, new[] { Goon, Blade, Goon } },
            new[] { new[] { Goon, Blade }, new[] { Goon, Twin, Goon } },
            new[] { new[] { Goon, Blade, Goon }, new[] { Blade, Goon, Twin } },
            new[] { new[] { Blade, Goon, Twin }, new[] { Twin, Blade, Goon, Blade } },
        };
    }
}
