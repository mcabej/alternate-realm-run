using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RealmRun;

/// <summary>
/// Every kind of blow there is can be answered, hurts if it is not, and tells you in time. No hint hides another by having its name.
/// Charge is a kind the game knows nothing about, and is only in Charge.cs. That it works in a whole fight shows that nothing else needs to be told.
/// dotnet run -c Release
/// </summary>
static class BlowsTest
{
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
        NewKind();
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

    // Red always warns you, and nothing else ever does
    static void Marked(BlowKind kind)
    {
        string name = kind.GetType().Name;
        if (kind.Red && kind.Sound.Warning == null)
            Wrong($"{name} cannot be parried, and its Sound has no Warning");
        if (kind.CanParry && kind.Sound.Warning != null)
            Wrong($"{name} can be parried, and its Sound has the Warning of one that cannot");
        var run = Sparring.Meet(new Move((kind, 1.5)));
        if (kind.Red && Drawn(look => kind.Look.Warn(look, run.Fight.Attack, run.You.D, 0.5)) == 0)
            Wrong($"{name} cannot be parried, and its Look draws nothing to Warn you");
        run = Sparring.Meet(new Move((kind, 1.5)) { Far = true });
        if (Drawn(look => kind.Look.Come(look, run.Fight.Attack, run.You.D, FightTuning.WaveTime / 2)) == 0)
            Wrong($"{name} comes from down the hall, and its Look draws nothing of it");
    }

    static int Drawn(Action<Look> draw)
    {
        var look = new Look();
        draw(look);
        return look.Pen.Models.Count;
    }

    static void Fair(BlowKind kind, bool far)
    {
        string name = kind.GetType().Name + (far ? " from down the hall" : "");
        if (Habit.Find(kind, far) == null)
            Wrong($"{name} cannot be answered by a tap, a jump, a slide or a step aside. Does it Commit in time, or has it to Leap?");
        var run = Sparring.Meet(new Move((kind, 1.5)) { Far = far });
        var attack = run.Fight.Attack;
        bool told = false;
        while (run.Fight.Attack == attack)
        {
            told |= kind.Hints.Any(h => h.Advice.Words != "" && h.Fits(run.Fight));
            run.Step(1 / 60.0);
        }
        if (run.Tally.Blows == run.Tally.Answered)
            Wrong($"{name} does nothing to somebody who stands there and takes it");
        if (run.Moment.Events.Exists(e => e.Kind == EventKind.Hurt && string.IsNullOrEmpty(e.Why)))
            Wrong($"{name} takes a life and does not say why");
        if (!told)
            Wrong($"{name} lands and none of its Hints has said what to do");
    }

    // The save counts how often a hint was given by its name, so two with the same name are one to it
    static void Apart(IEnumerable<Advice> told)
    {
        foreach (var same in told.GroupBy(a => a.Name).Where(g => g.Count() > 1))
            Wrong($"{same.Count()} hints are called {same.Key}, and hide each other: {string.Join(" / ", same.Select(a => a.Words))}");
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
                    told.UnionWith(In(thing));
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
            bad = new Watched(() => new Bull(), wrong: 1, seconds: 40);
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
        while (run.Active)
            run.Step(1 / 60.0);
        Must(run.Health.Why == Charge.Why, "the end screen does not say what it was");
    }

    static void LongFlurry()
    {
        var cuts = Enumerable.Repeat((BlowKind.Cut, 0.8), 12).ToArray();
        var seen = new Watched(() => new Sparring(new Move(cuts) { Flurry = true }), wrong: 0, seconds: 10);
        if (!seen.Words.Contains("Parry all 12"))
            Wrong("a flurry of twelve is not announced");
    }
}
