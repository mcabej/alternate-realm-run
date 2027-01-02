using System;

namespace RealmRun
{
    /// <summary>Somebody nobody thought of. Chance picks, but colours go together and nothing stands at its very end, so it is always somebody you could want to be.</summary>
    public sealed class Whim
    {
        readonly Func<double> chance;

        /// <param name="chance">From 0 up to 1.</param>
        public Whim(Func<double> chance) => this.chance = chance;

        public Looks Make(bool feminine)
        {
            var l = new Looks();
            foreach (var slot in Wardrobe.Slots)
                l[slot] = slot.Choices[0];
            string usual = feminine ? "Soft" : "Keen";
            l[Wardrobe.Face] = chance() < 0.85 ? Wardrobe.Face.Find(usual) : Any(Wardrobe.Face);
            l[Wardrobe.Eyes] = chance() < 0.6 ? Wardrobe.Eyes.Choices[0] : Any(Wardrobe.Eyes);
            l[Wardrobe.Ears] = chance() < 0.8 ? Wardrobe.Ears.Choices[0] : Any(Wardrobe.Ears);
            l[Wardrobe.Fringe] = Any(Wardrobe.Fringe, skipNone: true);
            do l[Wardrobe.Back] = Any(Wardrobe.Back, skipNone: true);
            while (!feminine && l[Wardrobe.Back].Id == "BackTwin"); // he can have it, but it takes somebody who means it
            do l[Wardrobe.Outfit] = Any(Wardrobe.Outfit);
            while (!feminine && l[Wardrobe.Outfit].Id == "Gown");
            if (chance() < 0.3)
                l[Wardrobe.Over] = Any(Wardrobe.Over, skipNone: true);
            if (chance() < 0.35)
                l[Wardrobe.Mark] = Any(Wardrobe.Mark, skipNone: true);
            if (chance() < 0.2)
                l[Wardrobe.Top] = Any(Wardrobe.Top, skipNone: true);
            if (!feminine && chance() < 0.25)
                l[Wardrobe.Beard] = Any(Wardrobe.Beard, skipNone: true);

            foreach (var s in Slides.All)
                l[s] = (int)((chance() + chance() - 1) * 60); // most often near the middle
            int way = feminine ? 1 : -1; // what tells a woman from a man never goes against her or him
            l[Slides.Frame] = way * (int)(70 + chance() * 30);
            foreach (var s in new[] { Slides.Hips, Slides.Chest })
                l[s] = way * Math.Abs(l[s]);
            foreach (var s in new[] { Slides.Shoulders, Slides.Waist, Slides.Jaw })
                l[s] = -way * Math.Abs(l[s]);

            l[Dyes.Skin] = Of(Dyes.Skin, chance() < 0.9 ? 10 : Dyes.Skin.Colours.Length); // the last ones belong to no people on earth
            l[Dyes.Hair] = Of(Dyes.Hair);
            l[Dyes.Tips] = chance() < 0.6 ? l[Dyes.Hair] : Of(Dyes.Tips);
            l[Dyes.Brows] = l[Dyes.Hair];
            l[Dyes.EyeLeft] = Of(Dyes.EyeLeft);
            l[Dyes.EyeRight] = chance() < 0.85 ? l[Dyes.EyeLeft] : Of(Dyes.EyeRight);
            l[Dyes.Trim] = chance() < 0.5 ? Nearest(Dyes.Trim, l[Dyes.EyeLeft]) : Of(Dyes.Trim);
            l[Dyes.Mark] = Nearest(Dyes.Mark, l[Dyes.Trim]);
            l[Dyes.Cloth] = Of(Dyes.Cloth);
            l[Dyes.Under] = Dyes.Under.Colours[(int)(chance() * 3)]; // dark and plain, so the rest stands out
            l[Dyes.Leather] = Dyes.Leather.Colours[5 + (int)(chance() * 2)];
            l[Dyes.Metal] = Of(Dyes.Metal);
            l[Dyes.Over] = Of(Dyes.Over);
            return l;
        }

        Choice Any(Slot slot, bool skipNone = false)
        {
            while (true)
            {
                var c = slot.Choices[(int)(chance() * slot.Choices.Count)];
                if (!skipNone || !c.None)
                    return c;
            }
        }

        int Of(Dye dye, int first = int.MaxValue) => dye.Colours[(int)(chance() * Math.Min(first, dye.Colours.Length))];

        static int Nearest(Dye dye, int to)
        {
            int best = dye.Colours[0];
            foreach (int c in dye.Colours)
                if (Apart(c, to) < Apart(best, to))
                    best = c;
            return best;
        }

        static int Apart(int a, int b)
        {
            int r = (a >> 16) - (b >> 16),
                g = (a >> 8 & 255) - (b >> 8 & 255),
                u = (a & 255) - (b & 255);
            return r * r + g * g + u * u;
        }
    }
}
