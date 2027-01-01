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
            Log = Of("Log", Finish.Blunt, bark),
            Bough = Of("Bough", Finish.Blunt, bark),
            Stake = Of("Stake", Finish.Blunt, bark),
            Bramble = Of("Bramble", Finish.Blunt, bark),
            Rut = Of("Rut", Finish.Blunt, bark),
            Crag = Of("Crag", Finish.Blunt, rock);

        public static readonly Block Floor = new Block("ForestFloor", "Tiles/ForestFloor", 4),
            Rock = new Block("ForestRock", rock, 3),
            Depths = new Block("ForestDepths", rock, 9);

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
