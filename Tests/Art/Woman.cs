using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RealmRun;

/// <summary>What was made on a woman is widened before it goes into the wardrobe, so that the game's most feminine body brings it back to how it was. That only works while both mean the same body.</summary>
static class Woman
{
    /// <summary>pieces: Art/Cast/pieces.py. Gives back what does not agree.</summary>
    public static IEnumerable<string> Differs(string pieces)
    {
        var looks = new Looks();
        looks[Slides.Frame] = Slide.Most;
        var body = new Physique(looks);
        string said = Regex.Match(File.ReadAllText(pieces), @"^WOMAN=\{(.*?)\}", RegexOptions.Multiline).Groups[1].Value;
        var bones = Regex.Matches(said, @"'(\w+)':(?:\(([^)]*)\)|([\d.]+))");
        if (bones.Count == 0)
            yield return "there is no WOMAN in Art/Cast/pieces.py";
        foreach (Match bone in bones)
        {
            double[] there = bone.Groups[2].Success
                ? bone.Groups[2].Value.Split(',').Select(Number).ToArray()
                : Enumerable.Repeat(Number(bone.Groups[3].Value), 3).ToArray();
            var g = body.Of(bone.Groups[1].Value);
            double[] here = { g.Across, g.Deep, g.Along };
            if (there.Zip(here, (a, b) => Math.Abs(a - b)).Max() > 0.001)
                yield return $"a woman's {bone.Groups[1].Value} is {string.Join(", ", here)} in Physique.cs and {string.Join(", ", there)} in Art/Cast/pieces.py";
        }
    }

    static double Number(string s) => double.Parse(s, CultureInfo.InvariantCulture);
}
