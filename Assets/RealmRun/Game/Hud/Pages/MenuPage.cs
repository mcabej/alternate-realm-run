using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The menu. The gate room is the menu: the gate shows its own rank, you swipe to turn to another, and he holds what you will fight with. Keep words and plates off it.</summary>
    sealed class MenuPage : HudPage
    {
        const float FootTall = 116; // the line of words and the buttons
        readonly GateRoom room;
        readonly CanvasGroup group,
            nameGroup;
        readonly RectTransform name,
            foot;
        readonly Component[] turns = new Component[2];
        readonly Text gateWords,
            startWord;
        readonly Forged start;
        readonly Pick toHunter,
            toForge;
        readonly Sprite[] weaponPictures = new Sprite[Tuning.WeaponCount];

        public MenuPage(Stage stage, Session session, GateRoom room, HeroFace face)
            : base(stage, session, Ui.Group("Menu page", stage.Area).Fill())
        {
            this.room = room;
            var menu = Ui.Group("Menu", Panel).Fill();
            menu.gameObject.AddComponent<Rise>();
            group = menu.GetComponent<CanvasGroup>();
            var wipe = Ui.Block("Swipe", menu, Ui.Clear).Fill();
            wipe.raycastTarget = true;
            wipe.gameObject.AddComponent<Swipe>().Turned = session.TurnGate;
            var dusk = Ui.Picture("Dusk", menu, Ui.Hex(0x0d1122, 0.95f), Skin.Fade).rectTransform;
            dusk.anchorMin = Vector2.zero;
            dusk.anchorMax = new Vector2(1, 0);
            dusk.pivot = new Vector2(0.5f, 0);
            dusk.sizeDelta = new Vector2(0, 300);
            dusk.anchoredPosition = new Vector2(0, -30);
            for (int i = 0; i < 2; i++)
                turns[i] = MakeTurn(menu, i);

            foot = Ui.Group("Foot", menu);
            foot.anchorMin = Vector2.zero;
            foot.anchorMax = new Vector2(1, 0);
            foot.pivot = new Vector2(0.5f, 0);
            gateWords = Ui.Words("Gate words", foot, 16, Ui.Ink, false, TextAnchor.UpperCenter).Row(0, 20).Lift();
            for (int i = 0; i < weaponPictures.Length; i++)
                weaponPictures[i] = Resources.Load<Sprite>("Icons/" + (Weapon)i);
            var row = Ui.Group("Buttons", foot).Row(FootTall - 82, 82);
            toHunter = Ui.Choice("To hunter", row, "", 14, Ui.Gold, face.Now, session.ShowHunter);
            face.Put(toHunter.Picture);
            toHunter.Face.Put(0, 0, 84, 82);
            toForge = Ui.Choice("To forge", row, "Forge", 14, Ui.Blade, weaponPictures[0], () => session.Visit(session.Home.Forge));
            toForge.Face.Put(270, 0, 84, 82);
            start = Ui.Press("Start", row, "", true, 42, 82, () => room.Enter(session.StartRun)).GetComponent<Forged>().Fill(93, 0, 93);
            startWord = start.GetComponentInChildren<Text>();
            stage.Lit(start);

            name = Ui.Group("Name", Panel);
            nameGroup = name.gameObject.AddComponent<CanvasGroup>();
            nameGroup.blocksRaycasts = false;
            var logo = Ui.Picture("Name", name, Ui.White, Resources.Load<Sprite>("Icons/Logo")).Fill();
            logo.preserveAspect = true;
        }

        // An arrow at one side of the gate, to turn to the one before or the one after
        Component MakeTurn(Transform menu, int side)
        {
            int way = side * 2 - 1;
            var turn = Ui.Block(way < 0 ? "Easier gate" : "Harder gate", menu, Ui.Clear);
            turn.raycastTarget = true;
            var r = turn.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(side, 1 - GateRoom.Middle);
            r.pivot = new Vector2(side, 0.5f);
            r.sizeDelta = new Vector2(58, 110);
            r.anchoredPosition = Vector2.zero;
            var tip = Ui.Arrow("Way", turn.transform, Ui.White).Fill();
            tip.Way = way < 0 ? 'l' : 'r';
            tip.Bare = true;
            var dark = tip.gameObject.AddComponent<Shadow>();
            dark.effectColor = Ui.Hex(0x080a16, 0.9f);
            dark.effectDistance = new Vector2(0, -2);
            turn.gameObject.AddComponent<Squeeze>();
            var b = turn.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => Session.TurnGate(way));
            return turn;
        }

        public override bool Here => Session.Page == Page.Menu;
        public override SwitchPlace Switches => SwitchPlace.Corners;

        protected override void Show()
        {
            bool shut = Session.Choice.Shut;
            gateWords.text = Session.Choice.Words;
            Ui.On(turns[0], Session.Choice.Shown > 0);
            Ui.On(turns[1], Session.Choice.Shown < Tuning.Gates.Length - 1);
            start.Kind = shut ? Forged.Shape.Plate : Forged.Shape.Gate;
            start.color = shut ? Ui.Stone : Ui.White;
            start.Bright = shut ? 0 : 0.9f;
            start.GetComponent<Button>().interactable = !shut;
            startWord.text = shut ? "Closed" : "Run";
            startWord.fontSize = shut ? 28 : 42;
            startWord.color = shut ? Ui.Hex(0x8b97bf) : Ui.White;
            toHunter.Name.text =
                Save.Points > 1 ? $"{Save.Points} points"
                : Save.Points > 0 ? "1 point"
                : $"Level {Save.Level}";
            toHunter.Name.color = Save.Points > 0 ? Ui.Gold : Ui.Ink;
            toHunter.Face.Bright = Save.Points > 0 ? 1 : 0;
            toForge.Picture.sprite = weaponPictures[(int)Save.Weapon];
            toForge.Name.color = Ui.Ink;
        }

        // it all fades while he goes in, and nothing can be tapped any more
        public override void Frame()
        {
            nameGroup.alpha = 1 - Mathf.Clamp01(room.Going * 3);
            if (room.Going > 0)
                group.alpha = nameGroup.alpha;
            group.interactable = room.Going <= 0;
        }

        // there is nowhere to go back to
        public override void Back() { }

        public override void Fit()
        {
            name.Row(Stage.Top - 4, 96);
            foot.offsetMin = new Vector2(18, Mathf.Max(22, Stage.Bottom + 6));
            foot.offsetMax = new Vector2(-18, foot.offsetMin.y + FootTall);
        }
    }
}
