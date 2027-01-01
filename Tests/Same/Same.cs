using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using RealmRun;

/// <summary>
/// Made-up players play whole gates, and every frame is boiled down to four numbers: where everything is, what is drawn, what is heard and
/// what is written. Two copies of the game that give the same numbers are the same game. Tests/same.sh plays both and holds them together.
/// Same write file     plays this copy and writes the numbers down
/// Same hold old new   says where two of those files first differ
/// Each copy writes with its own Same.cs, so a change to what is written shows up as a difference and never hides one.
/// </summary>
static class SameTest
{
    const double dt = 1 / 60.0;
    const int most = 60 * 150; // frames of each play
    static readonly string[] sides = { "rules", "picture", "sound", "words" };

    static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "write")
            return Write(args[1]);
        if (args.Length == 3 && args[0] == "hold")
            return Hold(args[1], args[2]);
        Console.Error.WriteLine("Same write file, or Same hold old new");
        return 2;
    }

    // ---------- Playing ----------
    static int Write(string file)
    {
        var plays = new List<(int gate, uint seed, bool wild)>();
        for (int gate = 0; gate < Tuning.Gates.Length; gate++)
        for (uint seed = 1; seed <= 4; seed++)
            plays.Add((gate, seed, seed > 2));
        var lines = new List<string>[plays.Count];
        var met = new SortedDictionary<string, int>();
        Parallel.For(
            0,
            plays.Count,
            i =>
            {
                var seen = new Dictionary<string, int>();
                lines[i] = Play(plays[i].gate, plays[i].seed, plays[i].wild, seen);
                lock (met)
                    foreach (var s in seen)
                        met[s.Key] = met.GetValueOrDefault(s.Key) + s.Value;
            }
        );
        File.WriteAllLines(file, lines.SelectMany(l => l));
        Console.WriteLine(
            $"{lines.Sum(l => l.Count)} frames. What happened in them: {string.Join(", ", met.Select(m => $"{m.Key} {m.Value}"))}"
        );
        return 0;
    }

    // wild: thumbs everywhere, which finds what a good player never runs into
    static List<string> Play(int gate, uint seed, bool wild, Dictionary<string, int> seen)
    {
        var save = new SaveData();
        for (int i = 0; i < gate; i++)
            save.Pays(i, 1);
        save.Gate = gate;
        save.weapons.AddRange(new[] { "Hammer", "Hook" });
        save.moves.AddRange(new[] { "Sweep", "Shove" });
        save.carried.AddRange(new[] { "Sweep", "Shove" });
        save.Repair();
        save.Weapon = (Weapon)((seed + gate) % 3);
        var cosmetic = new Random((int)seed);
        var session = new Session(save, new Look(cosmetic.NextDouble), () => seed * 7919 + (uint)gate, () => 1000) { Width = 390 };
        var ears = new Ears(session, (int)seed);
        ulong happened = 0;
        session.Happened += e =>
        {
            string what = e.Kind == EventKind.Hurt ? "Hurt" + e.Why : e.Kind.ToString();
            seen[what] = seen.GetValueOrDefault(what) + 1;
            happened = Mix(Mix(Mix(Mix(Mix(happened, (ulong)e.Kind), e.X), e.Y), e.Z), e.Why);
        };
        var lines = new List<string>();
        double clock = 0;
        void Frame()
        {
            session.Frame(dt);
            clock += dt;
            ears.Frame(dt, 0, clock, s => true);
            lines.Add(
                $"{gate} {seed} {lines.Count} {Mix(Rules(session), happened):x} {Picture(session.Look):x} {Sound(ears):x} {Words(session):x}"
            );
        }

        for (int i = 0; i < 120; i++) // the hall behind the menu
            Frame();
        session.StartRun();
        var run = session.Run;
        var player = new GateTest.Player
        {
            Name = "good",
            Slow = 0.08,
            Off = 0.03,
            Wrong = 0.05,
        };
        var runner = new GateTest.Runner(player, (int)seed);
        var fighter = new GateTest.Fighter(player, (int)seed);
        var dice = new Random((int)seed * 31 + gate);
        while (session.Page == Page.Playing && lines.Count < most)
        {
            if (run.Active)
            {
                if (run.Fight != null && (!wild || dice.NextDouble() < 0.9))
                    fighter.Play(run, clock);
                else if (!wild)
                    runner.Play(run, clock);
                else
                {
                    if (dice.NextDouble() < 0.03)
                        run.You.TargetX = dice.NextDouble() * 9 - 4.5;
                    double act = dice.NextDouble();
                    if (act < 0.02)
                        run.Jump();
                    else if (act < 0.035)
                        run.Slide();
                    else if (act < 0.08)
                        run.Tap();
                }
                if (run.Health.Lives < 2)
                    run.Health.Lives = run.Health.Max;
            }
            Frame();
        }
        for (int i = 0; i < 60; i++) // and how it ends
            Frame();
        return lines;
    }

    // ---------- Boiling a frame down ----------
    static ulong Mix(ulong h, ulong v)
    {
        h = (h ^ v) * 0x9E3779B97F4A7C15;
        return h ^ (h >> 29);
    }

    static ulong Mix(ulong h, double v) => Mix(h, (ulong)BitConverter.DoubleToInt64Bits(v));

    static ulong Mix(ulong h, string s)
    {
        foreach (char c in s ?? "-")
            h = Mix(h, c);
        return h;
    }

    static ulong Mix(ulong h, Mat m)
    {
        h = Mix(Mix(Mix(Mix(h, m.M00), m.M01), m.M02), m.M03);
        h = Mix(Mix(Mix(Mix(h, m.M10), m.M11), m.M12), m.M13);
        return Mix(Mix(Mix(Mix(h, m.M20), m.M21), m.M22), m.M23);
    }

    static ulong Mix(ulong h, Vec v) => Mix(Mix(Mix(h, v.X), v.Y), v.Z);

    static ulong Rules(Session s)
    {
        var r = s.Run ?? s.Demo;
        ulong h = Mix(Mix(Mix(Mix(Mix(Mix(1, r.You.D), r.You.X), r.You.Y), r.You.Speed), r.Time), r.Tally.Charge);
        h = Mix(Mix(Mix(Mix(Mix(Mix(h, r.Health.Lives), r.Tally.Cuts), r.Tally.Hits), r.Tally.Chain), (ulong)r.Mode), r.Gear.Powers.Count);
        for (int n = r.Course.First; n < r.Course.Items.Count && r.Course.Items[n].D < r.You.D + 90; n++)
        {
            var i = r.Course.Items[n];
            h = Mix(Mix(Mix(Mix(h, i.D), i.X), i.Y), i.Done ? 1 : 0);
        }
        if (r.Fight != null)
            foreach (var f in r.Fight.Foes)
                h = Mix(Mix(Mix(Mix(Mix(h, f.X), f.Y), f.Z), f.Hp), f.Guard);
        return h;
    }

    static readonly ConcurrentDictionary<Type, FieldInfo[]> fields = new ConcurrentDictionary<Type, FieldInfo[]>();

    // By name, so it does not matter in which order they are
    static FieldInfo[] FieldsOf(Type type) =>
        type.GetFields().Where(f => f.FieldType != typeof(object)).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();

    // By name, so it does not matter what kind of thing one is
    static string Name(object thing) => thing?.ToString() ?? "None";

    static ulong Picture(Look look)
    {
        ulong h = 2;
        foreach (var m in look.Pen.Models)
            h = Mix(Mix(Mix(Mix(h, Name(m.Part)), m.Color), m.Glow), m.Place);
        foreach (var f in look.Cast)
        foreach (var field in fields.GetOrAdd(f.GetType(), FieldsOf))
            h = field.GetValue(f) switch
            {
                double v => Mix(h, v),
                Vec v => Mix(h, v),
                Mat v => Mix(h, v),
                bool v => Mix(h, v ? 1 : 0),
                int v => Mix(h, (ulong)v),
                var v => Mix(h, Name(v)),
            };
        var s = look.Shot;
        return Mix(Mix(Mix(Mix(Mix(h, s.Position), s.Right), s.Up), s.Back), s.Fov);
    }

    static ulong Sound(Ears ears)
    {
        ulong h = ears.Hush ? 4u : 3u;
        foreach (var p in ears.Plays)
            h = Mix(Mix(Mix(Mix(Mix(Mix(Mix(h, Name(p.Cue)), p.Take), p.Volume), p.Pitch), p.Pan), p.Delay), p.Skip);
        foreach (double v in ears.Buses.Concat(ears.Loops))
            h = Mix(h, v);
        h = Mix(Mix(h, ears.SawPan), ears.Music);
        foreach (var s in ears.Band.Starts)
            h = Mix(Mix(Mix(Mix(h, (ulong)s.Song), s.Part), s.At), s.From);
        ears.Hush = false;
        ears.Plays.Clear();
        ears.Band.Starts.Clear();
        return h;
    }

    static readonly PropertyInfo[] words = typeof(Session).GetProperties().Where(p => p.PropertyType == typeof(string)).ToArray();

    static ulong Words(Session s)
    {
        ulong h = Mix(Mix(Mix(5, s.Hint?.Words), s.Pace), s.RedFlash);
        if (s.Run == null) // most of them are about a run
            return h;
        foreach (var w in words)
            if (s.Page == Page.End || !w.Name.StartsWith("End")) // those are only for the end screen
                h = Mix(h, (string)w.GetValue(s));
        var gate = s.NextGate();
        return gate == null ? h : Mix(Mix(h, (ulong)s.PowerOn(-1, gate)), (ulong)s.PowerOn(1, gate));
    }

    // ---------- Holding two together ----------
    static int Hold(string oldFile, string newFile)
    {
        string[] was = File.ReadAllLines(oldFile),
            now = File.ReadAllLines(newFile);
        int bad = was.Length == now.Length ? 0 : 1;
        if (bad > 0)
            Console.WriteLine($"{was.Length} frames before, {now.Length} now");
        var told = new HashSet<string>();
        for (int i = 0; i < Math.Min(was.Length, now.Length); i++)
        {
            if (was[i] == now[i])
                continue;
            string[] a = was[i].Split(' '),
                b = now[i].Split(' ');
            string play = $"gate {a[0]}, player {a[1]}";
            if (a[0] != b[0] || a[1] != b[1])
                break; // one of them ended sooner, and that has been told already
            for (int s = 0; s < sides.Length; s++)
                if (a[3 + s] != b[3 + s] && told.Add(play + s))
                {
                    bad++;
                    Console.WriteLine($"{play}: the {sides[s]} differ from frame {a[2]} on, {int.Parse(a[2]) * dt:0.0} seconds in");
                }
        }
        Console.WriteLine(bad == 0 ? $"The same game: {now.Length} frames, and nothing differs" : "NOT the same game");
        return bad == 0 ? 0 : 1;
    }
}
