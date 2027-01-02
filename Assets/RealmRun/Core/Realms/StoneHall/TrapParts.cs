using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What the traps of the stone hall are built from.</summary>
    static class TrapParts
    {
        /// <summary>Ram: its face is at its origin, and the rest goes off along +X. ChainLinks, SpikeBed, FireGrate and WeakSlab are a metre of it, the chain downwards. The points of the Portcullis are at its origin.</summary>
        public static readonly Model Boulder = Trap("Boulder"),
            Ball = Trap("WreckingBall"),
            ChainLinks = Trap("ChainLinks"),
            Gantry = Trap("Gantry"),
            Ram = Trap("Ram"),
            RamFrame = Trap("RamFrame"),
            SpikePlate = Trap("SpikePlate"),
            SpikeBed = Trap("SpikeBed"),
            DartWall = Trap("DartWall"),
            DartHoles = Trap("DartHoles"),
            Dart = Trap("Dart"),
            FireGrate = Trap("FireGrate"),
            Portcullis = Trap("Portcullis"),
            GateRail = Trap("GateRail"),
            WeakSlab = new Model("WeakSlab", Finish.Brink, "Traps", "Traps"); // the light of the pit comes up through its cracks, as it does along a brink

        public static readonly IReadOnlyList<Part> All = new Part[]
        {
            Boulder,
            Ball,
            ChainLinks,
            Gantry,
            Ram,
            RamFrame,
            SpikePlate,
            SpikeBed,
            DartWall,
            DartHoles,
            Dart,
            FireGrate,
            Portcullis,
            GateRail,
            WeakSlab,
        };

        static Model Trap(string name) => new Model(name, Finish.Threat, "Traps", "Traps");
    }
}
