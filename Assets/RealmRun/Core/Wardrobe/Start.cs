using System.Globalization;

namespace RealmRun
{
    /// <summary>Somebody to start from when you make your own.</summary>
    public sealed class Start
    {
        public readonly string Name;
        public readonly Looks Looks;

        internal Start(string name, string worn, string slides, params (Dye dye, int colour)[] dyes)
        {
            Name = name;
            Looks = new Looks();
            foreach (string id in worn.Split(' '))
            foreach (var slot in Wardrobe.Slots)
            foreach (var c in slot.Choices)
                if (c.Id == id || (c.None && id == "No" + slot.Id))
                    Looks[slot] = c;
            foreach (string set in slides.Split(' '))
            {
                string[] parts = set.Split('=');
                foreach (var s in Slides.All)
                    if (s.Id == parts[0])
                        Looks[s] = int.Parse(parts[1], CultureInfo.InvariantCulture);
            }
            foreach (var (dye, colour) in dyes)
                Looks[dye] = colour;
        }

        public override string ToString() => Name;
    }
}
