using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Every realm there is, and which one is behind which gate.</summary>
    public static class Realms
    {
        static readonly Realm stoneHall = new StoneHall();

        public static readonly IReadOnlyList<Realm> All = new[]
        {
            stoneHall,
            new Forest(), // no gate leads here yet
        };

        public static Realm Behind(int tier) => stoneHall;
    }
}
