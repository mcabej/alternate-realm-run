using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using RealmRun;

/// <summary>
/// Every part the code names is there to be drawn: the mesh in its file, the picture in Textures, and the part itself in a list that is got
/// ready before a run. Unity would only say so once somebody sees the gap.
/// dotnet run -c Release
/// </summary>
static class ArtTest
{
    static readonly string resources = Find("Assets/RealmRun/Resources");
    static readonly Dictionary<string, HashSet<string>> files = new Dictionary<string, HashSet<string>>();
    static int wrong;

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
        Console.WriteLine(wrong == 0 ? $"{ready.Count} parts, and all of them are there" : $"{wrong} things are wrong");
        return wrong == 0 ? 0 : 1;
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
            if (!MeshesIn(m.File).Contains(m.Name))
                Wrong($"there is no mesh called {m.Name} in Models/{m.File}.fbx");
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

    static HashSet<string> MeshesIn(string file)
    {
        if (files.TryGetValue(file, out var names))
            return names;
        string path = Path.Combine(resources, "Models", file + ".fbx");
        // An fbx writes each thing in it down as its name, two odd bytes and what it is
        return files[file] = !File.Exists(path)
            ? new HashSet<string>()
            : Regex
                .Matches(Encoding.Latin1.GetString(File.ReadAllBytes(path)), "([\\w. -]+)\0\u0001Model")
                .Select(m => m.Groups[1].Value)
                .ToHashSet();
    }

    static void Wrong(string what)
    {
        wrong++;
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
