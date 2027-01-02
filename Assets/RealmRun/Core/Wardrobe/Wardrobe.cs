using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Everything somebody can be put together from. Art/Cast/pieces.py makes the models.</summary>
    public static class Wardrobe
    {
        static readonly Choice none = new Choice("", "None");

        public static readonly Slot Face = new Slot("Face", "Face", new Choice("Keen", "Keen"), new Choice("Soft", "Soft")),
            Eyes = new Slot(
                "Eyes",
                "Eyes",
                new Choice("Clear", "Clear"),
                new Choice("Slit", "Slit"),
                new Choice("Ring", "Ring"),
                new Choice("Star", "Star"),
                new Choice("Gate", "Gate")
            ),
            Ears = new Slot("Ears", "Ears", new Choice("Round", "Round"), new Choice("Long", "Long")),
            Fringe = new Slot(
                "Fringe",
                "Fringe",
                new Choice("FringeWild", "Wild"),
                new Choice("FringeSwept", "Swept"),
                new Choice("FringeSplit", "Split"),
                new Choice("FringeCut", "Cut"),
                new Choice("FringeSide", "Side"),
                none
            ),
            Back = new Slot(
                "Back",
                "Back",
                new Choice("BackWild", "Wild"),
                new Choice("BackShort", "Short"),
                new Choice("BackBob", "Bob"),
                new Choice("BackLong", "Long"),
                new Choice("BackTail", "High tail"),
                new Choice("BackTwin", "Twin tails"),
                new Choice("BackCrop", "Cropped"),
                none
            ),
            Beard = new Slot(
                "Beard",
                "Beard",
                none,
                new Choice("BeardFull", "Full"),
                new Choice("BeardChin", "Chin"),
                new Choice("BeardLip", "Lip")
            ),
            Mark = new Slot(
                "Mark",
                "Mark",
                none,
                new Choice("MarkScar", "Scar"),
                new Choice("MarkCross", "Cross"),
                new Choice("MarkFreckles", "Freckles"),
                new Choice("MarkStripe", "Stripe", Dyes.Mark),
                new Choice("MarkFangs", "Fangs", Dyes.Mark),
                new Choice("MarkGate", "Gate", Dyes.Mark),
                new Choice("MarkTears", "Tears", Dyes.Mark),
                new Choice("MarkShade", "Shade", Dyes.Mark)
            ),
            Top = new Slot(
                "Top",
                "Head",
                none,
                new Choice("TopCat", "Cat ears"),
                new Choice("TopHorns", "Horns", Dyes.Over),
                new Choice("TopCirclet", "Circlet")
            ),
            Outfit = new Slot(
                "Outfit",
                "Outfit",
                new Choice("Coat", "Hunter"),
                new Choice("Plate", "Knight"),
                new Choice("Iron", "Warlord"),
                new Choice("Ribbed", "Frost"),
                new Choice("Hoodie", "Hoodie"),
                new Choice("Gown", "Night gown")
            ),
            Over = new Slot("Over", "Over it", none, new Choice("Cape", "Cape", Dyes.Over), new Choice("Scarf", "Scarf", Dyes.Over));

        public static readonly IReadOnlyList<Slot> Slots = new[] { Face, Eyes, Ears, Fringe, Back, Beard, Mark, Top, Outfit, Over };
    }
}
