namespace RealmRun
{
    static class ForestGarrisons
    {
        static readonly FoeMaker Goon = (x, z, tough, hardy) => new Goon(x, z, tough, hardy);
        static readonly FoeMaker Blade = (x, z, tough, hardy) => new Blade(x, z, tough, hardy);
        static readonly FoeMaker Twin = (x, z, tough, hardy) => new Twin(x, z, tough, hardy);
        static readonly FoeMaker Brute = (x, z, tough, hardy) => new Brute(x, z, tough, hardy);

        public static readonly Garrison[] All =
        {
            new Garrison(
                2.5,
                new Post(new[] { Goon, Goon }, new[] { Goon, Blade, Goon }, new[] { Goon, Twin, Goon }),
                new Post(new[] { Goon, Blade }, new[] { Goon, Brute, Goon }, new[] { Blade, Twin, Goon })
            ),
            new Garrison(
                double.PositiveInfinity,
                new Post(new[] { Goon, Blade, Goon }, new[] { Blade, Twin, Blade }, new[] { Blade, Brute, Goon }),
                new Post(new[] { Blade, Goon, Twin }, new[] { Twin, Brute, Blade }, new[] { Blade, Brute, Twin })
            ),
        };
    }
}
