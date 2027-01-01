using RealmRun;

static class LedgePieces
{
    const double H = Tuning.HalfWidth;

    /// <summary>How high its platform is, with a gull above it.</summary>
    public const double Terrace = 1.9;

    /// <summary>And the stones in a gap, with one above them.</summary>
    public const double Low = 0.2;

    static Piece Flock(string name, double level) =>
        new Piece(
            name,
            level,
            60,
            p =>
            {
                p.Put(14, new Gull { X = 0 });
                p.Pit(20, -H, H, 6.5);
                p.Put(36, new Gull { X = -1.5 });
                p.Pit(40, -H, 0.5, 9);
                p.Put(44, new Gull { X = 2 });
                p.Put(46, new Gull { X = -2 });
                p.Enemy(52, 3);
                p.Enemy(53, -3);
                p.Put(57, new Gull { X = 1 });
            }
        );

    /// <summary>Nobody climbs in it, and still it cannot be crossed without a wall.</summary>
    public static readonly Piece Abyss = new Piece(
        "abyss",
        1,
        40,
        p =>
        {
            p.Enemy(3, 0);
            p.Pit(8, -H, H, 24);
        }
    );

    public static readonly Piece[] All =
    {
        Abyss,
        new Piece(
            "stones", // as long a gap, with something to land on
            1,
            40,
            p =>
            {
                p.Enemy(3, 0);
                p.Pit(8, -H, H, 24);
                p.Deck(14.5, -1.5, 1.5, 6, Low, true);
                p.Deck(26.5, -1.5, 1.5, 6, Low, true);
                p.Put(31, new Gull { X = 0, Y = Low });
            }
        ),
        Flock("flock", 1),
        Flock("bigger", 3),
        Flock("biggest", 4.5),
        new Piece(
            "terrace",
            1,
            34,
            p =>
            {
                p.Deck(5, -H, -0.5, 20, Terrace);
                p.Put(18, new Gull { X = -2, Y = Terrace });
                p.Put(30, new Gull { X = -2 }); // the platform is in its way
                p.Enemy(21, 3);
                p.Enemy(24, 3);
            }
        ),
    };
}
