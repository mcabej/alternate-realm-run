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
    /// </summary>
    public sealed class Run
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
        internal Cutter Cutter { get; private set; }
        public Duels Duels { get; private set; }
        Reflexes reflexes;
        internal Crowd Crowd { get; private set; }
        Melee melee;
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
        public Fight Fight => melee?.Fight;
        public GateTuning Gate { get; private set; }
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
            Gate = GateAt(Tier);
            Time = 0;
            won = false;
            melee = null;
            Moment = new Moment();
            Tally = new Tally(Gate, Gear);
            Realm = only ?? Realms.Behind(Tier);
            You = new Runner(Gear, Gate.Speed, Gate.Speed * (1 + Again * 0.07), Moment, Realm.Walled); // past the last gate it just keeps getting faster
            Health = new Health(lives, Gate, Gear, You, Tally, Moment);
            Course = Realm.Lay(new Visit(Gate, Depth, Tier == 0 && Depth == 1, Gear.Wanted(), Gear.Hunter.Told), chance);
            reflexes = new Reflexes(Gate, Gear);
            Cutter = new Cutter(Course, You, Gear, Tally, Health, Moment);
            Duels = new Duels(Course, You, Gate, reflexes, Cutter, Tally, Health, Moment);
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

        public void Tap()
        {
            if (Mode == Mode.Run)
                Duels.Tap();
            else if (Mode == Mode.Fight)
                melee.Tap();
        }

        /// <summary>A flick of a combo: l, r, u or d.</summary>
        public void Flick(char way)
        {
            if (Mode == Mode.Fight)
                melee.Flick(way);
        }

        // ---------- One tick ----------
        public void Step(double dt)
        {
            if (Moment.Freeze > 0)
            {
                Moment.Freeze -= dt;
                return;
            }
            if (!Active)
                return;
            Time += dt;
            Health.Pass(dt);
            Duels.Pass(dt);
            if (Mode == Mode.Fight)
            {
                Land(You.Stand(Course, dt));
                melee.Step(dt);
                if (melee.Over)
                    EndFight();
                return;
            }
            if (Tally.DropsChain(dt))
                Moment.Say(EventKind.Drop);
            Land(You.Run(Course, You.TopSpeed * Tally.Haste * Health.Pace, dt));
            Meet(dt);
        }

        void Land(Footing footing)
        {
            if (footing == Footing.Fell)
                Health.LoseLife("You fell down a pit.");
            if (footing == Footing.Lifted)
                Health.Protect(0.7);
        }

        void Meet(double dt)
        {
            Course.Pass(You.D);
            for (int n = Course.First; n < Course.Items.Count; n++)
            {
                var i = Course.Items[n];
                if (i.D - You.D > 60)
                    break;
                if (i.Done)
                    continue;
                Health.Facing = i;
                if (Course.Asleep || !(i is Mob m) || Crowd.Act(m, dt))
                    i.Meet(this, i.D - You.D, Math.Abs(i.X - You.X), dt);
                Health.Facing = null;
                if (Mode != Mode.Run)
                    return;
            }
        }

        internal void Gain(Power p)
        {
            Gear.Powers.Add(p);
            Health.Limit();
            Moment.Add(new GameEvent { Kind = EventKind.Power, Power = p });
        }

        // ---------- Fights ----------
        // How much of their guard the next ones you meet have lost already, 0 to 1
        double FirstStrike => Tally.Charge / FullCharge * Gate.First;
        public string FirstStrikeWords => Fight != null ? "" : $"First strike {Math.Floor(FirstStrike * 100 + 0.5)}%";

        internal void StartFight(Arena arena)
        {
            double share = FirstStrike;
            Tally.Charge = 0;
            arena.Done = true;
            You.Halt(arena.D);
            Health.Protect(0.4);
            double pace = Gate.Pace * (1 - Math.Min(0.2, Again * 0.05)); // past the last gate they keep getting quicker too
            var fight = new Fight(arena, share, You, Moment);
            melee = new Melee(fight, Gate, pace, You, Gear, reflexes, Tally, Health, Moment, chance);
            Moment.Add(
                new GameEvent
                {
                    Kind = EventKind.Fight,
                    Number = (int)Math.Floor(share * 100 + 0.5),
                    Flag = arena.Boss,
                }
            );
        }

        void EndFight()
        {
            if (Fight.Boss != null)
            {
                won = true;
                Pay = WorkOutPay();
                Pot += Pay;
                Moment.Say(EventKind.Win);
                return;
            }
            melee = null;
            You.Speed = 7;
            Health.Protect(0.5);
            Tally.KeepChain(1);
            Moment.Say(EventKind.Go);
        }
    }
}
