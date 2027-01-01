using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The menu. The gate room is the menu: keep words and plates off it.</summary>
    public sealed partial class Hud
    {
        Pick toHunter,
            toForge;
        Sprite[] weaponPictures;
        Forged start;
        readonly Component[] turns = new Component[2];

        // ---------- Menu ----------
        // The gate room is the menu: the gate shows its own rank, you swipe to turn to another, and he holds what you will fight with. Keep words and plates off it
        void MakeMenu()
        {
            menu = Ui.Group("Menu", stage).Fill();
            menu.gameObject.AddComponent<Rise>();
            menuGroup = menu.GetComponent<CanvasGroup>();
            var wipe = Ui.Block("Swipe", menu, Ui.Clear).Fill();
            wipe.raycastTarget = true;
            wipe.gameObject.AddComponent<Swipe>().Turned = session.TurnGate;
            var dusk = Ui.Picture("Dusk", menu, Ui.Hex(0x0d1122, 0.95f), Skin.Fade).rectTransform;
            dusk.anchorMin = Vector2.zero;
            dusk.anchorMax = new Vector2(1, 0);
            dusk.pivot = new Vector2(0.5f, 0);
            dusk.sizeDelta = new Vector2(0, 300);
            dusk.anchoredPosition = new Vector2(0, -30);
            crown = Ui.Group("Name", stage);
            crownGroup = crown.gameObject.AddComponent<CanvasGroup>();
            crownGroup.blocksRaycasts = false;
            var logo = Ui.Picture("Name", crown, Ui.White, Resources.Load<Sprite>("Icons/Logo")).Fill();
            logo.preserveAspect = true;
            for (int i = 0; i < 2; i++)
            {
                int way = i * 2 - 1;
                var turn = Ui.Block(way < 0 ? "Easier gate" : "Harder gate", menu, Ui.Clear);
                turn.raycastTarget = true;
                var r = turn.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(i, 1 - GateRoom.Middle);
                r.pivot = new Vector2(i, 0.5f);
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
                b.onClick.AddListener(() => session.TurnGate(way));
                turns[i] = turn;
            }
            foot = Ui.Group("Foot", menu);
            foot.anchorMin = Vector2.zero;
            foot.anchorMax = new Vector2(1, 0);
            foot.pivot = new Vector2(0.5f, 0);
            gateWords = Ui.Words("Gate words", foot, 16, Ui.Ink, false, TextAnchor.UpperCenter).Row(0, 20).Lift();
            weaponPictures = new Sprite[Tuning.WeaponCount];
            for (int i = 0; i < weaponPictures.Length; i++)
                weaponPictures[i] = Resources.Load<Sprite>("Icons/" + (Weapon)i);
            var row = Ui.Group("Buttons", foot).Row(Foot - 82, 82);
            toHunter = Ui.Choice("To hunter", row, "", 14, Ui.Gold, Resources.Load<Sprite>("Icons/Hero face"), session.ShowHunter);
            toHunter.Face.Put(0, 0, 84, 82);
            toForge = Ui.Choice("To forge", row, "Forge", 14, Ui.Blade, weaponPictures[0], () => session.Visit(session.Home.Forge));
            toForge.Face.Put(270, 0, 84, 82);
            start = Ui.Press("Start", row, "", true, 42, 82, () => room.Enter(session.StartRun)).GetComponent<Forged>().Fill(93, 0, 93);
            startWord = start.GetComponentInChildren<Text>();
            lit.Add(start);
        }

        void ShowMenuPage()
        {
            var save = session.Save;
            bool shut = session.Choice.Shut;
            gateWords.text = session.Choice.Words;
            On(turns[0], session.Choice.Shown > 0);
            On(turns[1], session.Choice.Shown < Tuning.Gates.Length - 1);
            start.Kind = shut ? Forged.Shape.Plate : Forged.Shape.Gate;
            start.color = shut ? Ui.Stone : Ui.White;
            start.Bright = shut ? 0 : 0.9f;
            start.GetComponent<Button>().interactable = !shut;
            startWord.text = shut ? "Closed" : "Run";
            startWord.fontSize = shut ? 28 : 42;
            startWord.color = shut ? Ui.Hex(0x8b97bf) : Ui.White;
            toHunter.Name.text =
                save.Points > 1 ? $"{save.Points} points"
                : save.Points > 0 ? "1 point"
                : $"Level {save.Level}";
            toHunter.Name.color = save.Points > 0 ? Ui.Gold : Ui.Ink;
            toHunter.Face.Bright = save.Points > 0 ? 1 : 0;
            toForge.Picture.sprite = weaponPictures[(int)save.Weapon];
            toForge.Name.color = Ui.Ink;
        }
    }
}
