using static RealmRun.FoeKind;

namespace RealmRun
{
    /// <summary>Who you meet in the group fights.</summary>
    public static partial class FightTuning
    {
        /// <summary>Who waits at the first and second stop, by how nasty the gate is.</summary>
        public static readonly FoeKind[][][][] Groups =
        {
            new[] { new[] { new[] { Goon, Blade, Goon } }, new[] { new[] { Goon, Brute, Goon }, new[] { Goon, Twin, Goon } } },
            new[]
            {
                new[] { new[] { Goon, Blade, Goon }, new[] { Goon, Twin, Goon } },
                new[] { new[] { Goon, Brute, Blade }, new[] { Blade, Twin, Goon } },
            },
            new[]
            {
                new[] { new[] { Blade, Twin, Goon }, new[] { Goon, Brute, Goon } },
                new[] { new[] { Blade, Brute, Goon }, new[] { Twin, Brute, Goon } },
            },
            new[]
            {
                new[] { new[] { Blade, Twin, Goon }, new[] { Blade, Brute, Goon } },
                new[] { new[] { Twin, Brute, Blade }, new[] { Blade, Brute, Twin } },
            },
            new[]
            {
                new[] { new[] { Blade, Twin, Blade }, new[] { Blade, Brute, Twin } },
                new[] { new[] { Twin, Brute, Twin }, new[] { Blade, Brute, Twin } },
            },
            new[]
            {
                new[] { new[] { Twin, Brute, Blade }, new[] { Twin, Brute, Twin } },
                new[] { new[] { Brute, Twin, Brute }, new[] { Twin, Brute, Brute } },
            },
        };

        /// <summary>Who steps in as others fall.</summary>
        public static readonly FoeKind[][][] More =
        {
            new[] { new[] { Goon, Goon }, new[] { Goon, Blade } },
            new[] { new[] { Goon, Blade }, new[] { Goon, Twin } },
            new[] { new[] { Goon, Twin }, new[] { Goon, Blade, Goon } },
            new[] { new[] { Goon, Blade }, new[] { Goon, Twin, Goon } },
            new[] { new[] { Goon, Blade, Goon }, new[] { Blade, Goon, Twin } },
            new[] { new[] { Blade, Goon, Twin }, new[] { Twin, Blade, Goon, Blade } },
        };
    }
}
