using System;
using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>Every realm there is, and which one is behind which gate. A public Realm that can be made from nothing is in it by being there.</summary>
    public static class Realms
    {
        public static readonly IReadOnlyList<Realm> All = typeof(Realm)
            .Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Realm)) && t.IsPublic && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null)
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .Select(t => (Realm)Activator.CreateInstance(t))
            .ToArray();

        static readonly Realm[] behind = Tuning.Gates.Select((_, tier) => All.FirstOrDefault(r => r.LiesBehind(tier))).ToArray();

        public static Realm Behind(int tier) =>
            behind[tier] ?? throw new InvalidOperationException($"No realm lies behind gate {Tuning.Gates[tier].Name}");
    }
}
