using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What the forest is made of.</summary>
    static class ForestParts
    {
        const string file = "Forest",
            bark = "Tiles/Bark",
            rock = "Tiles/MossRock",
            fern = "Forest/Fern",
            glow = "Forest/Shrooms",
            canopy = "Forest/Canopy";

        // As red at its edges as any other danger, but with a picture that has no alpha to cut by
        static readonly Finish danger = new Finish
        {
            Alpha = Alpha.Nothing,
            Rim = Finish.Threat.Rim,
            Shade = Finish.Threat.Shade,
            Fire = Finish.Threat.Fire,
            Edge = Finish.Threat.Edge,
            Lift = Finish.Threat.Lift,
            Beacon = Finish.Threat.Beacon,
        };

        static Model Of(string name, Finish finish, string picture) => new Model(name, finish, picture, file);

        public static readonly Model BankA = Of("BankA", Finish.Brick, rock),
            BankB = Of("BankB", Finish.Brick, rock),
            RootsA = Of("RootsA", Finish.Trim, bark),
            RootsB = Of("RootsB", Finish.Trim, bark),
            TreeA = Of("TreeA", Finish.Trim, bark),
            TreeB = Of("TreeB", Finish.Trim, bark),
            TreeC = Of("TreeC", Finish.Trim, bark),
            TreeD = Of("TreeD", Finish.Trim, bark),
            CrownB = Of("CrownB", Finish.Stone, canopy),
            CrownD = Of("CrownD", Finish.Stone, canopy),
            Fern = Of("Fern", Finish.Stone, fern),
            Reed = Of("Reed", Finish.Stone, fern),
            Shrooms = Of("Shrooms", Finish.Stone, glow),
            Shelf = Of("Shelf", Finish.Stone, glow),
            Brink = Of("Brink", Finish.Brink, rock),
            Log = Of("Log", danger, bark),
            Bough = Of("Bough", danger, bark),
            Stake = Of("Stake", danger, bark),
            Bramble = Of("Bramble", danger, bark),
            Rut = Of("Rut", danger, bark),
            Crag = Of("Crag", danger, rock);

        public static readonly Block Floor = new Block("ForestFloor", "ForestFloor", 4),
            Rock = new Block("ForestRock", "MossRock", 3),
            Depths = new Block("ForestDepths", "MossRock", 9);

        public static readonly IReadOnlyList<Part> All = new Part[]
        {
            BankA,
            BankB,
            RootsA,
            RootsB,
            TreeA,
            TreeB,
            TreeC,
            TreeD,
            CrownB,
            CrownD,
            Fern,
            Reed,
            Shrooms,
            Shelf,
            Brink,
            Log,
            Bough,
            Stake,
            Bramble,
            Rut,
            Crag,
            Floor,
            Rock,
            Depths,
        };
    }
}
