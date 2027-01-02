using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>What is in a binary fbx file, read straight from its bytes so that no Unity is needed. A file that is not there is empty.</summary>
sealed class Fbx
{
    const double ticks = 46186158000; // to a second

    /// <summary>How many meshes have this name.</summary>
    public readonly IReadOnlyDictionary<string, int> Meshes;

    public readonly IReadOnlyCollection<string> Bones;

    /// <summary>The names of the shapes its meshes can take on.</summary>
    public readonly IReadOnlyCollection<string> Shapes;

    /// <summary>The seconds each take lasts.</summary>
    public readonly IReadOnlyDictionary<string, double> Takes;
    public readonly bool There;

    public Fbx(string path)
    {
        There = File.Exists(path);
        var bytes = There ? File.ReadAllBytes(path) : new byte[0];
        string text = Encoding.Latin1.GetString(bytes);
        Meshes = Regex
            .Matches(text, "([\\w. -]+)\0\u0001ModelS\u0004\0\0\0Mesh")
            .GroupBy(m => m.Groups[1].Value)
            .ToDictionary(g => g.Key, g => g.Count());
        Bones = Regex
            .Matches(text, "([\\w. -]+)\0\u0001ModelS.\0\0\0LimbNode", RegexOptions.Singleline)
            .Select(m => m.Groups[1].Value)
            .ToHashSet();
        Shapes = Regex
            .Matches(text, "([\\w. -]+)\0\u0001SubDeformerS.\0\0\0BlendShapeChannel", RegexOptions.Singleline)
            .Select(m => m.Groups[1].Value)
            .ToHashSet();
        Takes = Regex
            .Matches(text, "([\\w. -]+)\0\u0001AnimStackS")
            .ToDictionary(m => m.Groups[1].Value, m => Until(bytes, text, m.Index + m.Length));
    }

    // LocalStop is a property of type KTime, and its value is the long after that
    static double Until(byte[] bytes, string text, int from)
    {
        int stop = text.IndexOf("LocalStop", from, StringComparison.Ordinal),
            type = text.IndexOf("KTime", stop, StringComparison.Ordinal),
            value = text.IndexOf('L', type + "KTime".Length) + 1;
        return BitConverter.ToInt64(bytes, value) / ticks;
    }
}
