using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using RealmRun;

/// <summary>
/// Made-up players play whole gates while the sound logic listens, to check what you would hear without opening Unity.
/// dotnet run -c Release                  checks: every file is there, blows land on the loudest moment, nothing repeats or piles up
/// dotnet run -c Release write out.txt 1  writes down everything one run plays, on gate 1, for Art/Sound/mix.py to turn into one you can listen to
/// </summary>
static class SoundTest
{
    const double dt = 1 / 60.0;
    static readonly string folder = Find("Assets/RealmRun/Resources");
    static readonly HashSet<Cue> known = Cues.All.Concat(Realms.All.SelectMany(r => r.AllCues)).ToHashSet();

    static readonly Song[] songs = new[] { Songs.Menu, Songs.Win, Songs.Lose }
        .Concat(Realms.All.SelectMany(r => new[] { r.Sound.Run, r.Sound.King, r.Sound.Last }))
        .Distinct()
        .ToArray();

    static string Find(string path)
    {
        for (var d = new DirectoryInfo(Directory.GetCurrentDirectory()); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, path)))
                return Path.Combine(d.FullName, path);
        throw new DirectoryNotFoundException(path);
    }

    static string N(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);

    static int Main(string[] args)
    {
        if (args.Length > 1 && args[0] == "write")
        {
            using var w = new StreamWriter(args[1]);
            w.WriteLine("parts " + string.Join(" ", songs.SelectMany(s => s.Parts)));
            Listen(args.Length > 2 ? int.Parse(args[2]) : 1, 5, w);
            return 0;
        }
        int wrong = Files() + Listed() + Shared() + Cut() + Newcomers.Check() + Chains.Check();
        wrong += Realms.All.Sum(Check);
        Console.WriteLine(wrong == 0 ? "all well" : "SOMETHING IS WRONG");
        return wrong;
    }

    static int Check(Realm realm)
    {
        int wrong = 0;
        var ready = Cues.All.Concat(realm.AllCues).ToHashSet();
        var all = new Tally();
        foreach (int gate in new[] { 0, 2, 4, 6 })
            for (uint seed = 1; seed <= 6; seed++)
                Listen(Math.Min(gate, Tuning.Gates.Length - 1), seed, null, all, realm);
        var fights = new Tally(); // everybody there is, for what they are heard to say and not for how well they are timed
        if (Listen(0, 1, null, fights, new EveryFight(realm)) != Mode.Win)
        {
            wrong++;
            Console.WriteLine($"nobody got through every fight in {realm.GetType().Name}, so not everybody was heard");
        }
        foreach (string cue in all.Heard.Keys.Union(fights.Heard.Keys).Where(c => !ready.Contains(c)).Select(c => c.Name).Distinct())
        {
            wrong++;
            Console.WriteLine($"{cue} is heard in {realm.GetType().Name}, which does not have it among its sounds");
        }
        Console.WriteLine(realm.GetType().Name);
        Console.WriteLine(
            $"{all.Time / 60:0} minutes of play, {all.Plays} sounds, {all.Plays / all.Time:0.0} a second, at most {all.Most} started within a tenth of a second"
        );
        var late = all.Errors.Select(Math.Abs).OrderBy(e => e).ToList();
        Console.WriteLine(
            $"{late.Count} blows: the swing peaks within {1000 * late[late.Count / 2]:0} ms of the blow for half, {1000 * late[(int)(late.Count * 0.95)]:0} ms for 95%, {1000 * late[^1]:0} ms at worst. {all.Short} of them had their start left off, {all.Silent} came with no swing"
        );
        Console.WriteLine(
            $"black blows with no warning: {all.NoWarning} of {all.Reds}. The same take twice running: {all.Twice}. Music: {string.Join(", ", all.Songs.Select(s => $"{s.Key} {s.Value}"))}"
        );
        foreach (var ring in new[] { Cues.Ring, Cues.RingLong }.Where(c => !all.Heard.ContainsKey(c)))
        {
            wrong++;
            Console.WriteLine($"{ring} is never heard, so a chain makes no music");
        }
        foreach (var c in ready)
            if (!all.Heard.ContainsKey(c) && c.Bus != Bus.Screens && c != Cues.Portal)
                Console.WriteLine($"never heard: {c}");
        Console.WriteLine(
            "most heard a minute: "
                + string.Join(
                    ", ",
                    all.Heard.OrderByDescending(h => h.Value).Take(14).Select(h => $"{h.Key} {h.Value / (all.Time / 60):0}")
                )
        );
        if (all.Unloaded + fights.Unloaded > 0)
        {
            wrong++;
            Console.WriteLine(
                $"{all.Unloaded + fights.Unloaded} times a song came on in {realm.GetType().Name} that Conductor.Coming had not asked for"
            );
        }
        if (late[(int)(late.Count * 0.95)] > 0.035 || all.Silent > late.Count * 0.02 || all.NoWarning > 0 || all.Twice > 0)
            wrong++;
        return wrong;
    }

    static int Files()
    {
        var want = new HashSet<string>();
        foreach (var c in known)
            for (int i = 0; i < c.Takes; i++)
                want.Add("Sounds/" + c.File(i));
        foreach (Loop l in Enum.GetValues(typeof(Loop)))
            if (l != Loop.Around)
                want.Add("Sounds/loop_" + l.ToString().ToLowerInvariant());
        want.Add("Sounds/" + Surroundings.Menu);
        foreach (var realm in Realms.All)
            want.Add("Sounds/" + realm.Sound.Around);
        foreach (var s in songs)
        foreach (string p in s.Parts)
            want.Add("Music/" + p);
        var have = new[] { "Sounds", "Music" }
            .SelectMany(f =>
                Directory.GetFiles(Path.Combine(folder, f), "*.ogg").Select(x => f + "/" + Path.GetFileNameWithoutExtension(x))
            )
            .ToHashSet();
        foreach (var x in want.Except(have))
            Console.WriteLine("missing: " + x);
        foreach (var x in have.Except(want))
            Console.WriteLine("not used: " + x);
        return want.SetEquals(have) ? 0 : 1;
    }

    // A song that is over is taken out of memory with its files, so no other may still be playing them
    static int Shared()
    {
        var shared = songs.SelectMany(s => s.Parts).GroupBy(p => p).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        foreach (string part in shared)
            Console.WriteLine("in more than one song: " + part);
        return shared.Count;
    }

    // How long a song is said to be decides when it goes round, so a wrong number leaves a hole or doubles it
    static int Cut()
    {
        int off = 0;
        foreach (var s in songs.Where(s => s.Loops))
        foreach (string part in s.Parts)
        {
            double real = Seconds(Path.Combine(folder, "Music", part + ".ogg"));
            if (Math.Abs(real - s.Length) < 0.001)
                continue;
            off++;
            Console.WriteLine($"{part} is {real:0.000} seconds long, but its song says {s.Length:0.000}");
        }
        return off;
    }

    // From an Ogg Vorbis file: the last page says how many samples there are, the first how many go in a second
    static double Seconds(string file)
    {
        var bytes = File.ReadAllBytes(file);
        int last = bytes.AsSpan().LastIndexOf(Encoding.ASCII.GetBytes("OggS")),
            first = bytes.AsSpan().IndexOf(Encoding.ASCII.GetBytes("vorbis"));
        return BitConverter.ToInt64(bytes, last + 6) / (double)BitConverter.ToInt32(bytes, first + 11);
    }

    // A cue in no list is only read from its file as it is first needed, and by then it is too late
    static int Listed()
    {
        int lost = 0;
        foreach (var type in typeof(Cue).Assembly.GetTypes().Where(t => t != typeof(SoundTest) && !t.ContainsGenericParameters))
        foreach (var field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            if (field.FieldType == typeof(Cue) && !known.Contains((Cue)field.GetValue(null)))
            {
                lost++;
                Console.WriteLine($"{type.Name}.{field.Name} is not in Cues.All or among the sounds of a realm");
            }
        return lost;
    }

    sealed class Tally
    {
        public double Time;
        public int Plays,
            Most,
            Short,
            Silent,
            Reds,
            NoWarning,
            Twice,
            Unloaded;
        public List<double> Errors = new List<double>();
        public Dictionary<Cue, int> Heard = new Dictionary<Cue, int>();
        public Dictionary<Song, int> Songs = new Dictionary<Song, int>();
    }

    static Mode Listen(int gate, uint seed, TextWriter to, Tally t = null, Realm realm = null)
    {
        t ??= new Tally();
        var save = new SaveData { xp = Growth.XpFor(Math.Max(1, Tuning.Gates[gate].For)) };
        for (int i = 0; i < gate; i++)
            save.Pays(i, 1);
        save.Gate = gate;
        save.Repair();
        save.weapons.AddRange(new[] { "Hammer", "Hook" });
        save.Weapon = to != null ? Weapon.Sword : (Weapon)(seed % 3);
        for (int p = save.Points, k = 0; k < p; k++)
            if (k % 3 == 0)
                save.strength++;
            else if (k % 3 == 1)
                save.vitality++;
            else
                save.senses++;
        foreach (string known in new[] { "steer" })
            save.Learn(known);
        var session = new Session(save, new Look(), () => seed) { OnlyRealm = realm };
        var hearing = new Hearing(session, (int)seed);
        double clock = 0,
            going = 0;
        var lastTake = new Dictionary<Cue, int>();
        var recent = new Queue<double>();
        // Every swing, by when it peaks, to hold against when the blows land
        var swings = new List<double>();
        var warns = new List<double>();
        var warnings = new HashSet<Cue>(); // of every kind of blow so far
        var lands = new List<(double at, bool red)>();
        Blow blow = null;
        double left = 9;
        Mob duel = null;
        double due = 9;

        string around = null;
        var soon = new HashSet<Song>();
        hearing.Conductor.Coming(soon);

        bool Loaded(Song song)
        {
            if (!soon.Contains(song))
                t.Unloaded++;
            return true;
        }

        void Frame()
        {
            session.Frame(dt);
            clock += dt;
            hearing.Frame(dt, going, clock, Loaded);
            soon.Clear();
            hearing.Conductor.Coming(soon);
            if (around != hearing.Surroundings.Around)
            {
                around = hearing.Surroundings.Around;
                to?.WriteLine($"around {N(clock)} {around}");
            }
            warnings.Add(session.Run?.Fight?.Attack?.Now.Kind.Sound.Warning);
            foreach (var p in hearing.Ears.Plays)
            {
                t.Plays++;
                t.Heard[p.Cue] = t.Heard.TryGetValue(p.Cue, out int n) ? n + 1 : 1;
                if (p.Cue.Takes > 1 && lastTake.TryGetValue(p.Cue, out int was) && was == p.Take)
                    t.Twice++;
                lastTake[p.Cue] = p.Take;
                recent.Enqueue(clock);
                while (recent.Peek() < clock - 0.1)
                    recent.Dequeue();
                t.Most = Math.Max(t.Most, recent.Count);
                double peak = clock + p.Delay + (p.Cue.Peak - p.Skip);
                if (p.Cue.Bus == Bus.Threats && p.Cue.Peak > 0 && !warnings.Contains(p.Cue))
                {
                    swings.Add(peak);
                    if (p.Skip > 0.03)
                        t.Short++;
                }
                if (warnings.Contains(p.Cue))
                    warns.Add(peak);
                to?.WriteLine(
                    $"play {N(clock + p.Delay)} {p.Cue.File(p.Take)} {N(p.Volume)} {N(p.Pitch)} {N(p.Pan)} {N(p.Skip)} {(int)p.Cue.Bus}"
                );
            }
            if (hearing.Ears.Hush)
                to?.WriteLine($"hush {N(clock)}");
            hearing.Ears.Hush = false;
            hearing.Ears.Plays.Clear();
            foreach (var s in hearing.Conductor.Band.Starts)
            {
                if (s.Part == 0 && s.Copy == 0)
                    t.Songs[s.Song] = t.Songs.TryGetValue(s.Song, out int n) ? n + 1 : 1;
                to?.WriteLine($"song {N(s.At)} {s.Song.Parts[s.Part]} {N(s.From)}");
            }
            hearing.Conductor.Band.Starts.Clear();
            if (to == null)
                return;
            to.Write($"level {N(clock)}");
            foreach (double b in hearing.Levels.Buses)
                to.Write(" " + N(b));
            foreach (double l in hearing.Levels.Loops)
                to.Write(" " + N(l));
            foreach (var s in songs)
                for (int p = 0; p < s.Parts.Count; p++)
                    to.Write(" " + N(hearing.Conductor.Band.Level(s, p) * hearing.Levels.Music));
            to.WriteLine();
        }

        if (to != null)
        {
            for (int i = 0; i < 60 * 9; i++)
                Frame();
            for (int i = 0; i < 33; i++)
            {
                going = i / 33.0;
                Frame();
            }
            going = 0;
        }
        session.StartRun();
        var run = session.Run;
        var player = new GateTest.Player
        {
            Name = "good",
            Slow = 0.08,
            Off = 0.03,
            Wrong = to != null ? 0.06 : 0.02,
        };
        var runner = new GateTest.Runner(player, (int)seed);
        var fighter = new GateTest.Fighter(player, (int)seed);
        double began = clock;
        while (session.Page == Page.Playing && clock < began + 1800)
        {
            if (run.Active)
            {
                if (run.Fight == null)
                    runner.Play(run, clock);
                else
                    fighter.Play(run, clock);
                if (run.Health.Lives < 2 && (to == null || run.You.D < run.Course.End * 0.9))
                    run.Health.Lives = run.Health.Max;
            }
            var a = run.Fight?.Attack;
            var before = a?.Now;
            bool parried = a != null && a.Parried;
            var ahead = run.Fight == null ? run.Duels.Incoming : null;
            if (before != null)
            {
                blow = before;
                left = a.Left;
            }
            if (ahead != null)
            {
                duel = ahead;
                due = ahead.Due;
            }
            Frame();
            a = run.Fight?.Attack;
            var now = a?.Now; // a blow lands as its time runs out, unless it was parried or called off first
            if (blow != null && before == blow && !parried && left > 0 && (now == blow ? a.Left <= 0 && !a.Parried : left < dt))
            {
                lands.Add((clock + (now == blow ? a.Left : 0) / session.Pace, !blow.Kind.CanParry));
                blow = null;
            }
            if (duel != null && ahead == duel && due > 0 && duel.Coming && duel.Due <= 0)
            {
                lands.Add((clock + duel.Due, false));
                duel = null;
            }
        }
        t.Time += clock - began;
        if (to != null)
            for (int i = 0; i < 60 * 12; i++)
                Frame();
        foreach (var (at, red) in lands)
        {
            double near = swings.Count > 0 ? swings.Min(s => Math.Abs(s - at)) : 9;
            if (near > 0.15)
            {
                t.Silent++;
                Console.WriteLine($"no swing: gate {gate}, seed {seed}, {at - began:0.00} seconds in");
                continue;
            }
            t.Errors.Add(near);
            if (red)
            {
                t.Reds++;
                if (!warns.Any(w => Math.Abs(w - at) < 0.15))
                    t.NoWarning++;
            }
        }
        if (to != null)
            Console.WriteLine($"{N(clock)} seconds, {run.Mode}, {run.Tally.Cuts} cut");
        return run.Mode;
    }
}
