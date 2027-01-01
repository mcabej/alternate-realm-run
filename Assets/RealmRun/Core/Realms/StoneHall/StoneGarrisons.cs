namespace RealmRun
{
    static class StoneGarrisons
    {
        static readonly FoeMaker Goon = (x, z, tough, hardy) => new Goon(x, z, tough, hardy);
        static readonly FoeMaker Blade = (x, z, tough, hardy) => new Blade(x, z, tough, hardy);
        static readonly FoeMaker Twin = (x, z, tough, hardy) => new Twin(x, z, tough, hardy);
        static readonly FoeMaker Brute = (x, z, tough, hardy) => new Brute(x, z, tough, hardy);

        public static readonly Garrison[] All =
        {
            new Garrison(
                1.3,
                new Post(new[] { Goon, Goon }, new[] { Goon, Blade, Goon }),
                new Post(new[] { Goon, Blade }, new[] { Goon, Brute, Goon }, new[] { Goon, Twin, Goon })
            ),
            new Garrison(
                2.1,
                new Post(new[] { Goon, Blade }, new[] { Goon, Blade, Goon }, new[] { Goon, Twin, Goon }),
                new Post(new[] { Goon, Twin }, new[] { Goon, Brute, Blade }, new[] { Blade, Twin, Goon })
            ),
            new Garrison(
                2.9,
                new Post(new[] { Goon, Twin }, new[] { Blade, Twin, Goon }, new[] { Goon, Brute, Goon }),
                new Post(new[] { Goon, Blade, Goon }, new[] { Blade, Brute, Goon }, new[] { Twin, Brute, Goon })
            ),
            new Garrison(
                3.7,
                new Post(new[] { Goon, Blade }, new[] { Blade, Twin, Goon }, new[] { Blade, Brute, Goon }),
                new Post(new[] { Goon, Twin, Goon }, new[] { Twin, Brute, Blade }, new[] { Blade, Brute, Twin })
            ),
            new Garrison(
                4.7,
                new Post(new[] { Goon, Blade, Goon }, new[] { Blade, Twin, Blade }, new[] { Blade, Brute, Twin }),
                new Post(new[] { Blade, Goon, Twin }, new[] { Twin, Brute, Twin }, new[] { Blade, Brute, Twin })
            ),
            new Garrison(
                double.PositiveInfinity,
                new Post(new[] { Blade, Goon, Twin }, new[] { Twin, Brute, Blade }, new[] { Twin, Brute, Twin }),
                new Post(new[] { Twin, Blade, Goon, Blade }, new[] { Brute, Twin, Brute }, new[] { Twin, Brute, Brute })
            ),
        };
    }
}
