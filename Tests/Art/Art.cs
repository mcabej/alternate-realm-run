using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RealmRun;

/// <summary>
/// Every part, everybody and every clip the code names is there to be drawn: the mesh in its file, the picture in Textures, the take as long
/// as the code says and measured in the model that is there now, and the part or the person in a list that is got ready before a run. Then a made-up player runs every gate, every piece and every fight of every realm, nothing may be drawn that was not ready, and every swing is thrown by somebody. Unity would only
/// say so once somebody sees the gap. What others made is credited, under a licence that allows a game that is sold.
/// dotnet run -c Release
/// </summary>
static class ArtTest
{
    static readonly string resources = Find("Assets/RealmRun/Resources");
    static readonly Dictionary<string, Fbx> files = new Dictionary<string, Fbx>();
    static readonly HashSet<string> wrong = new HashSet<string>();
    static readonly HashSet<Clip> played = new HashSet<Clip>();
    static readonly (string Name, Swing Swing)[] swings = Named<Swing>().ToArray();
    static readonly HashSet<Swing> struck = new HashSet<Swing>(); // by you, or by somebody with a blow on its way
    static readonly Swing[] spare = { Swings.Cross }; // for blows from above that no twin throws yet
    static readonly HashSet<string> credited = new HashSet<string>(); // what is in the game, as the credits call it

    static int Main()
    {
        Asked();
        Credited();
        foreach (var part in Parts.All)
            There("Parts", part);
        foreach (var realm in Realms.All)
        {
            if (realm.Cast.Contains(null))
            {
                Wrong($"somebody in the Cast of {realm.GetType().Name} is not made yet: the list stands above them");
                return 1;
            }
            foreach (var part in realm.AllParts)
                There(realm.GetType().Name, part);
            var king = realm.Kit.King(0, 0, 1);
            if (king.Name == "")
                Wrong($"the king of {realm.GetType().Name} has no Name for the game to call him");
        }

        var ready = Parts.All.Concat(Realms.All.SelectMany(r => r.AllParts)).ToHashSet();
        foreach (var (name, part) in Named<Part>())
            if (!ready.Contains(part))
                Wrong($"{name} is not in Parts.All, in what its realm is MadeOf or with a Creature in its Cast");
        var roles = Realms.All.SelectMany(r => r.Everybody).Select(c => c.Role).Append(Roles.Hero).ToHashSet();
        foreach (var (name, role) in Named<Role>())
            if (!roles.Contains(role))
                Wrong($"{name} is in no realm's Cast");
        Worn();
        foreach (var role in roles.Where(r => r != Roles.Hero)) // the hero comes out of the wardrobe
            if (role == null)
                Wrong("a Creature has a Role that is not made yet: what it is made of stands below it");
            else
            {
                There(role);
                string called = role.Name.Split('/').Last(); // without the folder
                if (!credited.Any(use => use == called || use.StartsWith(called + " and ")))
                    Wrong(
                        $"no row in Credits says who made the {called}: under 'In the game' it has to say '{called}', or '{called} and' what else"
                    );
            }
        foreach (var (name, clip) in Named<Clip>())
            There(name, clip);
        Measured();
        foreach (var realm in Realms.All)
        {
            Parallel.For(0, Tuning.Gates.Length, tier => Play(realm, realm, tier, $"gate {Tuning.Gates[tier].Name}"));
            Parallel.ForEach(realm.Kit.AllPieces, p => Play(realm, new OnePiece(realm, p, false), 0, p.Name));
            Play(realm, new EveryFight(realm), 0, "a fight with everybody");
        }
        foreach (var (name, swing) in swings)
            if (!struck.Contains(swing) && !spare.Contains(swing))
                Wrong($"nobody ever strikes with {name}");
        foreach (var clip in played)
            There("somebody in a run", clip);
        Console.WriteLine(
            wrong.Count == 0
                ? $"{ready.Count} parts and {roles.Count} kinds of people, and all of them are there"
                : $"{wrong.Count} things are wrong"
        );
        return wrong.Count == 0 ? 0 : 1;
    }

