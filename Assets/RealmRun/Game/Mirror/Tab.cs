using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>One sign of the mirror's page, and the words under it.</summary>
    sealed class Tab
    {
        const float Behind = 142; // degrees: his back, and still a little of his face

        public readonly string Name;
        public readonly Glyph Sign;
        public readonly IReadOnlyList<Section> Sections;

        /// <summary>How large its words are. The first choice of all gets the largest.</summary>
        public int Letters { get; private set; } = 21;

        /// <summary>What it opens with for somebody who looks like this.</summary>
        public Section First(Looks looks) => Sections.First(s => s.About(looks));

        Tab(string name, Glyph sign, params Section[] sections)
        {
            Name = name;
            Sign = sign;
            Sections = sections;
        }

        public static readonly IReadOnlyList<Tab> All = new[]
        {
            new Tab("Start", Glyphs.Start, Section.Starts(true), Section.Starts(false)) { Letters = 29 },
            new Tab("Body", Glyphs.Body, Section.Of("Body", Slides.Body, MirrorView.Whole)),
            new Tab(
                "Face",
                Glyphs.Face,
                Section.Of(Wardrobe.Face, MirrorView.Head),
                Section.Of(Dyes.Skin, MirrorView.Head),
                Section.Of("Features", Slides.Face, MirrorView.Head)
            ),
            new Tab(
                "Eyes",
                Glyphs.Eyes,
                Section.Of(Wardrobe.Eyes, MirrorView.Head),
                Section.Of(Dyes.EyeLeft, MirrorView.Head, "Colour"),
                Section.Of("Shape", Slides.Eyes, MirrorView.Head)
            ),
            new Tab(
                "Hair",
                Glyphs.Hair,
                Section.Of(Wardrobe.Fringe, MirrorView.Head),
                Section.Of(Wardrobe.Back, MirrorView.Bust, turn: Behind),
                Section.Of(Dyes.Hair, MirrorView.Head, "Colour"),
                Section.Of(Wardrobe.Beard, MirrorView.Head),
                Section.Of(Dyes.Brows, MirrorView.Head, "Brows")
            ),
            new Tab(
                "Marks",
                Glyphs.Marks,
                Section.Of(Wardrobe.Mark, MirrorView.Head),
                Section.Of(Dyes.Mark, MirrorView.Head, "Its colour", of: Wardrobe.Mark),
                Section.Of(Wardrobe.Top, MirrorView.Head),
                Section.Of(Dyes.Over, MirrorView.Head, "Its colour", of: Wardrobe.Top),
                Section.Of(Wardrobe.Ears, MirrorView.Head, turn: 38)
            ),
            new Tab(
                "Outfit",
                Glyphs.Outfit,
                Section.Of(Wardrobe.Outfit, MirrorView.Whole),
                Section.Of(Wardrobe.Over, MirrorView.Whole, turn: Behind),
                Section.Of(Dyes.Over, MirrorView.Whole, "Its colour", Behind, Wardrobe.Over),
                Section.Of(Dyes.Cloth, MirrorView.Whole),
                Section.Of(Dyes.Under, MirrorView.Whole),
                Section.Of(Dyes.Leather, MirrorView.Whole),
                Section.Of(Dyes.Metal, MirrorView.Whole),
                Section.Of(Dyes.Trim, MirrorView.Whole)
            ),
        };
    }
}
