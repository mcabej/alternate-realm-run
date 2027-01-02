using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>
/// The one who stood up to you longest in every fight of a gate, and how he held up: for how many seconds he was in front of you, how often his
/// guard had to be broken, and how many blows he threw. Side by side they show whether one is a step up from the one before, or a shock.
/// </summary>
sealed class FaceToFace
{
    sealed class Stand
    {
        public double Time;
        public int Breaks,
            Blows;
    }

    readonly List<Dictionary<Foe, Stand>> fights = new List<Dictionary<Foe, Stand>>();
    Fight now;

    public void See(Run run, double dt)
    {
        if (run.Fight == null)
        {
            now = null;
            return;
        }
        if (run.Fight != now)
        {
            now = run.Fight;
            fights.Add(new Dictionary<Foe, Stand>());
        }
        var stands = fights[^1];
        if (now.Front == null)
            return;
        if (!stands.TryGetValue(now.Front, out var his))
            stands[now.Front] = his = new Stand();
        his.Time += dt;
        foreach (var e in run.Moment.Events)
            if (e.Kind == EventKind.Break)
                his.Breaks++;
            else if (e.Kind == EventKind.Parry || e.Kind == EventKind.Dodge || e.Kind == EventKind.Hurt)
                his.Blows++;
    }

    /// <summary>One line for every fight, over many runs.</summary>
    public static IEnumerable<string> Lines(IReadOnlyCollection<FaceToFace> runs)
    {
        for (int nth = 0; runs.Any(r => r.fights.Count > nth); nth++)
        {
            var hardest = runs.Where(r => r.fights.Count > nth)
                .Select(r => r.fights[nth].OrderByDescending(s => s.Value.Time).First())
                .ToList();
            string who = hardest.GroupBy(s => s.Key.GetType().Name).OrderByDescending(g => g.Count()).First().Key;
            yield return $"{who, -12} {hardest.Average(s => s.Value.Time), 5:0.0} s {hardest.Average(s => s.Value.Breaks), 5:0.0} breaks {hardest.Average(s => s.Value.Blows), 5:0.0} blows";
        }
    }
}
