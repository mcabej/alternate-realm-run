using System.Linq;

namespace RealmRun
{
    static class StoneGarrisons
    {
        // Gate D. Cuts first, then a mix of cuts and one kind of black blow
        static readonly Garrison crowded = new Garrison(
                1.3,
                new Post(
                    new[] { Guards.Goon, Guards.YoungBlade, Guards.Goon, Guards.Goon },
                    new[] { Guards.Goon, Guards.YoungBlade, Guards.Goon }
                )
                {
                    Crowded = true,
                },
                new Post(
                    new[] { Guards.Goon, Guards.Goon },
                    new[] { Guards.Goon, Guards.YoungBrute, Guards.Goon },
                    new[] { Guards.Goon, Guards.YoungTwin, Guards.Goon }
                )
                {
                    Crowded = true,
                }
            ),
            // Gate D without the trial
            sparse = new Garrison(
                1.3,
                new Post(new[] { Guards.Goon, Guards.Goon }, new[] { Guards.Goon, Guards.Blade, Guards.Goon }),
                new Post(
                    new[] { Guards.Goon, Guards.Blade },
                    new[] { Guards.Goon, Guards.Brute, Guards.Goon },
                    new[] { Guards.Goon, Guards.Twin, Guards.Goon }
                )
            );

        static readonly Garrison[] later =
        {
            new Garrison(
                2.1,
                new Post(
                    new[] { Guards.Goon, Guards.Blade },
                    new[] { Guards.Goon, Guards.Blade, Guards.Goon },
                    new[] { Guards.Goon, Guards.Twin, Guards.Goon }
                ),
                new Post(
                    new[] { Guards.Goon, Guards.Twin },
                    new[] { Guards.Goon, Guards.Brute, Guards.Blade },
                    new[] { Guards.Blade, Guards.Twin, Guards.Goon }
                )
            ),
            new Garrison(
                2.9,
                new Post(
                    new[] { Guards.Goon, Guards.Twin },
                    new[] { Guards.Blade, Guards.Twin, Guards.Goon },
                    new[] { Guards.Goon, Guards.Brute, Guards.Goon }
                ),
                new Post(
                    new[] { Guards.Goon, Guards.Blade, Guards.Goon },
                    new[] { Guards.Blade, Guards.Brute, Guards.Goon },
                    new[] { Guards.Twin, Guards.Brute, Guards.Goon }
                )
            ),
            new Garrison(
                3.7,
                new Post(
                    new[] { Guards.Goon, Guards.Blade },
                    new[] { Guards.Blade, Guards.Twin, Guards.Goon },
                    new[] { Guards.Blade, Guards.Brute, Guards.Goon }
                ),
                new Post(
                    new[] { Guards.Goon, Guards.Twin, Guards.Goon },
                    new[] { Guards.Twin, Guards.Brute, Guards.Blade },
                    new[] { Guards.Blade, Guards.Brute, Guards.Twin }
                )
            ),
            new Garrison(
                4.7,
                new Post(
                    new[] { Guards.Goon, Guards.Blade, Guards.Goon },
                    new[] { Guards.Blade, Guards.Twin, Guards.Blade },
                    new[] { Guards.Blade, Guards.Brute, Guards.Twin }
                ),
                new Post(
                    new[] { Guards.Blade, Guards.Goon, Guards.Twin },
                    new[] { Guards.Twin, Guards.Brute, Guards.Twin },
                    new[] { Guards.Blade, Guards.Brute, Guards.Twin }
                )
            ),
            new Garrison(
                double.PositiveInfinity,
                new Post(
                    new[] { Guards.Blade, Guards.Goon, Guards.Twin },
                    new[] { Guards.Twin, Guards.Brute, Guards.Blade },
                    new[] { Guards.Twin, Guards.Brute, Guards.Twin }
                ),
                new Post(
                    new[] { Guards.Twin, Guards.Blade, Guards.Goon, Guards.Blade },
                    new[] { Guards.Brute, Guards.Twin, Guards.Brute },
                    new[] { Guards.Twin, Guards.Brute, Guards.Brute }
                )
            ),
        };

        public static readonly Garrison[] All = later.Prepend(crowded).ToArray(),
            Sparse = later.Prepend(sparse).ToArray();
    }
}
