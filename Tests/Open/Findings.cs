using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>What was wrong, each thing once, and how often everything that had to happen did.</summary>
sealed class Findings
{
    readonly HashSet<string> told = new HashSet<string>();
    readonly SortedDictionary<string, int> seen = new SortedDictionary<string, int>();

    public int Wrongs => told.Count;

    public void Wrong(string what)
    {
        lock (told)
            if (told.Add(what))
                Console.WriteLine("WRONG: " + what);
    }

    public void Saw(string what)
    {
        lock (seen)
            seen[what] = seen.GetValueOrDefault(what) + 1;
    }

    /// <summary>A rule that never came into play has not been checked.</summary>
    public void Expect(params string[] all)
    {
        foreach (string what in all.Where(w => !seen.ContainsKey(w)))
            Wrong($"it never happened: {what}");
        Console.WriteLine(string.Join(", ", seen.Select(s => $"{s.Key} {s.Value}")));
    }
}
