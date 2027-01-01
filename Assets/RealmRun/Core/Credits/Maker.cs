using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace RealmRun
{
    /// <summary>Somebody who made things the game uses.</summary>
    public sealed class Maker
    {
        static readonly Regex link = new Regex(@"^\[(\S.*)\]\((https?://[^)]+)\)$");

        public string Name { get; private set; }
        public readonly List<Work> Works = new List<Work>();

        Maker(string name) => Name = name;

        /// <summary>Everybody in the tables of these lists, whoever made the most first. Somebody with the same name in two lists is one maker.</summary>
        /// <exception cref="FormatException">A row does not say what it is in the game, what it was, by whom and under which licence.</exception>
        public static List<Maker> Read(IEnumerable<string> lists)
        {
            var makers = new List<Maker>();
            foreach (string list in lists)
            foreach (string line in list.Split('\n').Select(l => l.Trim()).Where(l => l.Contains("|")))
            {
                var cells = line.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (cells.Length != 4 || cells.Contains(""))
                    throw new FormatException("A credit needs four columns, and this one does not fill them: " + line);
                if (cells[0] != "In the game" && !cells[0].StartsWith("---"))
                    Called(cells[2], makers).Add(cells[0], cells[1], cells[3]);
            }
            return makers.OrderByDescending(m => m.Works.Count).ToList(); // keeps the lists' order between equals
        }

        static Maker Called(string name, List<Maker> makers)
        {
            var maker = makers.Find(m => Known(m.Name) == Known(name));
            if (maker == null)
                makers.Add(maker = new Maker(name));
            else if (name.Length > maker.Name.Length)
                maker.Name = name;
            return maker;
        }

        static string Known(string name) => name.Split('(')[0].Trim(); // some are listed with a second name after the first

        void Add(string use, string what, string licence)
        {
            var linked = link.Match(what);
            string name = linked.Success ? linked.Groups[1].Value : what,
                url = linked.Success ? linked.Groups[2].Value : null;
            var work = Works.Find(w => w.Name == name && w.Link == url && w.Licence == licence);
            if (work == null)
                Works.Add(work = new Work(name, url, licence));
            if (!work.Uses.Contains(use))
                work.Uses.Add(use);
        }
    }
}
