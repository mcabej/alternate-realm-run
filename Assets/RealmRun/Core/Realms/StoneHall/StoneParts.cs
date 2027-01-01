using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What the stone hall is built from.</summary>
    public static class StoneParts
    {
        public static readonly Model Wall = new Model("Wall", Finish.Brick, "Tiles/Brick"),
            Pillar = new Model("Pillar", Finish.Stone),
            Cornice = new Model("Cornice", Finish.Trim, "Tiles/Deck"),
            Skirting = new Model("Skirting", Finish.Trim, "Tiles/Deck"),
            Torch = new Model("Torch", Finish.Stone),
            Beast = new Model("Beast", Finish.Stone),
            Banner = new Model("Banner", Finish.Stone),
            Lip = new Model("Lip", Finish.Brink, "Tiles/Deck"),
            Barrier = new Model("Barrier", Finish.Threat),
            Beam = new Model("Beam", Finish.Threat),
            Post = new Model("Post", Finish.Threat),
            MonolithFace = new Model("MonolithFace", Finish.Threat),
            Saw = new Model("Saw", Finish.Threat),
            Track = new Model("Track", Finish.Threat);

        public static readonly Block Ground = new Block("Ground", "Tiles/Floor", 4),
            Dressed = new Block("Dressed", "Tiles/Deck", 2.5f),
            Void = new Block("Void", "Tiles/Deck", 9);

        public static readonly IReadOnlyList<Part> All = new Part[]
        {
            Wall,
            Pillar,
            Cornice,
            Skirting,
            Torch,
            Beast,
            Banner,
            Lip,
            Barrier,
            Beam,
            Post,
            MonolithFace,
            Saw,
            Track,
            Ground,
            Dressed,
            Void,
        };
    }
}
