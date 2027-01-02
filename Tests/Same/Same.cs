using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RealmRun;

/// <summary>
/// Made-up players play whole gates and go through the screens, and every frame is boiled down to a few numbers: where everything is, what is
/// drawn, what is heard, what is written, where the music is, what the screens show and what is saved. Two copies of the game that give the same numbers are the same game.
/// Tests/same.sh plays both and holds them together.
/// Same write file     plays this copy and writes the numbers down
/// Same hold old new   says where two of those files first differ
/// Each copy writes with its own Film.cs, so a change to what is written shows up as a difference and never hides one. What an older copy
/// does not write yet cannot be held against it, and is named.
/// </summary>
static class SameTest
{
    const double dt = 1 / 60.0;
    const int most = 60 * 150; // frames of each play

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
        if (Environment.GetEnvironmentVariable("TRIALS") == "off")
            foreach (var trial in Trials.All)
                trial.On = false;
        var plays = new List<(int gate, uint seed, bool wild)>();
        for (int gate = 0; gate < Tuning.Gates.Length; gate++)
        for (uint seed = 1; seed <= 4; seed++)
            plays.Add((gate, seed, seed > 2));
        const int wanderers = 24;
        var films = new Film[plays.Count + wanderers];
        var met = new SortedDictionary<string, int>();
        Parallel.For(
            0,
            films.Length,
            i =>
                films[i] =
                    i < plays.Count
                        ? Play(plays[i].gate, plays[i].seed, plays[i].wild)
                        : new Wander((uint)(i - plays.Count + 1)).Spend(most)
        );
        foreach (var s in films.SelectMany(f => f.Seen))
            met[s.Key] = met.GetValueOrDefault(s.Key) + s.Value;
        File.WriteAllLines(file, films.SelectMany(f => f.Lines));
        Console.WriteLine(
            $"{films.Sum(f => f.Lines.Count)} frames. What happened in them: {string.Join(", ", met.Select(m => $"{m.Key} {m.Value}"))}"
        );
        return 0;
    }

    // wild: thumbs everywhere, which finds what a good player never runs into
    static Film Play(int gate, uint seed, bool wild)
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
        var session = new Session(save, new Look(cosmetic.NextDouble), () => seed * 7919 + (uint)gate, () => 1000)
        {
            Controls = { Width = 390 },
        };
        var film = new Film($"{gate} {seed}", session, (int)seed);
        void Frame() => film.Frame(dt, 0, s => true);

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
        while (session.Page == Page.Playing && film.Lines.Count < most)
        {
            if (run.Active)
            {
                if (run.Fight != null && (!wild || dice.NextDouble() < 0.9))
                    fighter.Play(run, film.Clock);
                else if (!wild)
                    runner.Play(run, film.Clock);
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
        return film;
    }

    // ---------- Holding two together ----------
    static int Hold(string oldFile, string newFile)
    {
        var was = Read(oldFile);
        var now = Read(newFile);
        int bad = 0;
        foreach (string play in was.Keys.Union(now.Keys))
        {
            if (!was.TryGetValue(play, out var before))
            {
                Console.WriteLine($"{play}: not held against the older copy, which does not play it");
                continue;
            }
            if (!now.TryGetValue(play, out var after))
            {
                bad++;
                Console.WriteLine($"{play}: no longer played");
                continue;
            }
            if (before.Count != after.Count)
            {
                bad++;
                Console.WriteLine($"{play}: {before.Count} frames before, {after.Count} now");
            }
            for (int s = 0; s < Math.Min(before[0].Length, after[0].Length); s++)
            for (int i = 0; i < Math.Min(before.Count, after.Count); i++)
                if (before[i][s] != after[i][s])
                {
                    bad++;
                    Console.WriteLine($"{play}: the {Film.Sides[s]} differ from frame {i} on, {i * dt:0.0} seconds in");
                    break;
                }
        }
        int held = was.Values.First()[0].Length;
        if (held < Film.Sides.Length)
            Console.WriteLine($"not held against the older copy, which does not write it down: {string.Join(", ", Film.Sides.Skip(held))}");
        Console.WriteLine(bad == 0 ? $"The same game: {was.Values.Sum(p => p.Count)} frames, and nothing differs" : "NOT the same game");
        return bad == 0 ? 0 : 1;
    }

    // The frames of each play, and in each frame its sides
    static Dictionary<string, List<string[]>> Read(string file)
    {
        var plays = new Dictionary<string, List<string[]>>();
        foreach (string line in File.ReadLines(file))
        {
            string[] words = line.Split(' ');
            string play = words[0] == "wanderer" ? $"{words[0]} {words[1]}" : $"gate {words[0]}, player {words[1]}";
            if (!plays.TryGetValue(play, out var frames))
                plays[play] = frames = new List<string[]>();
            frames.Add(words.Skip(3).ToArray());
        }
        return plays;
    }
}
