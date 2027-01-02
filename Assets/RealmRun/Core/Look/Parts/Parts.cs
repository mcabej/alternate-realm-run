using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>What every realm can use.</summary>
    public static class Parts
    {
        public static readonly HeldModel Sword = new HeldModel("Sword", Finish.Steel),
            Hammer = new HeldModel("Hammer", Finish.Steel),
            Hook = new HeldModel("Hook", Finish.Steel),
            Saber = new HeldModel("Saber", Finish.Steel),
            Lance = new HeldModel("Lance", Finish.Steel),
            Greatsword = new HeldModel("Greatsword", Finish.Steel),
            TwinBlade = new HeldModel("TwinBlade", Finish.Steel),
            Cleaver = new HeldModel("Cleaver", Finish.Steel),
            KingSword = new HeldModel("KingSword", Finish.Steel),
            Shield = new HeldModel("Shield", Finish.Steel),
            Chain = new HeldModel("Chain", Finish.Charged);

        public static readonly Model Flame = new Model("Flame", Finish.Stone),
            Archway = new Model("Archway", Finish.Stone),
            Statue = new Model("Statue", Finish.Stone),
            Crystals = new Model("Crystals", Finish.Stone),
            Portal = new Model("Portal", Finish.Stone);

        public static readonly LightCard Slash = new LightCard(LightKind.Slash, 10),
            Wave = new LightCard(LightKind.Wave, 10),
            Glint = new LightCard(LightKind.Glint, 10),
            Burst = new LightCard(LightKind.Burst, 10),
            Ring = new LightCard(LightKind.Ring, 10),
            Reticle = new LightCard(LightKind.Reticle, -25),
            Sigil = new LightCard(LightKind.Sigil, -30),
            Strip = new LightCard(LightKind.Strip, -20),
            Alert = new LightCard(LightKind.Alert, 10),
            Bar = new LightCard(LightKind.Bar, 10),
            Puff = new LightCard(LightKind.Puff, 0, facesYou: true),
            Veil = new LightCard(LightKind.Veil, 0),
            Rend = new LightCard(LightKind.Rend, 10),
            Pull = new LightCard(LightKind.Pull, 11),
            Shade = new LightCard(LightKind.Shade, -22),
            Jet = new LightCard(LightKind.Jet, 5), // this one lights the hall, and what burns round it does not
            JetEdge = new LightCard(LightKind.Jet, 5);

        public static readonly Gem Gem = new Gem();
        public static readonly Rubble Rubble = new Rubble();

        public static readonly IReadOnlyList<Part> All = new Part[]
        {
            Sword,
            Hammer,
            Hook,
            Saber,
            Lance,
            Greatsword,
            TwinBlade,
            Cleaver,
            KingSword,
            Shield,
            Chain,
            Flame,
            Archway,
            Statue,
            Crystals,
            Portal,
            Slash,
            Wave,
            Glint,
            Burst,
            Ring,
            Reticle,
            Sigil,
            Strip,
            Alert,
            Bar,
            Puff,
            Veil,
            Rend,
            Pull,
            Shade,
            Jet,
            JetEdge,
            Gem,
            Rubble,
        };
    }
}
