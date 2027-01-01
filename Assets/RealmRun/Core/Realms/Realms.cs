using System;
using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>Every realm there is, and which one is behind which gate. A public class that is a Realm is in it by being there.</summary>
    public static class Realms
    {
        public static readonly IReadOnlyList<Realm> All = typeof(Realm)
            .Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Realm)) && t.IsPublic && !t.IsAbstract)
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .Select(t => (Realm)Activator.CreateInstance(t))
            .ToArray();

        static readonly Realm[] behind = Tuning.Gates.Select((_, tier) => All.FirstOrDefault(r => r.LiesBehind(tier))).ToArray();

        public static Realm Behind(int tier) => behind[tier];
    }
}
