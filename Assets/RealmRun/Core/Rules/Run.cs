using System;
using System.Collections.Generic;
using static RealmRun.Tuning;

namespace RealmRun
{
    public enum Mode
    {
        Run,
        Fight,
        Win,
        Lose,
    }

    /// <summary>
    /// One trip through the gates, with no drawing in here. Steer with You.TargetX, call Jump, Slide, Tap and Flick, then Step.
    /// This file is what there is. Run.Step.cs is the running and Run.Fight.cs the fighting.
    /// </summary>
    public sealed partial class Run
    {
        // The whole trip
        // Again: times you have gone past the last gate
        public int Tier;
        public readonly Gear Gear;
        public int Depth = 1,
            Again,
            Pot;
        readonly Chance chance;
        readonly Realm only;

        // This gate
        // First: items on the course before this one are behind you
        public Realm Realm { get; private set; }
        public Course Course { get; private set; }
        public Mode Mode;
        public double Time;
        public int First;
        public readonly List<GameEvent> Events = new List<GameEvent>();
        public int Lives,
            Chain,
            BestChain,
            Cuts,
            Hits,
            Blows,
            Answered,
            Combos,
            Pay,
            BasePay;
        public string Why; // what the last thing that hurt you has to say, for the end screen
        public double ChainLeft,
            Charge;

        public Runner You { get; private set; }
        public double Safe,
            Slowed,
            Freeze; // Freeze: the short stop when a blow lands
        int ricochet;

        public GateTuning Gate => Gates[Tier];
        public int MaxLives => Math.Max(1, Gate.Lives + Gear.Hunter.ExtraLives - (Gear.Has(Power.Greed) ? 1 : 0));
        public bool Active => Mode == Mode.Run || Mode == Mode.Fight;
        public double ChainTime => Gate.Hold * Gear.Hand.Hold;

        /// <summary>only: the realm every gate leads to. Leave it out and each leads to its own.</summary>
        public Run(int tier, Weapon weapon, uint seed, Hunter hunter = null, Realm only = null)
        {
            Tier = tier;
            Gear = new Gear(weapon, hunter ?? new Hunter());
            this.only = only;
            chance = new Chance(seed);
            Enter(99);
        }

        /// <summary>On to a harder gate with one life back. Fall there and the whole pot is lost.</summary>
        public void GoDeeper()
        {
            Depth++;
            if (Tier < Gates.Length - 1)
                Tier++;
            else
                Again++;
            Enter(Lives + 1);
        }

        void Enter(int lives)
        {
            Mode = Mode.Run;
            Time = Safe = Slowed = Freeze = 0;
            ricochet = 0;
            You = new Runner(Gear, Gate.Speed, Gate.Speed * (1 + Again * 0.07), Events); // past the last gate it just keeps getting faster
            Lives = Math.Min(lives, MaxLives);
            Chain = BestChain = Cuts = Hits = Blows = Answered = Combos = 0;
            ChainLeft = Charge = 0;
            tapLock = commit = wantParry = quiet = late = lateTap = calm = 0;
            SwingSide = 1;
            Lunge = null;
            Fight = null;
            Events.Clear();
            First = 0;
            Realm = only ?? Realms.Behind(Tier);
            Course = Realm.Lay(new Visit(Gate, Depth, Tier == 0 && Depth == 1, Gear.Wanted()), chance);
        }

        internal void Say(EventKind kind) => Events.Add(new GameEvent { Kind = kind });

        // ---------- What you can do ----------
        public void Jump()
        {
            if (Active)
                You.Jump();
        }

        public void Slide()
        {
            if (Active)
                You.Slide(Mode == Mode.Run);
        }
    }
}
