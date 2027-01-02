using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What the traps of the stone hall are built from.</summary>
    static class TrapParts
    {
        /// <summary>Ram: its face is at its origin, and the rest goes off along +X. ChainLinks and SpikeBed are a metre of it, the chain downwards.</summary>
        public static readonly Model Boulder = Trap("Boulder"),
            Ball = Trap("WreckingBall"),
            ChainLinks = Trap("ChainLinks"),
            Gantry = Trap("Gantry"),
            Ram = Trap("Ram"),
            RamFrame = Trap("RamFrame"),
            SpikePlate = Trap("SpikePlate"),
            SpikeBed = Trap("SpikeBed");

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
        };

        static Model Trap(string name) => new Model(name, Finish.Threat, "Traps", "Traps");
    }
}
