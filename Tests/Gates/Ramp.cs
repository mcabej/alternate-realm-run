using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RealmRun;

/// <summary>
/// How a gate gets harder from its first step to its king, part by part. The newcomer has to learn every kind of blow by meeting it, so a blow
/// that comes out of nowhere shows up here. hurt: how often in that part, if nobody ever fell. fell: of 100 who set out, how many it ended.
/// blows: to answer, every minute. What you jump, slide or steer past on the road is not in it. rest: the longest time without one, in seconds.
/// lasts: seconds. seen: how often each black blow was thrown in a fight before the king.
/// </summary>
static class Ramp
{
    static readonly string[] parts = { "road 1", "fight 1", "road 2", "fight 2", "road 3", "king 1", "king 2", "king 3" };

    static readonly GateTest.Player[] players =
    {
        new GateTest.Player
        {
            Name = "newcomer",
            Slow = 0.16,
            Off = 0.055,
            Wrong = 0.06,
            Unsure = 0.7,
        },
        new GateTest.Player
        {
            Name = "average",
            Slow = 0.18,
            Off = 0.06,
            Wrong = 0.09,
        },
        new GateTest.Player
        {
            Name = "good",
            Slow = 0.12,
            Off = 0.04,
            Wrong = 0.04,
        },
        new GateTest.Player
        {
            Name = "rusher",
            Slow = 0.12,
            Off = 0.05,
            Wrong = 0.06,
            Greedy = true,
        },
        new GateTest.Player
        {
            Name = "off the beat",
            Slow = 0.18,
            Off = 0.06,
            Wrong = 0.09,
            OffBeat = true,
        },
    };

    sealed class Part
    {
        public double Hurt,
            Fell,
            Blows,
            Time,
            Rest;
    }

    public static void Show(int gate, int tries)
    {
        foreach (var p in players)
        {
            var sums = parts.Select(_ => new Part()).ToArray();
            var met = new[] { BlowKind.High, BlowKind.Low, BlowKind.Slam }.ToDictionary(kind => kind, _ => 0);
            var faced = new List<FaceToFace>();
            Parallel.For(0, tries, i => Play(gate, p, (uint)(i * 7919 + 13), sums, met, faced));
            Console.WriteLine($"{p.Name}: wins {100 - 100 * sums.Sum(s => s.Fell) / tries:0}%");
            string Line(string name, Func<Part, double> what, string how) =>
                $"  {name, -6}" + string.Concat(sums.Select(s => what(s).ToString(how).PadLeft(9)));
            Console.WriteLine("        " + string.Concat(parts.Select(n => n.PadLeft(9))));
            Console.WriteLine(Line("hurt", s => s.Hurt / tries, "0.00"));
            Console.WriteLine(Line("fell", s => 100 * s.Fell / tries, "0"));
            Console.WriteLine(Line("blows", s => 60 * s.Blows / s.Time, "0"));
            Console.WriteLine(Line("rest", s => s.Rest / tries, "0.0"));
            Console.WriteLine(Line("lasts", s => s.Time / tries, "0"));
            Console.WriteLine(
                $"  seen   high {100 * met[BlowKind.High] / tries}%, low {100 * met[BlowKind.Low] / tries}%, slam {100 * met[BlowKind.Slam] / tries}%"
            );
            foreach (string line in FaceToFace.Lines(faced))
                Console.WriteLine("  " + line);
        }
    }

    static void Play(int gate, GateTest.Player p, uint seed, Part[] sums, Dictionary<BlowKind, int> met, List<FaceToFace> faced)
    {
        const double dt = 1 / 60.0;
        var run = new Run(gate, Weapon.Sword, seed);
        var hearts = new Hearts(run.Health);
        var seen = new HashSet<BlowKind>();
        var runner = new GateTest.Runner(p, (int)seed);
        var fighter = new GateTest.Fighter(p, (int)seed);
        var mine = parts.Select(_ => new Part()).ToArray();
        var face = new FaceToFace();
        double calm = 0;
        int last = 0;
        for (double clock = 0; run.Active && clock < 900; clock += dt)
        {
            int road = run.Course.Items.OfType<Arena>().Count(a => a.Done && a != run.Course.Items.OfType<Arena>().Last());
            int at =
                run.Fight == null ? road * 2
                : run.Fight.Boss != null ? 5 + run.Fight.Boss.Stage
                : road * 2 - 1;
            at = Math.Clamp(at, 0, parts.Length - 1);
            if (at != last)
                calm = 0;
            last = at;
            hearts.Hold();
            if (run.Fight == null)
                runner.Play(run, clock);
            else
                fighter.Play(run, clock);
            int hits = run.Tally.Hits;
            bool fallen = hearts.Fell;
            run.Step(dt);
            hearts.Count();
            face.See(run, dt);
            var part = mine[at];
            part.Time += dt;
            part.Rest = Math.Max(part.Rest, calm += dt);
            foreach (var e in run.Moment.Events)
            {
                if (e.Kind == EventKind.Swing && at < 5)
                    seen.Add(e.Blow);
                if (e.Kind == EventKind.Parry || e.Kind == EventKind.Dodge || e.Kind == EventKind.Hurt)
                {
                    part.Blows++;
                    calm = 0;
                }
            }
            run.Moment.Events.Clear();
            part.Hurt += run.Tally.Hits - hits;
            if (hearts.Fell && !fallen)
                part.Fell = 1;
        }
        lock (sums)
        {
            faced.Add(face);
            foreach (var kind in met.Keys.Where(seen.Contains).ToList())
                met[kind]++;
            for (int n = 0; n < sums.Length; n++)
            {
                sums[n].Hurt += mine[n].Hurt;
                sums[n].Fell += mine[n].Fell;
                sums[n].Blows += mine[n].Blows;
                sums[n].Time += mine[n].Time;
                sums[n].Rest += mine[n].Rest;
            }
        }
    }
}
