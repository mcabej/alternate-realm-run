using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The page that names everybody. It lies over the page you opened it from.</summary>
    sealed class CreditsPage : HudPage
    {
        const string By = "Joshua McCabe",
            LicenceLink = "https://creativecommons.org/licenses/by/4.0/";
        readonly RectTransform page;
        readonly VerticalLayoutGroup stack;
        readonly ScrollRect scroll;
        bool open,
            fresh,
            made;

        public CreditsPage(Stage stage, Session session)
            : base(stage, session)
        {
            Panel = Ui.Block("Credits", stage.Area, Ui.Hex(0x0b0e1c, 0.88f)).Fill().rectTransform;
            Panel.GetComponent<Image>().raycastTarget = true;
            Panel.gameObject.AddComponent<Rise>();
            page = Ui.Group("Page", Panel);
            var top = Ui.Group("Top", page).Row(0, 48);
            Ui.Title("Title", top, 46, Ui.White, TextAnchor.MiddleLeft, "Credits").Fill(18, 0, 80);
            var close = Ui.Press("Close", top, "Back", false, 16, 44, Back);
            var r = (RectTransform)close.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 0.5f);
            r.sizeDelta = new Vector2(76, 44);
            r.anchoredPosition = new Vector2(-16, 0);

            var window = Ui.Block("Window", page, Ui.Clear).Fill(0, 60);
            window.raycastTarget = true;
            window.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 24);
            var list = Ui.Group("List", window.transform);
            list.anchorMin = new Vector2(0, 1);
            list.anchorMax = Vector2.one;
            list.pivot = new Vector2(0.5f, 1);
            list.offsetMin = list.offsetMax = Vector2.zero;
            stack = Ui.Stack(list, 18, 20, 40, 0);
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.content = list;
            scroll.viewport = window.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;

            Ui.Title("Game", list, 30, Ui.White, text: "Alternate Realm Run");
            Ui.Words("By", list, 16, Ui.Soft, text: "Made by " + By);
            Gap(list, 24);
            Ui.Words(
                "Thanks",
                list,
                16,
                Ui.Soft,
                text: "The characters, weapons and halls are built from work these people share for free. It was cut down, recoloured and given new skeletons for this game. Tap one to see the original."
            );
            Gap(list, 14);
            Ui.Press("Licence", list, "Read the CC BY 4.0 licence", false, 16, 48, () => Application.OpenURL(LicenceLink));
            Gap(list, 6);
        }

        public override bool Here => open;
        public override bool TakesCorner => true;

        public void Open() => open = fresh = true;

        public override void Back() => open = false;

        // from the top every time, and with all the names from the first time on
        protected override void Show()
        {
            if (!fresh)
                return;
            fresh = false;
            scroll.verticalNormalizedPosition = 1;
            if (!made)
                MakeMakers();
        }

        void MakeMakers()
        {
            made = true;
            var list = scroll.content;
            foreach (var maker in Maker.Read(Resources.LoadAll<TextAsset>("Credits").OrderBy(l => l.name).Select(l => l.text)))
            {
                Gap(list, 22);
                Ui.Title("Maker", list, 27, Ui.White, text: maker.Name);
                Gap(list, 6);
                foreach (var work in maker.Works)
                    MakeWork(list, work);
            }
        }

        static void MakeWork(Transform list, Work work)
        {
            var row = Ui.Block(work.Name, list, Ui.Clear);
            var stack = Ui.Stack(row, 0, 8, 9, 1);
            stack.childAlignment = TextAnchor.MiddleLeft;
            Ui.Block("Rule", row.transform, Ui.Line).Row(0, 1).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Words("Name", row.transform, 16, Ui.Ink, text: work.Name);
            Ui.Words("Uses", row.transform, 14, Ui.Soft, text: $"{string.Join(", ", work.Uses)}. {work.Licence}");
            if (work.Link == null)
                return;
            row.raycastTarget = true;
            var b = row.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => Application.OpenURL(work.Link));
        }

        static void Gap(Transform list, float height) => Ui.Tall(Ui.Group("Gap", list), height);

        public override void Fit()
        {
            page.Fill(0, Stage.Top);
            stack.padding.bottom = Mathf.RoundToInt(Stage.Bottom + 40);
        }
    }
}
