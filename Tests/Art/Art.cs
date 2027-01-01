using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RealmRun;

/// <summary>
/// Every part the code names is there to be drawn: the mesh in its file, the picture in Textures, and the part itself in a list that is got
/// ready before a run. Then a made-up player runs every gate, every piece and every fight of every realm, and nothing may be drawn that was not ready. Unity would only
/// say so once somebody sees the gap.
/// dotnet run -c Release
/// </summary>
static class ArtTest
{
    static readonly string resources = Find("Assets/RealmRun/Resources");
    static readonly Dictionary<string, ILookup<string, string>> files = new Dictionary<string, ILookup<string, string>>();
    static readonly HashSet<string> wrong = new HashSet<string>();

    static int Main()
    {
        foreach (var part in Parts.All)
            There("Parts", part);
        foreach (var realm in Realms.All)
        foreach (var part in realm.MadeOf)
            There(realm.GetType().Name, part);

        var ready = Parts.All.Concat(Realms.All.SelectMany(r => r.MadeOf)).ToHashSet();
        foreach (var (name, part) in Named())
            if (!ready.Contains(part))
                Wrong($"{name} is not in Parts.All or in what its realm is MadeOf");
        foreach (var realm in Realms.All)
        {
            Parallel.For(0, Tuning.Gates.Length, tier => Play(realm, realm, tier, $"gate {Tuning.Gates[tier].Name}"));
            Parallel.ForEach(realm.Kit.Pieces.Concat(realm.Kit.Duels), p => Play(realm, new OnePiece(realm, p, false), 0, p.Name));
            Play(realm, new EveryFight(realm), 0, "a fight with everybody");
        }
        Console.WriteLine(wrong.Count == 0 ? $"{ready.Count} parts, and all of them are there" : $"{wrong.Count} things are wrong");
        return wrong.Count == 0 ? 0 : 1;
    }

    // to: all of the realm, or something out of it
    static void Play(Realm realm, Realm to, int tier, string what)
    {
        const double dt = 1 / 60.0;
        var ready = Parts.All.Concat(realm.MadeOf).ToHashSet();
        var run = new Run(tier, (Weapon)((tier + what.Length) % 3), (uint)tier + 1, null, to);
        var look = new Look(new Random(tier).NextDouble);
        var player = new GateTest.Player
        {
            Name = "good",
            Slow = 0.08,
            Off = 0.03,
            Wrong = 0.05,
        };
        var runner = new GateTest.Runner(player, tier);
        var fighter = new GateTest.Fighter(player, tier);
        bool fights = run.Course.Items.Exists(i => i is Arena);
        bool Over() => fights ? run.Mode == Mode.Win : run.You.D > run.Course.End;
        double clock = 0;
        for (; !Over() && clock < 3600; clock += dt)
        {
            if (run.Active && run.Fight == null)
                runner.Play(run, clock);
            else if (run.Active)
                fighter.Play(run, clock);
            run.Health.Lives = 50;
            run.Step(dt);
            foreach (var e in run.Moment.Events)
                look.Seen(run, e);
            run.Moment.Events.Clear();
            look.Draw(run, dt);
            foreach (var part in look.Pen.Models.Select(m => m.Part).Concat(look.Cast.SelectMany(f => new Part[] { f.Left, f.Right })))
                if (part != null && !ready.Contains(part))
                    Wrong($"{realm.GetType().Name} draws {part}, which is not in Parts.All or in what it is MadeOf");
        }
        if (!Over())
            Wrong($"nobody got to the end of {what} in {realm.GetType().Name}, so what comes there was not looked at");
    }

    static IEnumerable<(string, Part)> Named() =>
        from type in typeof(Part).Assembly.GetTypes()
        where !type.ContainsGenericParameters
        from field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
        where typeof(Part).IsAssignableFrom(field.FieldType)
        select ($"{type.Name}.{field.Name}", (Part)field.GetValue(null));

    static void There(string list, Part part)
    {
        if (part == null)
        {
            Wrong($"{list} has a part in it that is not made yet: the list stands above it");
            return;
        }
        if (part is Model m)
        {
            int many = MeshesIn(m.File)[m.Name].Count();
            if (many != 1)
                Wrong($"there are {many} meshes called {m.Name} in Models/{m.File}.fbx");
            Picture(m.Name, m.Picture);
        }
        if (part is Block b)
            Picture(b.Name, b.Picture);
    }

    static void Picture(string of, string name)
    {
        if (
            !Directory
                .GetFiles(Path.Combine(resources, "Textures"), "*.png", SearchOption.AllDirectories)
                .Any(f => Named(f, "Textures") == name)
        )
            Wrong($"there is no Textures/{name}.png for {of}");
    }

    // The way Resources.Load wants it, capitals and all
    static string Named(string file, string folder) =>
        Path.ChangeExtension(Path.GetRelativePath(Path.Combine(resources, folder), file), null).Replace('\\', '/');

    static ILookup<string, string> MeshesIn(string file)
    {
        if (files.TryGetValue(file, out var names))
            return names;
        string path = Path.Combine(resources, "Models", file + ".fbx");
        // How a binary fbx writes down a mesh
        return files[file] = !File.Exists(path)
            ? new string[0].ToLookup(n => n)
            : Regex
                .Matches(Encoding.Latin1.GetString(File.ReadAllBytes(path)), "([\\w. -]+)\0\u0001ModelS\u0004\0\0\0Mesh")
                .Select(m => m.Groups[1].Value)
                .ToLookup(n => n);
    }

    static void Wrong(string what)
    {
        lock (wrong)
            if (wrong.Add(what))
                Console.WriteLine("WRONG: " + what);
    }

    static string Find(string path)
    {
        for (var at = new DirectoryInfo(AppContext.BaseDirectory); at != null; at = at.Parent)
            if (Directory.Exists(Path.Combine(at.FullName, path)))
                return Path.Combine(at.FullName, path);
        throw new DirectoryNotFoundException(path);
    }
}
