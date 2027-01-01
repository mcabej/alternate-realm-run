using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RealmRun;

/// <summary>A copy of a run to try things out in, without the run itself noticing. It has only what is close enough to matter on the run.</summary>
static class Ahead
{
    static readonly Func<object, object> clone =
        (Func<object, object>)
            typeof(object)
                .GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
                .CreateDelegate(typeof(Func<object, object>));

    // These never change while you run. Everything else a run can reach gets a copy of its own
    static readonly Type[] shared = { typeof(string), typeof(GateTuning), typeof(Hunter), typeof(Realm), typeof(Delegate) };
    static readonly ConcurrentDictionary<Type, FieldInfo[]> parts = new ConcurrentDictionary<Type, FieldInfo[]>();

    public static Run Of(Run run)
    {
        var near = new Course { End = run.Course.End, Asleep = run.Course.Asleep };
        var done = new Dictionary<object, object>(ReferenceEqualityComparer.Instance) { [run.Course] = near };
        near.Pits.AddRange(run.Course.Pits);
        near.Decks.AddRange(run.Course.Decks);
        for (int n = run.Course.First; n < run.Course.Items.Count; n++)
        {
            var i = run.Course.Items[n];
            if (i.D > run.You.D + run.You.Speed * 1.7 + 6)
                break;
            if (!i.Done && !(i is Arena))
                near.Items.Add((Item)Copy(i, done));
        }
        var copy = (Run)Copy(run, done);
        return copy;
    }

    static object Copy(object old, Dictionary<object, object> done)
    {
        if (old == null || shared.Any(s => s.IsInstanceOfType(old)))
            return old;
        if (done.TryGetValue(old, out var copy))
            return copy;
        copy = done[old] = clone(old);
        if (copy is object[] list)
            for (int i = 0; i < list.Length; i++)
                list[i] = Copy(list[i], done);
        else if (!(copy is Array))
            foreach (var part in parts.GetOrAdd(old.GetType(), Parts))
                part.SetValue(copy, Copy(part.GetValue(old), done));
        return copy;
    }

    static FieldInfo[] Parts(Type type)
    {
        var found = new List<FieldInfo>();
        for (; type != null; type = type.BaseType)
            found.AddRange(
                type.GetFields(BindingFlags.Instance | BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(f => !f.FieldType.IsValueType)
            );
        return found.ToArray();
    }
}
