using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>One thing somebody made that the game uses.</summary>
    public sealed class Work
    {
        public readonly string Name,
            Link,
            Licence;
        public readonly List<string> Uses = new List<string>();

        /// <param name="link">Where the original is, or null.</param>
        public Work(string name, string link, string licence)
        {
            Name = name;
            Link = link;
            Licence = licence;
        }
    }
}
