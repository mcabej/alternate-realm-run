using System;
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
        public Realm Realm { get; private set; }
        public Course Course { get; private set; }
        public Runner You { get; private set; }
        public Health Health { get; private set; }
        public Tally Tally { get; private set; }
        public Moment Moment { get; private set; }
        public Reflexes Reflexes { get; private set; }
        public Cutter Cutter { get; private set; }
        public Duels Duels { get; private set; }
        public Crowd Crowd { get; private set; }
        public double Time;
        bool won;

        /// <summary>What you were paid for this gate, and what that was before going deeper made it more.</summary>
        public int Pay { get; private set; }
        public int BasePay { get; private set; }

        public Mode Mode =>
            Health.Dead ? Mode.Lose
            : won ? Mode.Win
            : Fight != null ? Mode.Fight
            : Mode.Run;
        public GateTuning Gate => Gates[Tier];
        public bool Active => Mode == Mode.Run || Mode == Mode.Fight;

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
            Enter(Health.Lives + 1);
        }

        void Enter(int lives)
        {
            Time = 0;
            won = false;
            tapLock = commit = wantParry = quiet = late = 0;
            Lunge = null;
            Fight = null;
            Moment = new Moment();
            Tally = new Tally(Gate, Gear);
            You = new Runner(Gear, Gate.Speed, Gate.Speed * (1 + Again * 0.07), Moment); // past the last gate it just keeps getting faster
            Health = new Health(lives, Gate, Gear, You, Tally, Moment);
            Realm = only ?? Realms.Behind(Tier);
            Course = Realm.Lay(new Visit(Gate, Depth, Tier == 0 && Depth == 1, Gear.Wanted()), chance);
            Reflexes = new Reflexes(Gate, Gear);
            Cutter = new Cutter(Course, You, Gear, Tally, Health, Moment);
            Duels = new Duels(Course, You, Gate, Reflexes, Cutter, Tally, Health, Moment);
            Crowd = new Crowd(Course, You, Gear, Duels);
        }

        int WorkOutPay()
        {
            BasePay = Gate.Worth / 5 * Tally.Fifths(Course.Crowd);
            return (int)(BasePay * PayTimes[Math.Min(PayTimes.Length, Depth) - 1] * (Gear.Has(Power.Greed) ? 2 : 1));
        }

        /// <summary>What this gate has taught you. Falling still teaches you something, more the further you got.</summary>
        public int Xp => (int)(Gate.Xp * (won ? 0.6 + Tally.Points(Course.Crowd) * 0.004 : 0.4 * Math.Min(1, You.D / Course.End)));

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
