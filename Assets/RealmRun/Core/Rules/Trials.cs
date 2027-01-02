using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Every change that waits for a verdict, in the order the dev menu shows them.</summary>
    public static class Trials
    {
        public static readonly Trial GentlerD = new Trial("Gentler gate D", "5 lives, and a shorter, steadier king");

        public static readonly IReadOnlyList<Trial> All = new[] { GentlerD };
    }
}
