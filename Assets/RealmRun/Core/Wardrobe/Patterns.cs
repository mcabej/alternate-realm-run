using System.Collections.Generic;
using System.Linq;

namespace RealmRun
{
    /// <summary>Which meshes somebody is put together from.</summary>
    public static class Patterns
    {
        // a file each
        static readonly Slot[] whole = { Wardrobe.Fringe, Wardrobe.Back, Wardrobe.Top, Wardrobe.Over };

        // they lie on a face, so every face has its own of them in its file
        static readonly Slot[] onFaces = { Wardrobe.Beard, Wardrobe.Mark };

        // up to the chin, so only the top of a neck shows
        static readonly HashSet<string> closed = new HashSet<string> { "Coat", "Gown" };
        const string Neck = "Neck",
            Throat = "Throat";

        /// <summary>The outfit comes last. It brings the skeleton, and a picture of its own.</summary>
        public static List<Pattern> Of(Looks looks)
        {
            string face = looks[Wardrobe.Face].Id,
                outfit = looks[Wardrobe.Outfit].Id;
            var all = new List<Pattern> { new Pattern(face, face), new Pattern(face, closed.Contains(outfit) ? Throat : Neck) };
            foreach (var slot in onFaces)
                if (!looks[slot].None)
                    all.Add(new Pattern(face, looks[slot].Id));
            foreach (var slot in whole)
                if (!looks[slot].None)
                    all.Add(new Pattern(looks[slot].Id, looks[slot].Id));
            all.Add(new Pattern(outfit, outfit));
            return all;
        }

        /// <summary>Everything anybody could be put together from.</summary>
        public static IEnumerable<Pattern> All
        {
            get
            {
                foreach (var face in Wardrobe.Face.Choices)
                foreach (
                    string mesh in onFaces
                        .SelectMany(s => s.Choices)
                        .Where(c => !c.None)
                        .Select(c => c.Id)
                        .Concat(new[] { face.Id, Neck, Throat })
                )
                    yield return new Pattern(face.Id, mesh);
                foreach (var one in whole.Append(Wardrobe.Outfit).SelectMany(s => s.Choices).Where(c => !c.None))
                    yield return new Pattern(one.Id, one.Id);
            }
        }
    }
}