    // to: all of the realm, or something out of it
    static void Play(Realm realm, Realm to, int tier, string what)
    {
        const double dt = 1 / 60.0;
        var ready = Parts.All.Concat(realm.AllParts).ToHashSet();
        var cast = realm.Everybody.Select(c => c.Role).Append(Roles.Hero).ToHashSet();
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
        var moves = new HashSet<Clip>();
        var blows = new HashSet<Swing>();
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
            foreach (
                var part in look
                    .Pen.Models.Select(m => m.Part)
                    .Concat(look.Cast.OfType<Person>().SelectMany(f => new Part[] { f.Left, f.Right }))
            )
                if (part != null && !ready.Contains(part))
                    Wrong(
                        $"{realm.GetType().Name} draws {part}, which is not in Parts.All, in what it is MadeOf or with a Creature in its Cast"
                    );
            foreach (var f in look.Cast)
            {
                if (!cast.Contains(f.Role))
                    Wrong($"{realm.GetType().Name} has a {f.Role} in it, who is not in its Cast");
                if (f.Move == null)
                    Wrong($"{f.Role} is seen without a clip to play");
                moves.UnionWith(new[] { f.Move, (f as Person)?.Arms }.Where(c => c != null));
                if (f.Role == Roles.Hero)
                    blows.Add(Yours(f));
                else if (run.Fight?.Attack is Attack a && a.Foe == f.Who)
                {
                    var swing = a.Foe.Body.SwingOf(a.Now.Kind, a.Index, a.Now.Far);
                    if (swing.Clip == f.Move)
                        blows.Add(swing);
                }
            }
        }
        lock (played)
        {
            played.UnionWith(moves);
            struck.UnionWith(blows);
        }
        if (!Over())
            Wrong($"nobody got to the end of {what} in {realm.GetType().Name}, so what comes there was not looked at");
    }

    // Two swings can be out of one clip, and then yours is the one that is closest around the moment you are at in it
    static Swing Yours(Figure you) =>
        swings
            .Select(s => s.Swing)
            .Where(s => s.Clip == you.Move && s.Starts <= you.At && you.At <= s.Ends)
            .OrderBy(s => s.Ends - s.Starts)
            .FirstOrDefault();

    static IEnumerable<(string, T)> Named<T>() =>
        from type in typeof(T).Assembly.GetTypes()
        where !type.ContainsGenericParameters
        from field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
        where typeof(T).IsAssignableFrom(field.FieldType)
        select ($"{type.Name}.{field.Name}", (T)field.GetValue(null));

    // Nobody sampled these, so nobody is thanked for them
    static readonly string[] ours = { "Coat", "TopHorns", "TopCirclet", "Cape", "Scarf" };

    // Everything in the wardrobe has its mesh, its picture to wear, its picture on a tile and its makers
    static void Worn()
    {
        foreach (var p in Patterns.All)
        {
            int many = In("Models/Wardrobe/" + p.File).Meshes.GetValueOrDefault(p.Mesh);
            if (many != 1)
                Wrong($"there are {many} meshes called {p.Mesh} in Models/Wardrobe/{p.File}.fbx");
        }
        // Shapes go by their names, whoever wears them. One that fits a circlet must not also shut the eyes of a face
        var faces = Wardrobe.Face.Choices.SelectMany(c => In("Models/Wardrobe/" + c.Id).Shapes).ToHashSet();
        if (faces.Count == 0)
            Wrong("no shape of a face was found");
        foreach (var choice in new[] { Wardrobe.Top, Wardrobe.Outfit, Wardrobe.Over }.SelectMany(s => s.Choices).Where(c => !c.None))
        foreach (string shape in In("Models/Wardrobe/" + choice.Id).Shapes.Where(faces.Contains))
            Wrong($"{choice.Id} has a shape called {shape}, and so do the faces");
        string pieces = Path.Combine(Find("Art/Cast"), "pieces.py");
        foreach (string odd in Woman.Differs(pieces).Concat(Marks.Differ(pieces)))
            Wrong(odd);
        Picture("every head", "Wardrobe/Heads");
        foreach (var outfit in Wardrobe.Outfit.Choices)
            Picture(outfit.Name, "Wardrobe/" + outfit.Id);
        var tiles = Wardrobe.Slots.SelectMany(s => s.Choices).Where(c => !c.None).Select(c => c.Id);
        foreach (string tile in tiles.Concat(Starts.All.Select(s => "Start " + s.Name)))
            if (!File.Exists(Path.Combine(resources, "Icons/Wardrobe", tile + ".png")))
                Wrong($"there is no Icons/Wardrobe/{tile}.png for the mirror");
        foreach (var slot in new[] { Wardrobe.Face, Wardrobe.Fringe, Wardrobe.Back, Wardrobe.Top, Wardrobe.Outfit, Wardrobe.Over })
        foreach (var choice in slot.Choices.Where(c => !c.None && !ours.Contains(c.Id)))
            if (!credited.Contains($"{slot.Name}: {choice.Name}"))
                Wrong($"no row in Credits says who made '{slot.Name}: {choice.Name}'");
    }

    static void There(Role role)
    {
        if (!In("Models/" + role.Name).There)
            Wrong($"there is no Models/{role.Name}.fbx");
        if (role is BeastRole beast)
            foreach (string bone in beast.Skeleton.Neck.Append(beast.Skeleton.Hips))
                if (!In("Models/" + role.Name).Bones.Contains(bone))
                    Wrong($"there is no bone called {bone} in Models/{role.Name}.fbx");
        Picture(role.Name, role.Name);
    }

    // What the game loads by name without a Part or a Role
    static void Asked()
    {
        var here = Directory
            .GetFiles(resources, "*", SearchOption.AllDirectories)
            .Select(f => Path.ChangeExtension(Path.GetRelativePath(resources, f), null).Replace('\\', '/'))
            .ToHashSet();
        foreach (string file in Directory.GetFiles(Find("Assets/RealmRun/Game"), "*.cs", SearchOption.AllDirectories))
        foreach (Match m in Regex.Matches(File.ReadAllText(file), "Resources\\.Load<\\w+>\\(\"([^\"]+)\"\\)"))
            if (!here.Contains(m.Groups[1].Value))
                Wrong($"{Path.GetFileName(file)} loads {m.Groups[1].Value}, which is not in Resources");
    }

    static void There(string name, Clip clip)
    {
        if (clip == null)
        {
            Wrong($"{name} is not made yet: what it is made of stands below it");
            return;
        }
        if (!In(clip.File).Takes.TryGetValue(clip.Take, out double length))
            Wrong($"there is no take called {clip.Take} in {clip.File}.fbx for {name}");
        else if (Math.Abs(length - clip.Length - clip.Spare) > 0.001)
            Wrong($"{name} says it takes {clip.Length + clip.Spare} seconds, and {clip.Take} takes {length:0.000}");
    }

    // Art/clips.py writes down which file it measured
    static void Measured()
    {
        foreach (var type in typeof(Clip).Assembly.GetTypes())
            if (type.GetField("Measured", BindingFlags.Static | BindingFlags.Public)?.GetValue(null) is string print)
            {
                string model = (string)type.GetField("File").GetValue(null);
                byte[] bytes = File.ReadAllBytes(Path.Combine(resources, model + ".fbx"));
                if (Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant() != print)
                    Wrong($"{model}.fbx has changed since its clips were measured: run Art/clips.py again");
            }
    }

    static void There(string list, Part part)
    {
        if (part == null)
        {
            Wrong($"{list} has a part in it that is not made yet: the list stands above it");
            return;
        }
        if (part is Model m)
        {
            int many = In("Models/Parts/" + m.File).Meshes.GetValueOrDefault(m.Name);
            if (many != 1)
                Wrong($"there are {many} meshes called {m.Name} in Models/Parts/{m.File}.fbx");
            Picture(m.Name, m.Picture);
            if (m.Finish.Alpha == Alpha.Nothing != m.Picture.StartsWith("Tiles/"))
                Wrong($"{m.Name}: a picture that repeats has no alpha and is in Tiles, and every other one is neither");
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

    // Read, and found to allow a game that is sold
    static readonly string[] allowed = { "CC0", "CC BY 4.0", "OFL 1.1", "ElevenLabs paid plan", "CMU, also for a product that is sold" };

    static void Credited()
    {
        var lists = Directory
            .GetFiles(Path.Combine(resources, "Credits"), "*", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith(".meta"))
            .ToList();
        if (lists.Count == 0)
            Wrong("there are no Credits");
        foreach (string file in lists)
            try
            {
                var makers = Maker.Read(new[] { File.ReadAllText(file) });
                if (makers.Count == 0)
                    Wrong($"Credits/{Path.GetFileName(file)} credits nobody");
                credited.UnionWith(makers.SelectMany(m => m.Works).SelectMany(w => w.Uses));
                foreach (var work in makers.SelectMany(m => m.Works))
                    if (!allowed.Contains(work.Licence))
                        Wrong($"{work.Name} is under {work.Licence}, and nobody has read whether that allows a game that is sold");
                    else if (work.Licence == "CC BY 4.0" && work.Link == null)
                        Wrong($"{work.Name} is under CC BY 4.0, which asks for a link to the original");
            }
            catch (FormatException e)
            {
                Wrong($"Credits/{Path.GetFileName(file)}: {e.Message}");
            }
    }

    // The way Resources.Load wants it, capitals and all
    static string Named(string file, string folder) =>
        Path.ChangeExtension(Path.GetRelativePath(Path.Combine(resources, folder), file), null).Replace('\\', '/');

    static Fbx In(string file) => files.TryGetValue(file, out var f) ? f : files[file] = new Fbx(Path.Combine(resources, file + ".fbx"));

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
