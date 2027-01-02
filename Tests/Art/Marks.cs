using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RealmRun;

/// <summary>The mirror offers a colour for a mark only if the mark is made to be dyed by itself. A scar has the colour of the skin.</summary>
static class Marks
{
    /// <summary>pieces: Art/Cast/pieces.py. Gives back what does not agree.</summary>
    public static IEnumerable<string> Differ(string pieces)
    {
        string said = Regex.Match(File.ReadAllText(pieces), @"^MARKS=dict\((.*)\)", RegexOptions.Multiline).Groups[1].Value;
        var made = Regex.Matches(said, @"(\w+)=\((\w+),").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value == "MARK");
        foreach (var mark in Wardrobe.Mark.Choices.Where(c => !c.None))
            if (!made.TryGetValue(mark.Id, out bool dyed))
                yield return $"there is no {mark.Id} among the MARKS in Art/Cast/pieces.py";
            else if (dyed != (mark.Dye == Dyes.Mark))
                yield return $"{mark.Id} is made {(dyed ? "with" : "without")} a colour of its own, and Wardrobe.cs says otherwise";
    }
}
