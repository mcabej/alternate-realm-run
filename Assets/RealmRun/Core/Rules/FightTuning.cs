using static RealmRun.BlowKind;

namespace RealmRun
{
    public enum FoeKind
    {
        Goon,
        Blade,
        Twin,
        Brute,
        King,
    }

    /// <summary>A Cut can be parried. The others are red: jump a Low one, slide under a High one, step off a Slam.</summary>
    public enum BlowKind
    {
        Cut,
        Low,
        High,
        Slam,
    }

    public struct FoeTuning
    {
        public double Hp; // what combos take off once he is broken
        public double Guard; // how much it takes to break him
        public double Size; // how big he is drawn

        public FoeTuning(double hp, double guard, double size)
        {
            Hp = hp;
            Guard = guard;
            Size = size;
        }
    }

    /// <summary>One blow in an attack: what it is, and seconds since the one before. The gate's pace scales the seconds.</summary>
    public struct BlowPlan
    {
        public BlowKind Kind;
        public double After;

        public BlowPlan(BlowKind kind, double after)
        {
            Kind = kind;
            After = after;
        }
    }

    public static partial class FightTuning
    {
        static readonly FoeTuning[] foes =
        {
            new FoeTuning(2, 0, 0.95),
            new FoeTuning(3, 13, 1.08),
            new FoeTuning(3, 14, 1.02),
            new FoeTuning(6, 17, 1.35),
            new FoeTuning(18, 23, 1.55),
        };

        public static FoeTuning Of(FoeKind k) => foes[(int)k];

        static BlowPlan[] Blows(params (BlowKind kind, double after)[] list)
        {
            var made = new BlowPlan[list.Length];
            for (int i = 0; i < list.Length; i++)
                made[i] = new BlowPlan(list[i].kind, list[i].after);
            return made;
        }

        static readonly BlowPlan[][][] moves =
        {
            new[] { Blows((Cut, 1.15)) },
            new[] { Blows((Cut, 1)), Blows((Cut, 1), (Cut, 0.62)), Blows((Cut, 1), (High, 0.95)) },
            new[]
            {
                Blows((Cut, 0.9), (Cut, 0.44), (Cut, 0.44)),
                Blows((Cut, 0.9), (Cut, 0.44), (Low, 0.95)),
                Blows((Cut, 0.9), (Cut, 0.44)),
            },
            new[]
            {
                Blows((Slam, 1.1), (Cut, 0.75)),
                Blows((Cut, 1.25), (Cut, 0.6)),
                Blows((Low, 1), (Slam, 0.95)),
                Blows((Cut, 1.05), (Low, 0.85), (Cut, 0.7)),
            },
        };

        public static BlowPlan[][] MovesOf(FoeKind k) => moves[(int)k];

        /// <summary>The blade's moves on the easiest gate: no red ones.</summary>
        public static readonly BlowPlan[][] EasyBlade = { moves[1][0], moves[1][1] };

        /// <summary>Whoever cuts in from the side: always one blow, and you can always parry it.</summary>
        public static readonly BlowPlan[] FromTheSide = Blows((Cut, 1.15));

        /// <summary>How the brute and the king answer when you hit a closed guard once too often: at once.</summary>
        public static readonly BlowPlan[][] Ripostes = { Blows((Cut, 0.62)), Blows((Cut, 0.62), (Cut, 0.5)) };

        public const double WaveTime = 0.85,
            LeapTime = 0.62,
            AwayAt = 8.5; // seconds a wave takes to reach you, seconds he is in the air, and how far off he goes

        public static ComboTuning Of(ComboKind k) => Combos[(int)k];

        public const double LateBy = 0.06; // a parry still counts this long after the blow lands
        public const double Spoil = 0.48; // tap this long before a blow, but outside the parry window, and the window shrinks. Do it twice and it is gone
        public const double OpenGood = 0.95,
            OpenPerfect = 1.35,
            OpenDodge = 1.15; // how long he stays open, in seconds
        public const double BeatTime = 0.42; // seconds between combo flicks
        public const double BrokenTime = 2.8,
            BigBrokenTime = 2.2; // how long you have to start a combo, and on the brute or the king
        public const double Pressed = 1; // scales a hit on the brute or the king while he winds up, whatever the weapon
    }
}
