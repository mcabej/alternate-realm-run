using System.Collections.Generic;
using static RealmRun.BlowKind;
using static RealmRun.FoeKind;

namespace RealmRun
{
    public enum FoeKind { Goon, Blade, Twin, Brute, King }

    /// <summary>A Cut can be parried. The others are red: jump a Low one, slide under a High one, step off a Slam.</summary>
    public enum BlowKind { Cut, Low, High, Slam }

    public enum ComboKind { Flurry, Launcher, Sweep, Shove }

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
        public bool Far;    // he jumps away, sends waves down the hall and comes back with a leap
        public bool Flurry; // parry every cut of it and his guard breaks on the spot
    }

    public sealed class ComboTuning
    {
        public string Name, Text;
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
            new[] { Blows((Slam, 1.35)), Blows((Cut, 1.55)), Blows((Low, 1.2), (Slam, 1.1)), Blows((Cut, 1.35), (Cut, 1)) },
        };
        public static BlowPlan[][] MovesOf(FoeKind k) => moves[(int)k];

        /// <summary>The blade's moves on the easiest gate: no red ones.</summary>
        public static readonly BlowPlan[][] EasyBlade = { moves[1][0], moves[1][1] };

        /// <summary>Whoever cuts in from the side: always one blow, and you can always parry it.</summary>
        public static readonly BlowPlan[] FromTheSide = Blows((Cut, 1.15));

        /// <summary>The king has three stages and goes through each list in order, so you can learn him.</summary>
        public static readonly KingMove[][] King =
        {
            new[]
            {
                new KingMove { Blows = Blows((Cut, 1.1), (Cut, 0.62)) },
                new KingMove { Blows = Blows((Low, 1.1), (Cut, 0.9)) },
                new KingMove { Blows = Blows((Cut, 1), (Cut, 0.6), (Cut, 0.46)) },
                new KingMove { Blows = Blows((Slam, 1.25)) },
            },
            new[]
            {
                new KingMove { Far = true, Blows = Blows((Low, 1.75), (Low, 0.95), (Slam, 1.35)) },
                new KingMove { Blows = Blows((Cut, 1), (Cut, 0.5), (High, 0.95)) },
                new KingMove { Blows = Blows((Cut, 1.6), (Cut, 0.46)) },
                new KingMove { Far = true, Blows = Blows((Low, 1.65), (High, 0.9), (Low, 0.95), (Slam, 1.3)) },
                new KingMove { Blows = Blows((Slam, 1.1), (Cut, 0.8)) },
            },
            new[]
            {
                new KingMove { Flurry = true, Blows = Blows((Cut, 1.3), (Cut, 0.5), (Cut, 0.5), (Cut, 0.5), (Cut, 0.85)) },
                new KingMove { Far = true, Blows = Blows((High, 1.6), (Low, 0.9), (High, 0.9), (Slam, 1.25)) },
                new KingMove { Blows = Blows((High, 1), (Low, 0.9), (Cut, 0.85)) },
                new KingMove { Blows = Blows((Slam, 1.05), (Slam, 0.85)) },
            },
        };

        public const double WaveTime = 0.85, LeapTime = 0.62, AwayAt = 8.5; // seconds a wave takes to reach you, seconds he is in the air, and how far off he goes

        public static readonly ComboTuning[] Combos =
        {
            new ComboTuning { Name = "Flurry", Keys = "lrl", Damage = 3, Sharp = 4, Text = "fast cuts" },
            new ComboTuning { Name = "Launcher", Keys = "ddu", Damage = 4, Sharp = 6, Text = "hits hardest" },
            new ComboTuning { Name = "Sweep", Keys = "llr", Damage = 2, Sharp = 3, Text = "hits them all" },
            new ComboTuning { Name = "Shove", Keys = "ud", Damage = 1, Sharp = 2, Text = "breaks the next one" },
        };
        public static ComboTuning Of(ComboKind k) => Combos[(int)k];

        public const double LateBy = 0.06;      // a parry still counts this long after the blow lands
        public const double Spoil = 0.48;       // tap this long before a blow, but outside the parry window, and the window shrinks. Do it twice and it is gone
        public const double OpenGood = 0.95, OpenPerfect = 1.35, OpenDodge = 1.15; // how long he stays open, in seconds
        public const double BeatTime = 0.42;    // seconds between combo flicks
        public const double BrokenTime = 2.8;   // how long you have to start a combo

        /// <summary>Who waits at the first and second stop, by how nasty the gate is.</summary>
        public static readonly FoeKind[][][][] Groups =
        {
            new[] { new[] { new[] { Goon, Blade, Goon } }, new[] { new[] { Goon, Brute, Goon }, new[] { Goon, Twin, Goon } } },
            new[] { new[] { new[] { Goon, Blade, Goon }, new[] { Goon, Twin, Goon } }, new[] { new[] { Goon, Brute, Blade }, new[] { Blade, Twin, Goon } } },
            new[] { new[] { new[] { Blade, Twin, Goon }, new[] { Goon, Brute, Goon } }, new[] { new[] { Blade, Brute, Goon }, new[] { Twin, Brute, Goon } } },
            new[] { new[] { new[] { Blade, Twin, Goon }, new[] { Blade, Brute, Goon } }, new[] { new[] { Twin, Brute, Blade }, new[] { Blade, Brute, Twin } } },
        };

        /// <summary>Who steps in as others fall.</summary>
        public static readonly FoeKind[][][] More =
        {
            new[] { new[] { Goon, Goon }, new[] { Goon, Blade } },
            new[] { new[] { Goon, Blade }, new[] { Goon, Twin } },
            new[] { new[] { Goon, Twin }, new[] { Goon, Blade, Goon } },
            new[] { new[] { Goon, Blade }, new[] { Goon, Twin, Goon } },
        };
    }
}
