using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RealmRun;

/// <summary>A copy of a run to try things out in, without the run itself noticing. It has only what is close enough to matter on the run.</summary>
static class Ahead
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly Func<object, object> clone =
        (Func<object, object>)typeof(object).GetMethod("MemberwiseClone", Any).CreateDelegate(typeof(Func<object, object>));
    static readonly ConcurrentDictionary<Type, FieldInfo[]> parts = new ConcurrentDictionary<Type, FieldInfo[]>();

    public static Run Of(Run run)
    {
        var near = new Course { End = run.Course.End, Asleep = run.Course.Asleep };
        near.Pits.AddRange(run.Course.Pits);
        near.Decks.AddRange(run.Course.Decks);
        for (int n = run.First; n < run.Course.Items.Count; n++)
        {
            var i = run.Course.Items[n];
            if (i.D > run.You.D + run.You.Speed * 1.7 + 6)
                break;
            if (!i.Done && !(i is Arena))
                near.Items.Add((Item)clone(i));
        }
        var copy = (Run)Copy(run, new Dictionary<object, object>(ReferenceEqualityComparer.Instance) { [run.Course] = near });
        copy.First = 0;
        return copy;
    }

    static object Copy(object old, Dictionary<object, object> done)
    {
        if (done.TryGetValue(old, out var made))
            return made;
        if (old is IList list)
        {
            var same = (IList)Activator.CreateInstance(old.GetType());
            done[old] = same;
            foreach (var x in list)
                same.Add(x);
            return same;
        }
        var copy = done[old] = clone(old);
        foreach (var part in parts.GetOrAdd(old.GetType(), Parts))
            if (part.GetValue(old) is object value)
                part.SetValue(copy, Copy(value, done));
        return copy;
    }

    // Everything a run holds gets a copy of its own, but for what never changes while you run
    static FieldInfo[] Parts(Type type) =>
        type.GetFields(Any).Where(f => f.FieldType.IsClass && !shared.Any(s => s.IsAssignableFrom(f.FieldType))).ToArray();

    static readonly Type[] shared = { typeof(string), typeof(GateTuning), typeof(Hunter), typeof(Realm) };
}
