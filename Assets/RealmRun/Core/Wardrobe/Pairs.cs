using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Everything that goes together until it is split.</summary>
    public static class Pairs
    {
        public static readonly Pair Eyes = new Pair(Dyes.EyeLeft, Dyes.EyeRight),
            Hair = new Pair(Dyes.Hair, Dyes.Tips);

        public static readonly IReadOnlyList<Pair> All = new[] { Eyes, Hair };
    }
}
