using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RealmRun;

/// <summary>
/// Every kind of blow there is can be answered, hurts if it is not, and tells you in time. No hint hides another by having its name.
/// Charge and Dive are kinds the game knows nothing about, each only in its own file. That they work in a whole fight shows that nothing else needs to be told.
/// dotnet run -c Release
/// </summary>
static class BlowsTest
{
    // Seconds of a blow it takes to read a hint. A hint slows time down to 0.4, so you have a whole second
    const double reading = 0.4;

    static int wrong;

    static void Wrong(string what)
    {
        wrong++;
        Console.WriteLine("WRONG: " + what);
    }

    static int Main()
    {
        var kinds = Kinds();
        foreach (var kind in kinds)
        {
            Marked(kind);
            foreach (bool far in new[] { false, true })
                Fair(kind, far);
        }
        Apart(Told(kinds));
        foreach (string wrong in OwnHint.Wrongs())
            Wrong("somebody new in the crowd: " + wrong);
        NewKind();
        ParriedLeap();
        LongFlurry();
        Console.WriteLine(wrong == 0 ? $"{kinds.Count} kinds of blow, and all is well with them" : $"{wrong} things are wrong");
        return wrong == 0 ? 0 : 1;
    }

    static List<BlowKind> Kinds()
    {
        var kinds = new List<BlowKind>();
        foreach (var type in typeof(BlowKind).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(BlowKind)) && !t.IsAbstract))
            if (type.GetConstructor(Type.EmptyTypes) == null)
                Wrong($"{type.Name} needs a public constructor that takes nothing, or it is not looked at here");
            else
                kinds.Add((BlowKind)Activator.CreateInstance(type));
        return kinds;
    }

    // What you cannot parry always warns you, and nothing else ever does
    static void Marked(BlowKind kind)
    {
        string name = kind.GetType().Name;
        if (!kind.CanParry && kind.Sound.Warning == null)
            Wrong($"{name} cannot be parried, and its Sound has no Warning");
        if (kind.CanParry && kind.Sound.Warning != null)
            Wrong($"{name} can be parried, and its Sound has the Warning of one that cannot");
        var run = Sparring.Meet(new Move((kind, 1.5)));
        if (!kind.CanParry && Drawn(pen => kind.Look.Warn(pen, run.Fight.Attack, run.You.D, 0.5)) == 0)
            Wrong($"{name} cannot be parried, and its Look draws nothing to Warn you");
        run = Sparring.Meet(new Move((kind, 1.5)) { Far = true });
        if (Drawn(pen => kind.Look.Come(pen, run.Fight.Attack, run.You.D, FightTuning.WaveTime / 2)) == 0)
            Wrong($"{name} comes from down the hall, and its Look draws nothing of it");
    }

    static int Drawn(Action<Pen> draw)
    {
        var pen = new Pen();
        draw(pen);
        return pen.Models.Count;
    }

    static void Fair(BlowKind kind, bool far)
    {
        string name = kind.GetType().Name + (far ? " from down the hall" : "");
        var habit = Habit.Find(kind, far);
        if (habit == null)
            Wrong($"{name} cannot be answered by a tap, a jump, a slide or a step aside. Does it Commit in time, or has it to Leap?");
        var run = Sparring.Meet(new Move((kind, 1.5)) { Far = far });
        var attack = run.Fight.Attack;
        bool told = false;
        while (run.Active && run.Fight.Attack == attack)
        {
            told |= attack.Left >= (habit?.Before ?? 0) + reading && kind.Hints.Any(h => h.Advice.Words != "" && h.Fits(run.Fight));
            run.Step(1 / 60.0);
        }
        if (run.Tally.Blows == run.Tally.Answered)
            Wrong($"{name} does nothing to somebody who stands there and takes it");
        if (run.Moment.Events.Exists(e => e.Kind == EventKind.Hurt && string.IsNullOrEmpty(e.Why)))
            Wrong($"{name} takes a life and does not say why");
        if (!told)
            Wrong($"none of the Hints of {name} says what to do while there is time to read it and do it");
    }

    // The save counts how often a hint was given by its name, so two with the same name are one to it
    // And two with the same turn leave it to chance which is said first
    static void Apart(IEnumerable<Advice> told)
    {
        foreach (var same in told.GroupBy(a => a.Name).Where(g => g.Count() > 1))
            Wrong($"{same.Count()} hints are called {same.Key}, and hide each other: {string.Join(" / ", same.Select(a => a.Words))}");
        foreach (var same in told.Where(a => !a.CanWait).GroupBy(a => a.Turn).Where(g => g.Count() > 1))
            Wrong(
                $"{same.Count()} hints have turn {same.Key}, so nobody knows which comes first: {string.Join(" / ", same.Select(a => a.Words))}"
            );
    }

    // Those the kinds of blow bring, and those anything else keeps in a static field, by itself or in a list
    static HashSet<Advice> Told(List<BlowKind> kinds)
    {
        var told = kinds.SelectMany(k => k.Hints).Select(h => h.Advice).ToHashSet();
        foreach (var type in typeof(Advice).Assembly.GetTypes().Where(t => !t.ContainsGenericParameters))
        foreach (var field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(f => !f.IsLiteral))
            if (typeof(Advice).IsAssignableFrom(field.FieldType))
                told.Add((Advice)field.GetValue(null));
            else if (field.FieldType.IsArray && field.FieldType.GetElementType().Assembly == type.Assembly)
                foreach (var thing in (IEnumerable)field.GetValue(null))
                    told.UnionWith(In(thing).Where(a => a != null));
        return told;
    }

    static IEnumerable<Advice> In(object thing) =>
        thing is Advice advice
            ? new[] { advice }
            : thing
                .GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(f => f.FieldType == typeof(Advice))
                .Select(f => (Advice)f.GetValue(thing));

    static void NewKind()
    {
        Watched good = new Watched(() => new Bull(), wrong: 0, seconds: 120),
            bad = new Watched(() => new Bull(), wrong: 1, seconds: 80);
        void Must(bool so, string what)
        {
            if (!so)
                Wrong("a kind of blow the game does not know: " + what);
        }
        Must(good.Won && good.Answered >= good.Blows * 0.8, $"who knows the answer does not win: {good.Answered} of {good.Blows} answered");
        Must(good.Words.Contains(Charge.Hint), "its hint is not said");
        Must(good.Words.Contains("He’s open"), "nobody hears that he is open after it");
        Must(good.Colors.Contains(Charge.Near), "its mark is not seen up close");
        Must(good.Colors.Contains(Charge.Afar), "its mark is not seen as it comes from down the hall");
        Must(
            bad.Widest > 2.5 && good.Widest < 2.5,
            $"it has to throw you at the wall, and only if it lands: {good.Widest:0.0} {bad.Widest:0.0}"
        );
        var lands = good.Landed.Where(l => l.Kind is Charge).Select(l => l.At).ToList();
        Must(lands.Count > 3, "it is hardly ever thrown");
        foreach (var cue in new[] { Charge.Horn, Charge.Hooves })
            Must(
                lands.All(at => good.Peaks.Any(p => p.Cue == cue && Math.Abs(p.At - at) < 0.035)),
                $"{cue} is not at its loudest as it lands"
            );
        Must(good.Peaks.Any(p => p.Cue == Charge.Crash), "it is not heard to hit the floor");

        var run = Sparring.Meet(new Move((new Charge(), 1.5)));
        run.Health.Lives = 1;
        for (double t = 0; run.Active && t < 20; t += 1 / 60.0)
            run.Step(1 / 60.0);
        Must(
            run.Health.Why == Charge.Why,
            run.Active ? "twenty seconds of it do not take your last life" : "the end screen does not say what it was"
        );
    }

    // He flies in with it himself, so your blades meet as they do up close. Only a wave goes back down the hall
    static void ParriedLeap()
    {
        void Must(bool so, string what)
        {
            if (!so)
                Wrong("a blow he leaps in with, parried: " + what);
        }
        var near = Parried(far: false, guard: 1e6);
        var leapt = Parried(far: true, guard: 1e6);
        Must(near.Foe.Open > 0 && leapt.Foe.Open == near.Foe.Open, $"he is open for {leapt.Foe.Open}, and up close for {near.Foe.Open}");
        Must(!leapt.Event.Far, "it is sent back down the hall like a wave");
        var broken = Parried(far: true, guard: 1);
        Must(broken.Run.Fight.Combo != null, "it does not break his guard");
        Must(broken.Foe.Y == 0, $"he hangs {broken.Foe.Y:0.0} metres in the air while you cut him");

        foreach (bool far in new[] { false, true })
        {
            var seen = new Watched(() => new Sparring(new Move((new Dive(), 1.5)) { Far = far }), wrong: 0, seconds: 12);
            Must(seen.Blows > 2 && seen.Answered == seen.Blows, $"only {seen.Answered} of {seen.Blows} are answered");
            Must(seen.Colors.Contains(far ? Dive.Afar : Dive.Near), "its mark is not seen");
            Must(!seen.ColorsParried.Contains(Dive.Afar) && !seen.ColorsParried.Contains(Dive.Near), "its mark is still there afterwards");
            Must(seen.Peaks.All(p => p.Cue != Cues.Wave), "a wave is heard");
        }
    }

    static (Run Run, Foe Foe, GameEvent Event) Parried(bool far, double guard)
    {
        var run = Sparring.Meet(new Move((new Dive(), 1.5)) { Far = far });
        var foe = run.Fight.Attack.Foe;
        foe.Guard = guard;
        while (run.Fight.Attack.Left > 0.05)
            run.Step(1 / 60.0);
        run.Tap();
        run.Step(1 / 60.0);
        return (run, foe, run.Moment.Events.Find(e => e.Kind == EventKind.Parry));
    }

    static void LongFlurry()
    {
        var cuts = Enumerable.Repeat((BlowKind.Cut, 0.8), 12).ToArray();
        var seen = new Watched(() => new Sparring(new Move(cuts) { Flurry = true }), wrong: 0, seconds: 10);
        if (!seen.Words.Contains("Parry all 12"))
            Wrong("a flurry of twelve is not announced");
    }
}
