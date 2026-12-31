using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    // The two screens where you grow: the hunter, where points go, and the forge, where coins go
    public sealed partial class Hud
    {
        RectTransform hunter, forge; Text hunterTitle, hunterXp, hunterPoints, takeBack, forgeCoins, forgeWords; Image hunterBar;
        readonly StatRow[] stats = new StatRow[3]; readonly Ware[] wares = new Ware[Tuning.WeaponCount], moves = new Ware[FightTuning.Combos.Length];

        sealed class StatRow { public Text Name, Words; public Image[] Pips; public Button More; }
        sealed class Ware { public Text State; public Image Paper; public Image[] Edge; }

        void MakeHunter()
        {
            hunter = MakePanel("Hunter", 12); hunterTitle = Ui.Words("Title", hunter, 24, Ui.Ink, true);
            hunterBar = MakeBar(hunter); hunterXp = Ui.Words("XP", hunter, 15, Ui.Soft); hunterPoints = Ui.Words("Points", hunter, 19, Ui.Gold, true);
            for (int i = 0; i < 3; i++)
            {
                var stat = (Stat)i; var paper = Ui.Block(stat.ToString(), hunter, Ui.Hex(0x1c2238)); Ui.Tall(paper, 84); var row = stats[i] = new StatRow { Pips = new Image[Hunter.MostPoints] };
                row.Name = Ui.Words("Name", paper.transform, 18, Ui.Ink, true, text: stat.ToString()).Row(8, 22, 12, 76); row.Words = Ui.Words("Words", paper.transform, 15, Ui.Soft).Row(46, 36, 12, 72);
                for (int n = 0; n < row.Pips.Length; n++) row.Pips[n] = Ui.Block("Point", paper.transform, Ui.Line).Put(12 + n * 22, 34, 18, 6);
                row.More = Ui.Press("More", paper.transform, "+", true, 28, 52, () => session.Raise(stat)); var r = (RectTransform)row.More.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 0.5f); r.sizeDelta = new Vector2(52, 52); r.anchoredPosition = new Vector2(-12, 0);
            }
            takeBack = Ui.Press("Take back", hunter, "Take every point back", false, 16, 48, session.TakeBack).GetComponentInChildren<Text>(); Ui.Press("Back", hunter, "Back", true, 19, 54, session.ShowMenu);
        }

        void MakeForge()
        {
            forge = MakePanel("Forge", 8); var top = Ui.Group("Top", forge); Ui.Tall(top, 30); Ui.Words("Title", top, 26, Ui.Ink, true, TextAnchor.MiddleLeft, "Forge").Fill(); forgeCoins = Ui.Words("Coins", top, 19, Ui.Gold, true, TextAnchor.MiddleRight).Fill();
            forgeWords = Ui.Words("Words", forge, 15, Ui.Soft); Ui.Tall(forgeWords, 38);
            for (int i = 0; i < wares.Length; i++)
            {
                var weapon = (Weapon)i; var t = Tuning.Of(weapon); var w = wares[i] = MakeWare(t.Name, forge, () => session.Forge(weapon)); Ui.Tall(w.Paper, 66);
                Ui.Words("Name", w.Paper.transform, 17, Ui.Ink, true, text: t.Name).Row(6, 20, 12, 100); w.State = Ui.Words("State", w.Paper.transform, 15, Ui.Ink, true, TextAnchor.UpperRight).Row(7, 20, 100, 12); Ui.Words("Words", w.Paper.transform, 14, Ui.Soft, text: t.Text).Row(27, 36, 12, 12);
            }
            for (int i = 0; i < moves.Length; i += 2)
            {
                var row = Ui.Group("Combos", forge); Ui.Columns(row, 8); Ui.Tall(row, 80);
                for (int n = i; n < i + 2 && n < moves.Length; n++)
                {
                    var kind = (ComboKind)n; var t = FightTuning.Of(kind); var w = moves[n] = MakeWare(t.Name, row, () => session.Forge(kind));
                    Ui.Words("Name", w.Paper.transform, 16, Ui.Ink, true, text: t.Name).Row(7, 20, 10, 70); w.State = Ui.Words("State", w.Paper.transform, 14, Ui.Ink, true, TextAnchor.UpperRight).Row(8, 20, 60, 10);
                    for (int k = 0; k < t.Keys.Length; k++) Ui.Arrow("Way", w.Paper.transform, Ui.Ink).Put(8 + k * 25, 28, 24, 26).Way = t.Keys[k];
                    Ui.Words("Words", w.Paper.transform, 13, Ui.Soft, text: t.Text).Row(57, 18, 10, 4);
                }
            }
            Ui.Press("Back", forge, "Back", true, 19, 52, session.ShowMenu);
        }

        static Ware MakeWare(string name, Transform parent, UnityEngine.Events.UnityAction click)
        {
            var paper = Ui.Block(name, parent, Ui.Hex(0x1c2238)); paper.raycastTarget = true; var b = paper.gameObject.AddComponent<Button>(); b.targetGraphic = paper; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(click);
            return new Ware { Paper = paper, Edge = Ui.Border(paper.transform, Ui.Line, 2) };
        }

        static Image MakeBar(Transform parent) { var room = Ui.Group("Level bar", parent); Ui.Tall(room, 8); return Ui.Track("XP", room, Ui.Gold, 0, 8); }

        void ShowHunter()
        {
            var save = session.Save; hunterTitle.text = session.HunterTitle; Ui.SetPart(hunterBar, session.LevelPart); hunterXp.text = session.XpWords; hunterPoints.text = session.PointWords; hunterPoints.color = save.Points > 0 ? Ui.Gold : Ui.Soft;
            for (int i = 0; i < 3; i++)
            {
                var stat = (Stat)i; stats[i].Words.text = session.StatWords(stat); for (int n = 0; n < stats[i].Pips.Length; n++) stats[i].Pips[n].color = n < save.Of(stat) ? Ui.Gold : Ui.Hex(0x343d5e);
                bool can = save.CanRaise(stat); stats[i].More.interactable = can; stats[i].More.targetGraphic.color = can ? Ui.Deep : Ui.Hex(0x28304a); stats[i].More.GetComponentInChildren<Text>().color = can ? Ui.White : Ui.Line;
            }
            On(takeBack.transform.parent, save.strength + save.vitality + save.senses > 0);
        }

        void ShowForge()
        {
            var save = session.Save; forgeCoins.text = save.coins + " coins"; forgeWords.text = session.Refused ?? $"Tap to buy. Tap a combo you own to pack it or leave it. You carry {save.carried.Count} of {Hunter.MostMoves}."; forgeWords.color = session.Refused != null ? Ui.Gold : Ui.Soft;
            for (int i = 0; i < wares.Length; i++) Price(wares[i], save.weapons.Contains(i), save.weapon == i, Tuning.Of((Weapon)i).Price, "In hand");
            for (int i = 0; i < moves.Length; i++) Price(moves[i], save.moves.Contains(i), save.carried.Contains(i), FightTuning.Combos[i].Price, "Packed");
        }

        void Price(Ware w, bool owned, bool used, int price, string usedWord)
        {
            bool can = session.Save.coins >= price; w.State.text = used ? usedWord : owned ? "Yours" : price.ToString(); w.State.color = used ? Ui.White : owned ? Ui.Soft : can ? Ui.Gold : Ui.Hex(0x7d88ab);
            w.Paper.color = used ? Ui.Hex(0x24367a) : Ui.Hex(0x1c2238); foreach (var e in w.Edge) e.color = used ? Ui.Deep : Ui.Line;
        }
    }
}
