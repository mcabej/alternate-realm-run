using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>One thing somebody made that the game uses.</summary>
    sealed class Work { public string Name, Link, Licence; public readonly List<string> Uses = new List<string>(); }
    /// <summary>Somebody who made things the game uses.</summary>
    sealed class Maker
    {
        public string Name; public readonly List<Work> Works = new List<Work>();

        static readonly Regex link = new Regex(@"^\[(.*)\]\((https?://[^)]+)\)$");

        /// <summary>Reads the tables in Resources/Credits.md, so whatever is added to that list is on the credits screen too. Whoever made the most comes first.</summary>
        public static List<Maker> ReadAll()
        {
            var makers = new List<Maker>();
            foreach (var line in Resources.Load<TextAsset>("Credits").text.Split('\n'))
            {
                var cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray(); if (!line.StartsWith("|") || cells.Length != 4 || cells[0] == "In the game" || cells[0].StartsWith("---")) continue;
                string person = cells[2], known = Known(person); var maker = makers.Find(m => Known(m.Name) == known); if (maker == null) makers.Add(maker = new Maker { Name = person }); else if (person.Length > maker.Name.Length) maker.Name = person;
                var found = link.Match(cells[1]); string name = found.Success ? found.Groups[1].Value : cells[1], url = found.Success ? found.Groups[2].Value : null;
                var work = maker.Works.Find(w => w.Name == name && w.Link == url); if (work == null) maker.Works.Add(work = new Work { Name = name, Link = url, Licence = cells[3] }); if (!work.Uses.Contains(cells[0])) work.Uses.Add(cells[0]);
            }
            return makers.OrderByDescending(m => m.Works.Count).ToList(); // keeps the list's order between equals
        }
        static string Known(string person) => person.Split('(')[0].Trim(); // some are listed with a second name after the first
    }

    // The page that names everybody
    public sealed partial class Hud
    {
        const string By = "Joshua McCabe", LicenceLink = "https://creativecommons.org/licenses/by/4.0/";
        RectTransform credits, creditsPage; VerticalLayoutGroup creditsStack; ScrollRect creditsScroll;

        void MakeCredits()
        {
            credits = Ui.Block("Credits", stage, Ui.Hex(0x0b0e1c, 0.88f)).Fill().rectTransform; credits.GetComponent<Image>().raycastTarget = true; credits.gameObject.AddComponent<Rise>(); creditsPage = Ui.Group("Page", credits);
            var top = Ui.Group("Top", creditsPage).Row(0, 48); Ui.Title("Title", top, 46, Ui.White, TextAnchor.MiddleLeft, "Credits").Fill(18, 0, 80);
            var close = Ui.Press("Close", top, "Back", false, 16, 44, HideCredits); var r = (RectTransform)close.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 0.5f); r.sizeDelta = new Vector2(76, 44); r.anchoredPosition = new Vector2(-16, 0);

            var window = Ui.Block("Window", creditsPage, Ui.Clear).Fill(0, 60); window.raycastTarget = true; window.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 24);
            var list = Ui.Group("List", window.transform); list.anchorMin = new Vector2(0, 1); list.anchorMax = Vector2.one; list.pivot = new Vector2(0.5f, 1); list.offsetMin = list.offsetMax = Vector2.zero;
            creditsStack = Ui.Stack(list, 18, 20, 40, 0); list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            creditsScroll = window.gameObject.AddComponent<ScrollRect>(); creditsScroll.content = list; creditsScroll.viewport = window.rectTransform; creditsScroll.horizontal = false; creditsScroll.scrollSensitivity = 30;

            Ui.Title("Game", list, 30, Ui.White, text: "Alternate Realm Run"); Ui.Words("By", list, 16, Ui.Soft, text: "Made by " + By); Gap(list, 24);
            Ui.Words("Thanks", list, 16, Ui.Soft, text: "The characters, weapons and halls are built from work these people share for free. It was cut down, recoloured and given new skeletons for this game. Tap one to see the original."); Gap(list, 14);
            Ui.Press("Licence", list, "Read the CC BY 4.0 licence", false, 16, 48, () => Application.OpenURL(LicenceLink)); Gap(list, 6);
            foreach (var maker in Maker.ReadAll())
            {
                Gap(list, 22); Ui.Title("Maker", list, 27, Ui.White, text: maker.Name); Gap(list, 6);
                foreach (var work in maker.Works) MakeWork(list, work);
            }
            On(credits, false);
        }

        static void MakeWork(Transform list, Work work)
        {
            var row = Ui.Block(work.Name, list, Ui.Clear); var stack = Ui.Stack(row, 0, 8, 9, 1); stack.childAlignment = TextAnchor.MiddleLeft; Ui.Block("Rule", row.transform, Ui.Line).Row(0, 1).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Words("Name", row.transform, 16, Ui.Ink, text: work.Name); Ui.Words("Uses", row.transform, 14, Ui.Soft, text: $"{string.Join(", ", work.Uses)}. {work.Licence}");
            if (work.Link == null) return; row.raycastTarget = true; var b = row.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(() => Application.OpenURL(work.Link));
        }

        static void Gap(Transform list, float height) => Ui.Tall(Ui.Group("Gap", list), height);

        void ShowCredits() { On(credits, true); creditsScroll.verticalNormalizedPosition = 1; ShowPage(); }
        void HideCredits() { On(credits, false); ShowPage(); }
    }
}
