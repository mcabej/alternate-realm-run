using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RealmRun
{
    /// <summary>One thing somebody made that the game uses.</summary>
    sealed class Work
    {
        public string Name,
            Link,
            Licence;
        public readonly List<string> Uses = new List<string>();
    }

    /// <summary>Somebody who made things the game uses.</summary>
    sealed class Maker
    {
        public string Name;
        public readonly List<Work> Works = new List<Work>();

        static readonly Regex link = new Regex(@"^\[(.*)\]\((https?://[^)]+)\)$");

        /// <summary>Reads the tables in Resources/Credits.md, so whatever is added to that list is on the credits screen too. Whoever made the most comes first.</summary>
        public static List<Maker> ReadAll()
        {
            var makers = new List<Maker>();
            foreach (var line in Resources.Load<TextAsset>("Credits").text.Split('\n'))
            {
                var cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (!line.StartsWith("|") || cells.Length != 4 || cells[0] == "In the game" || cells[0].StartsWith("---"))
                    continue;
                string person = cells[2],
                    known = Known(person);
                var maker = makers.Find(m => Known(m.Name) == known);
                if (maker == null)
                    makers.Add(maker = new Maker { Name = person });
                else if (person.Length > maker.Name.Length)
                    maker.Name = person;
                var found = link.Match(cells[1]);
                string name = found.Success ? found.Groups[1].Value : cells[1],
                    url = found.Success ? found.Groups[2].Value : null;
                var work = maker.Works.Find(w => w.Name == name && w.Link == url);
                if (work == null)
                    maker.Works.Add(
                        work = new Work
                        {
                            Name = name,
                            Link = url,
                            Licence = cells[3],
                        }
                    );
                if (!work.Uses.Contains(cells[0]))
                    work.Uses.Add(cells[0]);
            }
            return makers.OrderByDescending(m => m.Works.Count).ToList(); // keeps the list's order between equals
        }

        static string Known(string person) => person.Split('(')[0].Trim(); // some are listed with a second name after the first
    }
}
