using System.Collections.Generic;
using RealmRun;

/// <summary>Somebody new in the crowd brings his own hint. Whatever else there is to say about him, his own is said as well.</summary>
static class OwnHint
{
    /// <summary>He swings like any of the crowd, and has something of his own to tell. from and to: how many metres ahead of you he tells it.</summary>
    sealed class Juggler : Mob
    {
        public static readonly Advice Own = new Advice("juggler", "Watch his hands");
        readonly double from,
            to;

        public Juggler(double from, double to) => (this.from, this.to) = (from, to);

        internal override bool Moody => true;

        internal override Advice AdviceFor(Run run) => D - run.You.D > from && D - run.You.D < to ? Own : base.AdviceFor(run);

        internal override void Come(Crowd crowd, double away, double soon, double dt) { }

        internal override void Meet(Run run, double away, double gap, double dt) { }

        internal override void Dies(Ears ears, double x) { }
    }

    /// <summary>What is wrong, if anything.</summary>
    public static IEnumerable<string> Wrongs()
    {
        foreach (bool seenSwings in new[] { false, true })
        {
            var told = Told(new Juggler(0, 45) { Mood = Mood.Strike }, seenSwings);
            if (!told.Contains(Juggler.Own.Words))
                yield return $"his own hint is not said{(seenSwings ? " to who knows black swings" : "")}";
            if (told.Exists(w => w.StartsWith("Black blade")) == seenSwings)
                yield return $"the hint about his black swing is {(seenSwings ? "" : "not ")}said";
        }
        if (!Told(new Juggler(0, 11) { Mood = Mood.Strike }, true).Contains(Juggler.Own.Words)) // he is swinging all the while
            yield return "his own hint is not said while he swings, to who knows black swings";
        if (Told(new Juggler(-99, -8), false).Contains(Juggler.Own.Words))
            yield return "a hint that can wait is said about somebody you have passed";
    }

    static List<string> Told(Mob mob, bool knowsSwings)
    {
        var save = new SaveData();
        foreach (string known in knowsSwings ? new[] { "steer", "black-striker" } : new[] { "steer" })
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
