using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>
/// Made-up players fight the brute and every king over and over, to see whether a change makes the fights quicker, slacker or too easy.
/// dotnet run -c Release                          this version
/// dotnet run -c Release -p:Core=C:/other/Core    another version of the rules
/// dead: share of the fight where he is not open, no blow is close and no combo is on, so nothing asks anything of you.
/// lull: seconds from one blow to the next, leaving combos out. 90% of them are shorter than the second number.
/// </summary>
static class BossPace
{
    // Off: how far out their timing is, in seconds. Wrong: how often they misread a blow. Greedy: hits whatever is coming
    sealed class Player
    {
        public string Name;
        public double Off,
            Wrong;
        public bool Greedy,
            Passive;
    }

    static readonly Player[] players =
    {
        new Player
        {
            Name = "good",
            Off = 0.035,
            Wrong = 0.03,
        },
        new Player
        {
            Name = "average",
            Off = 0.06,
            Wrong = 0.08,
        },
        new Player
        {
            Name = "rusher",
            Off = 0.06,
            Wrong = 0.08,
            Greedy = true,
        },
        new Player
        {
            Name = "waits",
            Off = 0.045,
            Wrong = 0.05,
            Passive = true,
        }, // only ever hits once he is open
    };

    sealed class Tally
    {
        public int Fights,
            Wins;
        public double Time,
            Dead,
            Hits;
        public List<double> Lulls = new List<double>();
    }

    static void Main(string[] args)
    {
        int times = args.Length > 0 ? int.Parse(args[0]) : 300;
        foreach (string who in Realms.All.Select(r => r.Kit.King(0, 0, 1).Name).Concat(new[] { "BRUTE", "BRUTE AND HIS MEN" }))
        {
            Console.WriteLine($"\n{who}  gate weapon  player    wins  seconds  dead   lull (90%)   hits taken");
            foreach (int gate in new[] { 0, 2, 4 })
            foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
            foreach (var p in players)
            {
                if (w != Weapon.Sword && p.Name != "rusher" && p.Name != "good")
                    continue;
                var t = new Tally();
                for (int i = 0; i < times; i++)
                    Play(gate, w, p, who, (uint)(i * 7919 + 13), t);
                t.Lulls.Sort();
                double mean = t.Lulls.Average(),
                    most = t.Lulls[(int)(t.Lulls.Count * 0.9)];
                Console.WriteLine(
                    $"       {Tuning.Gates[gate].Name}    {w, -7} {p.Name, -8} {100.0 * t.Wins / t.Fights, 4:0}%  {t.Time / t.Fights, 6:0.0}  {100 * t.Dead / t.Time, 4:0}%   {mean:0.00} ({most:0.00})   {t.Hits / t.Fights:0.0}"
                );
            }
        }
    }

    static void Play(int gate, Weapon weapon, Player p, string who, uint seed, Tally t)
    {
        var realm = Realms.All.FirstOrDefault(r => r.Kit.King(0, 0, 1).Name == who);
        bool king = realm != null;
        var dice = new Random((int)seed);
        double Norm() => Math.Sqrt(-2 * Math.Log(1 - dice.NextDouble())) * Math.Cos(6.283 * dice.NextDouble());
        var s = new Run(gate, weapon, seed, null, realm);
        var stop = s.Course.Items.OfType<Arena>().Last(a => a.Boss == king);
        if (!king)
        {
            stop.Foes = new List<Foe> { new Brute(0, 3.3, s.Gate.Tough) };
            stop.More = new List<FoeMaker>();
            if (who != "BRUTE")
                foreach (int q in new[] { -1, 1 })
                    stop.Foes.Add(gate < 4 ? new Goon(q * 1.95, 2.9, s.Gate.Tough) : new Blade(q * 1.95, 2.9, s.Gate.Tough));
        }
        foreach (var i in s.Course.Items)
            if (i != stop)
                i.Done = true;
        s.Course.Pits.Clear();
        s.Course.Decks.Clear();
        s.You.D = stop.D - 0.05;
        s.Tally.Charge = 50;
        const double dt = 1 / 60.0;
        double clock = 0,
            next = 0,
            off = 0,
            since = 0,
            flickAt = 0;
        Blow seen = null;
        Combo combo = null;
        string keys = "";
        bool did = false,
            wrong = false;
        int hits = s.Tally.Hits;
        while (s.Fight == null)
            s.Step(dt);
        var f = s.Fight;
        while (clock < 240 && s.Fight == f && s.Mode == Mode.Fight && f.Done == 0)
        {
            var a = f.Attack;
            var b = a?.Now;
            var c = f.Combo;
            double left = b != null ? a.Left : 9;
            var foe = s.Fight.Target() ?? f.Foes[0];
            if (c != null)
            {
                if (c != combo)
                {
                    combo = c;
                    keys = "ddu";
                    flickAt = clock + 0.55;
                }
                if (keys != "" && clock >= flickAt)
                {
                    s.Flick(keys[0]);
                    keys = keys.Substring(1);
                    flickAt = clock + FightTuning.BeatTime + Norm() * p.Off;
                }
            }
            else
            {
                if (b != seen)
                {
                    seen = b;
                    off = Norm() * p.Off;
                    wrong = dice.NextDouble() < p.Wrong;
                    did = false;
                }
                if (
                    b != null
                    && !did
                    && left
                        <= (
                            b.Kind == BlowKind.Cut ? 0.05
                            : b.Kind == BlowKind.Slam ? 0.42
                            : 0.2
                        ) + off
                )
                {
                    did = true;
                    if (wrong)
                    {
                        if (b.Kind == BlowKind.Low)
                            s.Slide();
                        else if (b.Kind == BlowKind.High)
                            s.Jump();
                    }
                    else if (b.Kind == BlowKind.Cut)
                        s.Tap();
                    else if (b.Kind == BlowKind.Low)
                        s.Jump();
                    else if (b.Kind == BlowKind.High)
                        s.Slide();
                    else
                        s.You.TargetX = a.Aim + (a.Aim > 0 ? -1.7 : 1.7);
                }
                if (b == null)
                    s.You.TargetX = 0;
                bool free = p.Greedy || left > FightTuning.Spoil + 0.12 && (!p.Passive || foe.Open > 0) && s.You.SlideLeft <= 0;
                if (free && clock >= next)
                {
                    next = clock + s.Gear.Hand.Beat + 0.04 + dice.NextDouble() * 0.12;
                    s.Tap();
                }
            }
            s.Step(dt);
            clock += dt;
            since += c != null ? 0 : dt;
            if (c == null && foe.Open <= 0 && left > 0.5)
                t.Dead += dt;
            foreach (var e in s.Moment.Events)
                if (e.Kind == EventKind.Swing)
                {
                    t.Lulls.Add(since);
                    since = 0;
                }
                else if (e.Kind == EventKind.Break)
                    since = 0;
            s.Moment.Events.Clear();
        }
        t.Fights++;
        t.Time += clock;
        t.Hits += s.Tally.Hits - hits;
        if (s.Mode != Mode.Lose && f.Done != 0)
            t.Wins++;
    }
}
