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
    /// One trip through the gates, with no drawing in here. Steer with TargetX, call Jump, Slide, Tap and Flick, then Step.
    /// This file is what there is. Run.Step.cs is the running, Run.Fight.cs the fighting, and Run.Hall.cs builds what you run through.
    /// </summary>
    public sealed partial class Run
    {
        // The whole trip
        // Again: times you have gone past the last gate
        public int Tier;
        public readonly Weapon Weapon;
        public readonly Hunter Hunter;
        public int Depth = 1,
            Again,
            Pot;
        public readonly List<Power> Powers = new List<Power>();
        uint seed;

        // This gate
        // First: items before this one are behind you
        public Mode Mode;
        public double Time,
            End,
            Total;
        public int First;
        public List<Item> Items = new List<Item>();
        public readonly List<Pit> Pits = new List<Pit>();
        public readonly List<Deck> Decks = new List<Deck>();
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

        // The body
        public double D,
            X,
            Y,
            TargetX,
            UpSpeed,
            Speed,
            TopSpeed;
        public double SlideLeft,
            AirTime,
            WallTime,
            Safe,
            Slowed,
            Carry,
            Freeze; // Carry: being lifted out of a pit, up to this distance. Freeze: the short stop when a blow lands

        // Wall: -1 or 1 while running on one
        public bool Grounded;
        public int Wall;
        double wantJump;
        int airJumps,
            lastWall,
            ricochet;

        public GateTuning Gate => Gates[Tier];
        public WeaponTuning Hand => Of(Weapon);

        public bool Has(Power p) => Powers.Contains(p);

        public int MaxLives => Math.Max(1, Gate.Lives + Hunter.ExtraLives - (Has(Power.Greed) ? 1 : 0));
        public bool Active => Mode == Mode.Run || Mode == Mode.Fight;
        public double ChainTime => Gate.Hold * Hand.Hold;
        public bool Smashes => Hand.Smash || Has(Power.Smash);
        internal double Height => SlideLeft > 0 ? Low : Tall;
        internal double Reach => Hand.Reach + (Has(Power.Reach) ? 0.8 : 0);

        public Run(int tier, Weapon weapon, uint seed, Hunter hunter = null)
        {
            Tier = tier;
            Weapon = weapon;
            Hunter = hunter ?? new Hunter();
            this.seed = seed;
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
            Time = D = X = Y = TargetX = UpSpeed = 0;
            Speed = Gate.Speed;
            TopSpeed = Gate.Speed * (1 + Again * 0.07); // past the last gate it just keeps getting faster
            SlideLeft = AirTime = WallTime = Safe = Slowed = Carry = Freeze = wantJump = 0;
            Grounded = true;
            airJumps = Wall = lastWall = ricochet = 0;
            Lives = Math.Min(lives, MaxLives);
            Chain = BestChain = Cuts = Hits = Blows = Answered = Combos = 0;
            ChainLeft = Charge = 0;
            tapLock = commit = wantParry = quiet = late = lateTap = calm = 0;
            lastFight = "";
            SwingSide = 1;
            Lunge = null;
            Fight = null;
            mobSeed = seed;
            lastStriker = -99;
            Events.Clear();
            Items.Clear();
            Pits.Clear();
            Decks.Clear();
            Build();
        }

        // ---------- Chance. The same seed always gives the same hall ----------
        internal double Rand()
        {
            seed = unchecked(seed * 1664525u + 1013904223u);
            return seed / 4294967296.0;
        }

        double Between(double a, double b) => a + Rand() * (b - a);

        T Choose<T>(IReadOnlyList<T> list) => list[(int)Math.Floor(Rand() * list.Count)];

        internal void Say(EventKind kind) => Events.Add(new GameEvent { Kind = kind });

        // ---------- What you can do ----------
        public void Jump()
        {
            if (Active)
                wantJump = 0.14;
        }

        void TryJump()
        {
            if (Wall != 0)
            {
                lastWall = Wall;
                Wall = 0;
                UpSpeed = JumpSpeed * 0.95;
            }
            else if (Grounded || AirTime < 0.11)
            {
                UpSpeed = JumpSpeed;
                Grounded = false;
                AirTime = 1;
                SlideLeft = 0;
                airJumps = 0;
            }
            else if (Has(Power.Jump) && airJumps < 1)
            {
                UpSpeed = JumpSpeed * 0.95;
                airJumps++;
            }
            else
                return;
            wantJump = 0;
            Say(EventKind.Jump);
        }

        public void Slide()
        {
            if (!Active || Wall != 0)
                return;
            if (!Grounded)
                UpSpeed = Math.Min(UpSpeed, -24);
            // a slide starts with a burst of speed
            if (Mode == Mode.Run)
                Speed = Math.Max(Speed, TopSpeed * 1.22);
            SlideLeft = 0.62;
            Say(EventKind.Slide);
        }
    }
}
