using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using RealmRun;

/// <summary>
/// Made-up players play whole gates, from the first step to the king, to see how hard each one is.
/// dotnet run -c Release                 every gate
/// dotnet run -c Release 200 4           200 tries, on the fifth gate only
/// dotnet run -c Release 45 3 25          the same for one gate, at hunter level 25
/// dotnet run -c Release ramp             gate D part by part, from the first step to the king. ramp 60 2: 60 tries, on the third gate
/// dotnet run -c Release career           starts from nothing and always runs the newest gate, to see how long the climb takes
/// level: 1 is a new hunter with nothing, the other is the level the gate is meant for, with the points spread evenly.
/// hits: how often they are hurt on the run, in the two group fights and by the king. They play on after their last life, so every
/// part is measured, and "wins" counts the tries that would have had lives left.
/// </summary>
static class GateTest
{
    // Slow: seconds before they react on the run. Off: how far out their timing is in a fight. Wrong: how often they misread a blow. Greedy: hits whatever is coming.
    // Unsure: how often they misread a kind of blow the first time. It halves each time they meet it
    internal sealed class Player
    {
        public string Name;
        public double Slow,
            Off,
            Wrong,
            Unsure;
        public bool Greedy,
            OffBeat; // he always does the quick cuts, and flicks them too late for the beat
    }

    static readonly Player[] players =
    {
        new Player
        {
            Name = "expert",
            Slow = 0.05,
            Off = 0.025,
            Wrong = 0.015,
        },
        new Player
        {
            Name = "good",
            Slow = 0.12,
            Off = 0.04,
            Wrong = 0.04,
        },
        new Player
        {
            Name = "average",
            Slow = 0.18,
            Off = 0.06,
            Wrong = 0.09,
        },
        new Player
        {
            Name = "rusher",
            Slow = 0.12,
            Off = 0.05,
            Wrong = 0.06,
            Greedy = true,
        },
    };

