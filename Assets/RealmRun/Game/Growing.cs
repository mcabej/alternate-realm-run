using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    // The two screens where you grow: the hunter, where points go, and the forge, where coins go
    public sealed partial class Hud
    {
        RectTransform hunter, forge; Text hunterTitle, hunterXp, hunterPoints, takeBack, forgeCoins, forgeWords; Forged hunterBar;
        readonly StatRow[] stats = new StatRow[3]; readonly Ware[] wares = new Ware[Tuning.WeaponCount], moves = new Ware[FightTuning.Combos.Length];

        sealed class StatRow { public Text Words; public Forged Points; public Pick More; public Button Press; }
        sealed class Ware { public Text State; public Forged Paper; public Image Picture; }

        void MakeHunter()
        {
            hunter = MakePanel("Hunter", 10); hunterTitle = Ui.Title("Title", hunter, 32, Ui.White);
            hunterBar = MakeBar(hunter); hunterXp = Ui.Words("XP", hunter, 15, Ui.Soft); hunterPoints = Ui.Words("Points", hunter, 19, Ui.Gold, true);
            for (int i = 0; i < 3; i++)
            {
                var stat = (Stat)i; var paper = Ui.Plate(stat.ToString(), hunter, Ui.Stone); Ui.Tall(paper, 98); var row = stats[i] = new StatRow();
                Ui.Title("Name", paper.transform, 23, Ui.White, text: stat.ToString()).Row(9, 26, 14, 76); row.Points = Ui.Track("Points", paper.transform, Ui.Gold, Hunter.MostPoints).Row(38, 11, 15, 80); row.Words = Ui.Words("Words", paper.transform, 14, Ui.Ink).Row(53, 34, 14, 76);
                row.More = Ui.Choice("More", paper.transform, "+", 34, Ui.Gold, null, () => session.Raise(stat)); row.Press = row.More.Face.GetComponent<Button>(); var r = row.More.Face.rectTransform; r.anchorMin = r.anchorMax = new Vector2(1, 0.5f); r.sizeDelta = new Vector2(54, 54); r.anchoredPosition = new Vector2(-41, 0);
            }
            takeBack = Ui.Press("Take back", hunter, "Take every point back", false, 16, 48, session.TakeBack).GetComponentInChildren<Text>(); var last = Ui.Group("Last row", hunter); Ui.Tall(last, 58); Ui.Press("Credits", last, "Credits", false, 15, 58, ShowCredits).Fill(262); lit.Add(Ui.Press("Back", last, "Back", true, 28, 58, session.ShowMenu).GetComponent<Forged>().Fill(0, 0, 101));
        }

        void MakeForge()
        {
            forge = MakePanel("Forge", 8); var top = Ui.Group("Top", forge); Ui.Tall(top, 38); Ui.Title("Title", top, 38, Ui.White, TextAnchor.MiddleLeft, "Forge").Fill(); forgeCoins = Ui.Words("Coins", top, 19, Ui.Gold, true, TextAnchor.MiddleRight).Fill();
            forgeWords = Ui.Words("Words", forge, 15, Ui.Soft); Ui.Tall(forgeWords, 38);
            for (int i = 0; i < wares.Length; i++)
            {
                var weapon = (Weapon)i; var t = Tuning.Of(weapon); var w = wares[i] = MakeWare(t.Name, forge, () => session.Forge(weapon)); Ui.Tall(w.Paper, 70); w.Picture = Ui.Picture("Picture", w.Paper.transform, Ui.White, Resources.Load<Sprite>("Icons/" + weapon)).Put(8, 10, 50, 50); w.Picture.preserveAspect = true;
                Ui.Title("Name", w.Paper.transform, 20, Ui.White, text: t.Name).Row(6, 22, 66, 90); w.State = Ui.Words("State", w.Paper.transform, 15, Ui.Ink, true, TextAnchor.UpperRight).Row(8, 20, 160, 14); Ui.Words("Words", w.Paper.transform, 13, Ui.Ink, text: t.Text).Row(28, 34, 66, 12);
            }
            for (int i = 0; i < moves.Length; i += 2)
            {
                var row = Ui.Group("Combos", forge); Ui.Columns(row, 8); Ui.Tall(row, 80);
                for (int n = i; n < i + 2 && n < moves.Length; n++)
                {
                    var kind = (ComboKind)n; var t = FightTuning.Of(kind); var w = moves[n] = MakeWare(t.Name, row, () => session.Forge(kind));
                    Ui.Title("Name", w.Paper.transform, 19, Ui.White, text: t.Name).Row(7, 21, 12, 60); w.State = Ui.Words("State", w.Paper.transform, 14, Ui.Ink, true, TextAnchor.UpperRight).Row(9, 20, 70, 12);
                    for (int k = 0; k < t.Keys.Length; k++) Ui.Arrow("Way", w.Paper.transform, Ui.Ink).Put(9 + k * 25, 29, 24, 26).Way = t.Keys[k];
                    Ui.Words("Words", w.Paper.transform, 13, Ui.Ink, text: t.Text).Row(56, 18, 12, 4);
                }
            }
            lit.Add(Ui.Press("Back", forge, "Back", true, 26, 54, session.ShowMenu).GetComponent<Forged>());
        }

        static Ware MakeWare(string name, Transform parent, UnityEngine.Events.UnityAction click) { var paper = Ui.Plate(name, parent, Ui.Stone); Ui.Pressable(paper, click); return new Ware { Paper = paper }; }
        static Forged MakeBar(Transform parent) { var room = Ui.Group("Level bar", parent); Ui.Tall(room, 12); return Ui.Track("XP", room, Ui.Gold).Fill(); }

        void ShowHunter()
        {
            var save = session.Save; hunterTitle.text = session.HunterTitle; hunterBar.Part = (float)session.LevelPart; hunterXp.text = $"{session.XpWords}. {session.NextGoal}"; hunterPoints.text = session.PointWords; hunterPoints.color = save.Points > 0 ? Ui.Gold : Ui.Soft;
            for (int i = 0; i < 3; i++)
            {
                var stat = (Stat)i; bool can = save.CanRaise(stat); stats[i].Words.text = session.StatWords(stat); stats[i].Points.Part = save.Of(stat) / (float)Hunter.MostPoints; stats[i].Press.interactable = can; stats[i].More.Mark(can, !can);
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
            bool can = session.Save.coins >= price; w.State.text = used ? usedWord : owned ? "Yours" : price.ToString(); w.State.color = used ? Ui.Blade : owned ? Ui.Soft : can ? Ui.Gold : Ui.Hex(0x8b97bf);
            w.Paper.color = used ? Ui.Lit : Ui.Stone; w.Paper.Bright = used ? 1 : 0; if (w.Picture != null) w.Picture.color = owned ? Ui.White : Ui.Hex(0x7b84a6);
        }
    }
}
