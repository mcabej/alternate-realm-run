using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Keeps what was taken out of the wardrobe at hand, so trying something on again costs nothing.</summary>
    sealed class Rack
    {
        readonly Dictionary<string, Garment> all = new Dictionary<string, Garment>();

        public Garment this[Pattern pattern] =>
            all.TryGetValue(pattern.ToString(), out var g) ? g : all[pattern.ToString()] = new Garment(pattern);
    }
}