    sealed class Tally
    {
        public int Tries,
            Wins;
        public double Run,
            Groups,
            King,
            Cuts,
            All,
            Pay,
            Time;
    }

    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "career")
        {
            Career();
            return;
        }
        if (args.Length > 0 && args[0] == "ramp")
        {
            Ramp.Show(args.Length > 2 ? int.Parse(args[2]) : 0, args.Length > 1 ? int.Parse(args[1]) : 60);
            return;
        }
        int tries = args.Length > 0 ? int.Parse(args[0]) : 45,
            only = args.Length > 1 ? int.Parse(args[1]) : -1;
        Console.WriteLine("gate  level  lives  player    wins   hits: run  groups  king   cut   pay   minutes");
        for (int gate = 0; gate < Tuning.Gates.Length; gate++)
            if (only < 0 || only == gate)
                foreach (var p in players)
                foreach (
                    int level in args.Length > 2 ? new[] { int.Parse(args[2]) }
                    : p.Name == "expert" ? new[] { 1, Tuning.Gates[gate].For }.Distinct()
                    : new[] { Tuning.Gates[gate].For }
                )
                {
                    var t = new Tally();
                    int g = gate,
                        points = level - 1;
                    var hunter = new Hunter
                    {
                        Strength = (points + 2) / 3,
                        Vitality = (points + 1) / 3,
                        Senses = points / 3,
                    };
                    if (level > 1)
                        hunter.Moves = new[] { ComboKind.Flurry, ComboKind.Launcher, ComboKind.Sweep, ComboKind.Shove };
                    Parallel.For(0, tries, i => Play(g, (Weapon)(i % 3), hunter, p, (uint)(i * 7919 + g * 31 + 13), t));
                    double n = t.Tries;
                    Console.WriteLine(
                        $"{Tuning.Gates[gate].Name, -5} {level, 4}  {new Run(gate, Weapon.Sword, 1, hunter).Health.Max, 4}   {p.Name, -8} {100 * t.Wins / n, 4:0}%      {t.Run / n, 5:0.0}   {t.Groups / n, 5:0.0} {t.King / n, 5:0.0}  {100 * t.Cuts / t.All, 3:0}%  {t.Pay / n, 4:0}   {t.Time / n / 60:0.0}"
                    );
                }
    }

    static void Career()
    {
        const int climbs = 6,
            most = 90;
        Console.WriteLine(
            $"player    runs, minutes and level at the first win of each gate (middle of {climbs} climbs, up to {most} runs each)"
        );
        foreach (var p in players.Take(2))
        {
            var firsts = new (int runs, double minutes, int level, int coins)?[climbs, Tuning.Gates.Length];
            Parallel.For(
                0,
                climbs,
                c =>
                {
                    var save = new SaveData();
                    double minutes = 0;
                    int coins = 0;
                    for (int run = 1; run <= most && !save.Beaten(Tuning.Gates.Length - 1); run++)
                    {
                        int gate = Math.Min(save.Rank + 1, Tuning.Gates.Length - 1);
                        while (save.Points > 0)
                        {
                            if (save.strength <= save.vitality && save.strength < Hunter.MostPoints)
                                save.strength++;
                            else if (save.vitality <= save.senses && save.vitality < Hunter.MostPoints)
                                save.vitality++;
                            else
                                save.senses++;
                        }
                        var s = new Run(gate, (Weapon)0, (uint)(c * 7919 + run * 101 + 7), save.MakeHunter());
                        var runner = new Runner(p, run * 31 + c);
                        var fighter = new Fighter(p, run * 17 + c);
                        double clock = 0;
                        while (s.Active && clock < 900)
                        {
                            if (s.Fight == null)
                                runner.Play(s, clock);
                            else
                                fighter.Play(s, clock);
                            s.Step(1 / 60.0);
                            s.Moment.Events.Clear();
                            clock += 1 / 60.0;
                        }
                        minutes += clock / 60;
                        save.xp += s.Xp;
                        if (s.Mode != Mode.Win)
                            continue;
                        coins += s.BasePay;
                        save.Pays(gate, s.BasePay);
                        firsts[c, gate] = (run, minutes, save.Level, coins);
                    }
                }
            );
            string line = $"{p.Name, -8}";
            for (int g = 0; g < Tuning.Gates.Length; g++)
            {
                var all = Enumerable.Range(0, climbs).Select(c => firsts[c, g]).OrderBy(f => f?.runs ?? 999).ToList();
                var f = all[climbs / 2];
                line +=
                    $"  {Tuning.Gates[g].Name}: "
                    + (
                        f == null ? "not yet" : $"run {f.Value.runs}, {f.Value.minutes:0} min, level {f.Value.level}, {f.Value.coins} coins"
                    );
            }
            Console.WriteLine(line);
        }
    }

    static void Play(int gate, Weapon weapon, Hunter hunter, Player p, uint seed, Tally t)
    {
        var s = new Run(gate, weapon, seed, hunter);
        var hearts = new Hearts(s.Health);
        var runner = new Runner(p, (int)seed);
        var fighter = new Fighter(p, (int)seed);
        double clock = 0,
            run = 0,
            groups = 0,
            king = 0;
        const double dt = 1 / 60.0;
        while (s.Active && clock < 900)
        {
            int was = s.Tally.Hits;
            var f = s.Fight;
            hearts.Hold();
            if (f == null)
                runner.Play(s, clock);
            else
                fighter.Play(s, clock);
            s.Step(dt);
            hearts.Count();
            if (Trials.HeavyHits.On)
                Weights.Hold(s);
            clock += dt;
            int hurt = s.Tally.Hits - was;
            if (f == null)
                run += hurt;
            else if (f.Boss != null)
                king += hurt;
            else
                groups += hurt;
            s.Moment.Events.Clear();
        }
        if (clock >= 900)
            Console.WriteLine($"stuck: gate {gate}, seed {seed}, {s.Mode} at {s.You.D:0}");
        lock (t)
        {
            t.Tries++;
            t.Run += run;
            t.Groups += groups;
            t.King += king;
            t.Cuts += s.Tally.Cuts;
            t.All += s.Course.Crowd;
            t.Pay += s.BasePay;
            t.Time += clock;
            if (s.Mode == Mode.Win && !hearts.Fell)
                t.Wins++;
        }
    }

    static double Norm(Random dice) => Math.Sqrt(-2 * Math.Log(1 - dice.NextDouble())) * Math.Cos(6.283 * dice.NextDouble());

    // ---------- On the run: looks a second ahead down a few lines and takes the best, and parries whoever strikes with some error ----------
    internal sealed class Runner
    {
        static readonly double[] lines = { -4.4, -2.7, -1.9, -1, -0.5, 0, 0.5, 1, 1.9, 2.7, 4.4 };
        readonly Player p;
        readonly Random dice;
        readonly Queue<(double at, double x, int act)> plans = new Queue<(double, double, int)>();
        double think,
            goal,
            off;
        Mob seen;
        bool again,
            did,
            missed;

        public Runner(Player p, int seed)
        {
            this.p = p;
            dice = new Random(seed);
        }

        double Guess(Run s, double x, int act)
        {
            var c = Ahead.Of(s);
            int hits = c.Tally.Hits,
                cuts = c.Tally.Cuts;
            c.You.TargetX = x;
            if (act == 1)
                c.Jump();
            if (act == 2)
                c.Slide();
            for (double t = 0; t < 1.2; )
            {
                t += 1 / 40.0;
                if (c.Duels.Incoming?.Due < 0.05)
                    c.Tap(); /* he trusts himself to parry */
                c.Step(1 / 40.0);
                if (c.Tally.Hits > hits)
                    return -1000 + t * 200;
            }
            return (c.Tally.Cuts - cuts) * 5
                - Math.Abs(x - s.You.TargetX) * 0.15
                - (act > 0 ? 0.6 : 0)
                - Math.Abs(x) * 0.05
                + dice.NextDouble() * 0.5;
        }

        public void Play(Run s, double clock)
        {
            var i = s.Duels.Incoming;
            if (i != null && (i != seen || i.Bounced != again))
            {
                seen = i;
                again = i.Bounced;
                off = Norm(dice) * p.Off;
                missed = dice.NextDouble() < p.Wrong;
                did = false;
            }
            if (i != null && !did && i.Due <= 0.05 + off)
            {
                did = true;
                if (!missed)
                    s.Tap();
            }
            if (clock >= think)
            {
                think = clock + 0.1;
                double best = -1e9,
                    line = 0;
                int act = 0;
                foreach (double x in lines)
                    for (int a = 0; a < 3; a++)
                    {
                        double n = Guess(s, x, a);
                        if (n > best)
                        {
                            best = n;
                            line = x;
                            act = a;
                        }
                    }
                plans.Enqueue((clock + p.Slow, line, act));
            }
            while (plans.Count > 0 && plans.Peek().at <= clock)
            {
                var (_, x, act) = plans.Dequeue();
                goal = x;
                if (act == 1)
                    s.Jump();
                if (act == 2)
                    s.Slide();
            }
            s.You.TargetX += Math.Max(-0.35, Math.Min(0.35, goal - s.You.TargetX));
        }
    }

    // ---------- In a fight: answers each blow with some error, and hits in between ----------
    internal sealed class Fighter
    {
        readonly Player p;
        readonly Random dice;
        readonly Dictionary<BlowKind, int> met = new Dictionary<BlowKind, int>();
        Blow seen;
        Combo combo;
        string keys = "";
        bool did,
            wrong;
        double off,
            next,
            flickAt;

        public Fighter(Player p, int seed)
        {
            this.p = p;
            dice = new Random(seed);
        }

        double Norm() => GateTest.Norm(dice);

        double Doubt(BlowKind kind)
        {
            int times = met.GetValueOrDefault(kind);
            met[kind] = times + 1;
            return p.Unsure * Math.Pow(0.5, times);
        }

        public void Play(Run s, double clock)
        {
            var f = s.Fight;
            if (f.Done != 0)
                return;
            var a = f.Attack;
            var b = a?.Now;
            var c = f.Combo;
            double left = b != null ? a.Left : 9;
            if (c != null)
            {
                if (c != combo)
                {
                    combo = c;
                    keys =
                        f.Alive.Count() > 2 && Array.IndexOf(s.Gear.Hunter.Moves, ComboKind.Sweep) >= 0 ? "llr"
                        : p.OffBeat ? "lrl"
                        : "ddu";
                    flickAt = clock + 0.55;
                }
                if (keys != "" && clock >= flickAt)
                {
                    s.Flick(keys[0]);
                    keys = keys.Substring(1);
                    flickAt = clock + FightTuning.BeatTime + (p.OffBeat ? 0.25 : 0) + Norm() * p.Off;
                }
                return;
            }
            if (b != seen)
            {
                seen = b;
                off = Norm() * p.Off;
                wrong = dice.NextDouble() < (b == null ? p.Wrong : Math.Max(p.Wrong, Doubt(b.Kind)));
                did = false;
            }
            if (b != null && !did && left <= Habit.Against(b).Before + off)
            {
                did = true;
                Habit.Against(b).Act(s, wrong);
            }
            if (b == null)
                s.You.TargetX = 0;
            if ((p.Greedy || left > FightTuning.Spoil + 0.12 && s.You.SlideLeft <= 0) && clock >= next)
            {
                next = clock + s.Gear.Hand.Beat + 0.04 + dice.NextDouble() * 0.12;
                s.Tap();
            }
        }
    }
}
