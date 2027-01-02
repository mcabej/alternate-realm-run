using System.Collections.Generic;
using RealmRun;

/// <summary>Somebody new in the crowd brings his own hint. Whatever else there is to say about him, his own is said as well.</summary>
static class OwnHint
{
    /// <summary>He swings like any of the crowd, and has something of his own to tell. passed: only once he is behind you.</summary>
    sealed class Juggler : Mob
    {
        public static readonly Advice Own = new Advice("juggler", "Watch his hands");
        readonly bool passed;

        public Juggler(bool passed) => this.passed = passed;

        internal override bool Moody => true;

        internal override Advice AdviceFor(Run run) => (passed ? D < run.You.D - 8 : D - run.You.D < 45) ? Own : null;

        internal override void Come(Crowd crowd, double away, double soon, double dt) { }

        internal override void Meet(Run run, double away, double gap, double dt) { }

        internal override void Dies(Ears ears, double x) { }
    }

    /// <summary>What is wrong, if anything.</summary>
    public static IEnumerable<string> Wrongs()
    {
        foreach (bool seenSwings in new[] { false, true })
        {
            var told = Told(new Juggler(passed: false) { Mood = Mood.Strike }, seenSwings);
            if (!told.Contains(Juggler.Own.Words))
                yield return $"his own hint is not said{(seenSwings ? " to who knows red swings" : "")}";
            if (told.Exists(w => w.StartsWith("Red swing")) == seenSwings)
                yield return $"the hint about his red swing is {(seenSwings ? "" : "not ")}said";
        }
        if (Told(new Juggler(passed: true), false).Contains(Juggler.Own.Words))
            yield return "a hint that can wait is said about somebody you have passed";
    }

    static List<string> Told(Mob mob, bool knowsSwings)
    {
        var save = new SaveData();
        foreach (string known in knowsSwings ? new[] { "steer", "striker" } : new[] { "steer" })
        {
            save.Learn(known);
            save.Learn(known);
        }
        var run = new Run(0, Weapon.Sword, 5);
        run.Course.Items.Clear();
        run.Course.Pits.Clear();
        run.Course.Decks.Clear();
        mob.D = 60;
        run.Course.Items.Add(mob);
        var hints = new Hints(run, save, () => { });
        var told = new List<string>();
        while (run.You.D < 100)
        {
            hints.Pass(1 / 60.0);
            run.Step(1 / 60.0);
            if (hints.Now != null && !told.Contains(hints.Now.Words))
                told.Add(hints.Now.Words);
        }
        return told;
    }
}
