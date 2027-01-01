namespace RealmRun
{
    static class ForestGarrisons
    {
        public static readonly Garrison[] All =
        {
            new Garrison(
                2.5,
                new Post(
                    new[] { Guards.Goon, Guards.Goon },
                    new[] { Guards.Goon, Guards.Blade, Guards.Goon },
                    new[] { Guards.Goon, Guards.Twin, Guards.Goon }
                ),
                new Post(
                    new[] { Guards.Goon, Guards.Blade },
                    new[] { Guards.Goon, Guards.Brute, Guards.Goon },
                    new[] { Guards.Blade, Guards.Twin, Guards.Goon }
                )
            ),
            new Garrison(
                double.PositiveInfinity,
                new Post(
                    new[] { Guards.Goon, Guards.Blade, Guards.Goon },
                    new[] { Guards.Blade, Guards.Twin, Guards.Blade },
                    new[] { Guards.Blade, Guards.Brute, Guards.Goon }
                ),
                new Post(
                    new[] { Guards.Blade, Guards.Goon, Guards.Twin },
                    new[] { Guards.Twin, Guards.Brute, Guards.Blade },
                    new[] { Guards.Blade, Guards.Brute, Guards.Twin }
                )
            ),
        };
    }
}
