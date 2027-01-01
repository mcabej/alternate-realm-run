using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RealmRun
{
    /// <summary>Every sound in the game. KingRoar is king_roar_1, king_roar_2 and so on in Resources/Sounds.</summary>
    public enum Cue
    {
        // The hero
        Step,
        Jump,
        Land,
        Slide,
        Wall,
        Kick,
        SwingSword,
        SwingHammer,
        SwingHook,
        HeroEffort,
        HeroHurt,
        Struck,
        Fall,

        // What a blow does
        Cut,
        CutPlate,
        Guard,
        Open,
        Slash,
        Beat,
        Combo,
        ComboSharp,
        Break,
        Parry,
        ParryPerfect,
        Clash,
        Miss,
        Dodge,

        // A blow on its way
        WindLight,
        WindBlade,
        WindHeavy,
        WindKing,
        Warn,
        Wave,
        Slam,
        Charge,

        // Who you fight
        GruntEffort,
        GruntDie,
        Bones,
        MinionHiss,
        MinionDie,
        BladeEffort,
        BladeDie,
        TwinEffort,
        TwinDie,
        BruteEffort,
        BruteHurt,
        BruteDie,
        GiantStep,
        KingEffort,
        KingHurt,
        KingRoar,
        KingBreath,
        KingDie,
        KingLand,

        // The hall
        Portal,
        Power,
        Life,
        Fight,
        KingComes,
        ChainLost,

        // The pages
        Tap,
        Choose,
        Locked,
        TakeSword,
        TakeHammer,
        TakeHook,
        Buy,
        Raise,
        Bank,
        Count,
    }

    /// <summary>What a sound belongs to. Loud moments push World, Moves and the music down, never the blows you have to answer.</summary>
    public enum Bus
    {
        Blows,
        Threats,
        Voices,
        Moves,
        World,
        Screens,
    }

    /// <summary>What goes on for as long as it is needed: loop_hall and so on.</summary>
    public enum Loop
    {
        Hall,
        Wind,
        Saw,
        Portal,
        Heart,
    }

    public sealed class CueTuning
    {
        public Bus Bus;
        public int Takes;
        public double Volume,
            Vary = 1.2; // decibels, and how much louder or quieter a take may come out
        public double Bend = 0.6; // how far a take may be pitched up or down, in semitones
        public double Gap = 0.05; // least seconds between two
        public double Duck,
            DuckTime = 0.3; // how far everything less important drops, in decibels, and how long it takes to come back
        public double Peak; // where its loudest moment is, in seconds. That is the moment the blow lands
    }

    /// <summary>The numbers that decide how the game sounds. Change these first.</summary>
    public static class Cues
    {
        static readonly Dictionary<Cue, CueTuning> all = new Dictionary<Cue, CueTuning>
        {
            [Cue.Step] = new CueTuning
            {
                Bus = Bus.Moves,
                Takes = 8,
                Gap = 0.09,
                Vary = 2,
            },
            [Cue.Jump] = new CueTuning { Bus = Bus.Moves, Takes = 3 },
            [Cue.Land] = new CueTuning
            {
                Bus = Bus.Moves,
                Takes = 3,
                Gap = 0.12,
            },
            [Cue.Slide] = new CueTuning
            {
                Bus = Bus.Moves,
                Takes = 3,
                Gap = 0.2,
            },
            [Cue.Wall] = new CueTuning
            {
                Bus = Bus.Moves,
                Takes = 2,
                Gap = 0.2,
            },
            [Cue.Kick] = new CueTuning { Bus = Bus.Moves, Takes = 2 },
            [Cue.SwingSword] = new CueTuning
            {
                Bus = Bus.Moves,
                Takes = 5,
                Gap = 0.07,
            },
            [Cue.SwingHammer] = new CueTuning
            {
                Bus = Bus.Moves,
                Takes = 3,
                Gap = 0.07,
            },
            [Cue.SwingHook] = new CueTuning
            {
                Bus = Bus.Moves,
                Takes = 3,
                Gap = 0.07,
            },
            [Cue.HeroEffort] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 5,
            },
            [Cue.HeroHurt] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 4,
                Gap = 0.5,
            },
            [Cue.Struck] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 3,
                Gap = 0.2,
                Duck = -9,
                DuckTime = 0.55,
            },
            [Cue.Fall] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 1,
                Duck = -12,
                DuckTime = 1.2,
                Bend = 0,
            },

            [Cue.Cut] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 7,
                Gap = 0.045,
                Duck = -1.5,
                DuckTime = 0.12,
            },
            [Cue.CutPlate] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 3,
                Duck = -2,
                DuckTime = 0.15,
            },
            [Cue.Guard] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 5,
                Gap = 0.06,
            },
            [Cue.Open] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 5,
                Gap = 0.06,
                Duck = -2,
                DuckTime = 0.15,
            },
            [Cue.Slash] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 5,
                Duck = -3,
                DuckTime = 0.2,
            },
            [Cue.Beat] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 3,
                Bend = 0,
            },
            [Cue.Combo] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 2,
                Duck = -6,
                DuckTime = 0.45,
            },
            [Cue.ComboSharp] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 2,
                Duck = -8,
                DuckTime = 0.6,
            },
            [Cue.Break] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 2,
                Volume = -1,
                Duck = -8,
                DuckTime = 0.6,
            },
            [Cue.Parry] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 6,
                Duck = -4,
                DuckTime = 0.25,
            },
            [Cue.ParryPerfect] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 4,
                Duck = -9,
                DuckTime = 0.5,
                Bend = 0.3,
            },
            [Cue.Clash] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 3,
                Duck = -4,
                DuckTime = 0.3,
            },
            [Cue.Miss] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 3,
                Gap = 0.15,
            },
            [Cue.Dodge] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 3,
                Duck = -3,
                DuckTime = 0.3,
            },

            [Cue.WindLight] = new CueTuning
            {
                Bus = Bus.Threats,
                Takes = 4,
                Peak = 0.20,
                Gap = 0,
            },
            [Cue.WindBlade] = new CueTuning
            {
                Bus = Bus.Threats,
                Takes = 4,
                Peak = 0.24,
                Gap = 0,
            },
            [Cue.WindHeavy] = new CueTuning
            {
                Bus = Bus.Threats,
                Takes = 4,
                Peak = 0.30,
                Gap = 0,
            },
            [Cue.WindKing] = new CueTuning
            {
                Bus = Bus.Threats,
                Takes = 4,
                Peak = 0.30,
                Gap = 0,
            },
            [Cue.Warn] = new CueTuning
            {
                Bus = Bus.Threats,
                Takes = 3,
                Peak = 0.50,
                Gap = 0,
                Bend = 0,
                Duck = -5,
                DuckTime = 0.7,
            },
            [Cue.Wave] = new CueTuning
            {
                Bus = Bus.Threats,
                Takes = 2,
                Peak = 0.55,
                Gap = 0,
                Bend = 0.3,
                Duck = -3,
                DuckTime = 0.6,
            },
            [Cue.Slam] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 3,
                Volume = -2,
                Gap = 0.2,
                Duck = -8,
                DuckTime = 0.6,
            },
            [Cue.Charge] = new CueTuning
            {
                Bus = Bus.Threats,
                Takes = 2,
                Gap = 0.4,
            },

            [Cue.GruntEffort] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 1.2,
                Bend = 1,
            },
            [Cue.GruntDie] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 5,
                Gap = 0.28,
                Bend = 1.2,
                Vary = 2.5,
            },
            [Cue.Bones] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 0.12,
                Bend = 1,
            },
            [Cue.MinionHiss] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 2,
                Gap = 0.9,
                Bend = 1,
            },
            [Cue.MinionDie] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 0.15,
                Bend = 1,
            },
            [Cue.BladeEffort] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 4,
                Gap = 0.9,
            },
            [Cue.BladeDie] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 0.3,
            },
            [Cue.TwinEffort] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 0.8,
            },
            [Cue.TwinDie] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 2,
                Gap = 0.3,
            },
            [Cue.BruteEffort] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 4,
                Gap = 1.1,
            },
            [Cue.BruteHurt] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 1.4,
            },
            [Cue.BruteDie] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 1,
                Duck = -8,
                DuckTime = 1,
            },
            [Cue.GiantStep] = new CueTuning
            {
                Bus = Bus.World,
                Takes = 4,
                Gap = 0.3,
            },
            [Cue.KingEffort] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 5,
                Gap = 1.2,
                Bend = 0.4,
            },
            [Cue.KingHurt] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 1.8,
                Bend = 0.4,
            },
            [Cue.KingRoar] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 2,
                Bend = 0.3,
                Duck = -8,
                DuckTime = 1.6,
            },
            [Cue.KingBreath] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 2,
                Gap = 7,
                Bend = 0.4,
            },
            [Cue.KingDie] = new CueTuning
            {
                Bus = Bus.Voices,
                Takes = 1,
                Bend = 0,
                Duck = -14,
                DuckTime = 2.5,
            },
            [Cue.KingLand] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 2,
                Volume = -1,
                Gap = 0.3,
                Duck = -10,
                DuckTime = 0.8,
            },

            [Cue.Portal] = new CueTuning
            {
                Bus = Bus.World,
                Takes = 2,
                Peak = 0.90,
                Gap = 0.5,
                Duck = -4,
                DuckTime = 0.8,
            },
            [Cue.Power] = new CueTuning
            {
                Bus = Bus.World,
                Takes = 2,
                Bend = 0,
            },
            [Cue.Life] = new CueTuning
            {
                Bus = Bus.World,
                Takes = 1,
                Bend = 0,
                Gap = 0.5,
            },
            [Cue.Fight] = new CueTuning
            {
                Bus = Bus.World,
                Takes = 2,
                Duck = -5,
                DuckTime = 0.8,
            },
            [Cue.KingComes] = new CueTuning
            {
                Bus = Bus.Blows,
                Takes = 1,
                Bend = 0,
                Duck = -12,
                DuckTime = 1.2,
            },
            [Cue.ChainLost] = new CueTuning
            {
                Bus = Bus.World,
                Takes = 1,
                Gap = 0.5,
            },

            [Cue.Tap] = new CueTuning
            {
                Bus = Bus.Screens,
                Takes = 3,
                Bend = 0.3,
                Gap = 0.04,
            },
            [Cue.Choose] = new CueTuning
            {
                Bus = Bus.Screens,
                Takes = 2,
                Bend = 0.3,
            },
            [Cue.Locked] = new CueTuning { Bus = Bus.Screens, Takes = 1 },
            [Cue.TakeSword] = new CueTuning
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0.3,
            },
            [Cue.TakeHammer] = new CueTuning
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0.3,
            },
            [Cue.TakeHook] = new CueTuning
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0.3,
            },
            [Cue.Buy] = new CueTuning
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0,
            },
            [Cue.Raise] = new CueTuning
            {
                Bus = Bus.Screens,
                Takes = 2,
                Bend = 0.3,
            },
            [Cue.Bank] = new CueTuning
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0,
            },
            [Cue.Count] = new CueTuning
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0,
            },
        };

        /// <summary>Everything, and what loops, in decibels. A whole run comes out near -18 LUFS, which is right for a phone, with room left for the loudest blow.</summary>
        public const double Master = -2.5,
            LoopMix = -2.5;

        /// <summary>How loud each bus is, in decibels.</summary>
        public static readonly double[] Mix = { 0, 0, -1, -2, -1, 0 };

        /// <summary>How much of a duck each bus takes. Blows and threats never move: you play by them.</summary>
        public static readonly double[] Gives = { 0, 0, 0.25, 0.7, 1, 0 };

        /// <summary>The same for the music, and for what loops.</summary>
        public const double MusicGives = 0.55,
            LoopsGive = 1;

        public static readonly Cue[] All = (Cue[])Enum.GetValues(typeof(Cue));

        public static CueTuning Of(Cue c) => all[c];

        static readonly string[] names = All.Select(c => Name(c.ToString())).ToArray();

        static string Name(string s)
        {
            var b = new StringBuilder();
            foreach (char c in s)
            {
                if (char.IsUpper(c) && b.Length > 0)
                    b.Append('_');
                b.Append(char.ToLowerInvariant(c));
            }
            return b.ToString();
        }

        /// <summary>The file a take is in, without its ending. Takes count from 0.</summary>
        public static string File(Cue c, int take) => names[(int)c] + "_" + (take + 1);

        public static string File(Loop l) => "loop_" + Name(l.ToString());

        public static double Gain(double decibels) => Math.Pow(10, decibels / 20);
    }
}
