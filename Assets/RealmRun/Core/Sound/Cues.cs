using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>The sounds every realm can use, and how each of them is played.</summary>
    public static class Cues
    {
        // The hero
        public static readonly Cue Step = new Cue("Step")
            {
                Bus = Bus.Moves,
                Takes = 8,
                Gap = 0.09,
                Vary = 2,
            },
            Jump = new Cue("Jump") { Bus = Bus.Moves, Takes = 3 },
            Land = new Cue("Land")
            {
                Bus = Bus.Moves,
                Takes = 3,
                Gap = 0.12,
            },
            Slide = new Cue("Slide")
            {
                Bus = Bus.Moves,
                Takes = 3,
                Gap = 0.2,
            },
            Wall = new Cue("Wall")
            {
                Bus = Bus.Moves,
                Takes = 2,
                Gap = 0.2,
            },
            Kick = new Cue("Kick") { Bus = Bus.Moves, Takes = 2 },
            SwingSword = new Cue("SwingSword")
            {
                Bus = Bus.Moves,
                Takes = 5,
                Gap = 0.07,
            },
            SwingHammer = new Cue("SwingHammer")
            {
                Bus = Bus.Moves,
                Takes = 3,
                Gap = 0.07,
            },
            SwingHook = new Cue("SwingHook")
            {
                Bus = Bus.Moves,
                Takes = 3,
                Gap = 0.07,
            },
            HeroEffort = new Cue("HeroEffort")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 5,
            },
            HeroHurt = new Cue("HeroHurt")
            {
                Bus = Bus.Voices,
                Takes = 4,
                Gap = 0.5,
            },
            Struck = new Cue("Struck")
            {
                Bus = Bus.Blows,
                Takes = 3,
                Gap = 0.2,
                Duck = -9,
                DuckTime = 0.55,
            },
            Fall = new Cue("Fall")
            {
                Bus = Bus.Blows,
                Takes = 1,
                Duck = -12,
                DuckTime = 1.2,
                Bend = 0,
            };

        // What a blow does
        public static readonly Cue Cut = new Cue("Cut")
            {
                Bus = Bus.Blows,
                Takes = 7,
                Gap = 0.045,
                Duck = -1.5,
                DuckTime = 0.12,
            },
            CutPlate = new Cue("CutPlate")
            {
                Bus = Bus.Blows,
                Takes = 3,
                Duck = -2,
                DuckTime = 0.15,
            },
            Guard = new Cue("Guard")
            {
                Bus = Bus.Blows,
                Takes = 5,
                Gap = 0.06,
            },
            Open = new Cue("Open")
            {
                Bus = Bus.Blows,
                Takes = 5,
                Gap = 0.06,
                Duck = -2,
                DuckTime = 0.15,
            },
            Slash = new Cue("Slash")
            {
                Bus = Bus.Blows,
                Takes = 5,
                Duck = -3,
                DuckTime = 0.2,
            },
            Beat = new Cue("Beat")
            {
                Bus = Bus.Blows,
                Takes = 3,
                Bend = 0,
            },
            Combo = new Cue("Combo")
            {
                Bus = Bus.Blows,
                Takes = 2,
                Duck = -6,
                DuckTime = 0.45,
            },
            ComboSharp = new Cue("ComboSharp")
            {
                Bus = Bus.Blows,
                Takes = 2,
                Duck = -8,
                DuckTime = 0.6,
            },
            Break = new Cue("Break")
            {
                Bus = Bus.Blows,
                Takes = 2,
                Volume = -1,
                Duck = -8,
                DuckTime = 0.6,
            },
            Parry = new Cue("Parry")
            {
                Bus = Bus.Blows,
                Takes = 6,
                Duck = -4,
                DuckTime = 0.25,
            },
            ParryPerfect = new Cue("ParryPerfect")
            {
                Bus = Bus.Blows,
                Takes = 4,
                Duck = -9,
                DuckTime = 0.5,
                Bend = 0.3,
            },
            Clash = new Cue("Clash")
            {
                Bus = Bus.Blows,
                Takes = 3,
                Duck = -4,
                DuckTime = 0.3,
            },
            Ring = new Cue("Ring")
            {
                Bus = Bus.Blows,
                Takes = 3,
                Vary = 1,
                Bend = 0,
            },
            RingLong = new Cue("RingLong")
            {
                Bus = Bus.Blows,
                Takes = 2,
                Vary = 1,
                Bend = 0,
            },
            Miss = new Cue("Miss")
            {
                Bus = Bus.Blows,
                Takes = 3,
                Gap = 0.15,
            },
            Dodge = new Cue("Dodge")
            {
                Bus = Bus.Blows,
                Takes = 3,
                Duck = -3,
                DuckTime = 0.3,
            };

        // A blow on its way
        public static readonly Cue WindLight = new Cue("WindLight")
            {
                Bus = Bus.Threats,
                Takes = 4,
                Peak = 0.20,
                Gap = 0,
            },
            WindBlade = new Cue("WindBlade")
            {
                Bus = Bus.Threats,
                Takes = 4,
                Peak = 0.24,
                Gap = 0,
            },
            WindHeavy = new Cue("WindHeavy")
            {
                Bus = Bus.Threats,
                Takes = 4,
                Peak = 0.30,
                Gap = 0,
            },
            Warn = new Cue("Warn")
            {
                Bus = Bus.Threats,
                Takes = 3,
                Peak = 0.50,
                Gap = 0,
                Bend = 0,
                Duck = -5,
                DuckTime = 0.7,
            },
            Wave = new Cue("Wave")
            {
                Bus = Bus.Threats,
                Takes = 2,
                Peak = 0.55,
                Gap = 0,
                Bend = 0.3,
                Duck = -3,
                DuckTime = 0.6,
            },
            Slam = new Cue("Slam")
            {
                Bus = Bus.Blows,
                Takes = 3,
                Volume = -2,
                Gap = 0.2,
                Duck = -8,
                DuckTime = 0.6,
            },
            Charge = new Cue("Charge")
            {
                Bus = Bus.Threats,
                Takes = 2,
                Gap = 0.4,
            };

        // Who you fight
        public static readonly Cue GruntEffort = new Cue("GruntEffort")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 1.2,
                Bend = 1,
            },
            GruntDie = new Cue("GruntDie")
            {
                Bus = Bus.Voices,
                Takes = 5,
                Gap = 0.28,
                Bend = 1.2,
                Vary = 2.5,
            },
            Bones = new Cue("Bones")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 0.12,
                Bend = 1,
            },
            MinionHiss = new Cue("MinionHiss")
            {
                Bus = Bus.Voices,
                Takes = 2,
                Gap = 0.9,
                Bend = 1,
            },
            MinionDie = new Cue("MinionDie")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 0.15,
                Bend = 1,
            },
            BladeEffort = new Cue("BladeEffort")
            {
                Bus = Bus.Voices,
                Takes = 4,
                Gap = 0.9,
            },
            BladeDie = new Cue("BladeDie")
            {
                Bus = Bus.Voices,
                Takes = 3,
                Gap = 0.3,
            },
            GiantStep = new Cue("GiantStep")
            {
                Bus = Bus.World,
                Takes = 4,
                Gap = 0.3,
            };

        // The hall
        public static readonly Cue Portal = new Cue("Portal")
            {
                Bus = Bus.World,
                Takes = 2,
                Peak = 0.90,
                Gap = 0.5,
                Duck = -4,
                DuckTime = 0.8,
            },
            Power = new Cue("Power")
            {
                Bus = Bus.World,
                Takes = 2,
                Bend = 0,
            },
            Life = new Cue("Life")
            {
                Bus = Bus.World,
                Takes = 1,
                Bend = 0,
                Gap = 0.5,
            },
            Fight = new Cue("Fight")
            {
                Bus = Bus.World,
                Takes = 2,
                Duck = -5,
                DuckTime = 0.8,
            },
            ChainLost = new Cue("ChainLost")
            {
                Bus = Bus.World,
                Takes = 1,
                Gap = 0.5,
            };

        // The pages
        public static readonly Cue Tap = new Cue("Tap")
            {
                Bus = Bus.Screens,
                Takes = 3,
                Bend = 0.3,
                Gap = 0.04,
            },
            Choose = new Cue("Choose")
            {
                Bus = Bus.Screens,
                Takes = 2,
                Bend = 0.3,
            },
            Locked = new Cue("Locked") { Bus = Bus.Screens, Takes = 1 },
            TakeSword = new Cue("TakeSword")
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0.3,
            },
            TakeHammer = new Cue("TakeHammer")
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0.3,
            },
            TakeHook = new Cue("TakeHook")
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0.3,
            },
            Buy = new Cue("Buy")
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0,
            },
            Raise = new Cue("Raise")
            {
                Bus = Bus.Screens,
                Takes = 2,
                Bend = 0.3,
            },
            Bank = new Cue("Bank")
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0,
            },
            Count = new Cue("Count")
            {
                Bus = Bus.Screens,
                Takes = 1,
                Bend = 0,
            };

        public static readonly IReadOnlyList<Cue> All = new[]
        {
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
            Ring,
            RingLong,
            Miss,
            Dodge,
            WindLight,
            WindBlade,
            WindHeavy,
            Warn,
            Wave,
            Slam,
            Charge,
            GruntEffort,
            GruntDie,
            Bones,
            MinionHiss,
            MinionDie,
            BladeEffort,
            BladeDie,
            GiantStep,
            Portal,
            Power,
            Life,
            Fight,
            ChainLost,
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
        };
    }
}
