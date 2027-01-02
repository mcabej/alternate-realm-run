using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The forge, where coins go.</summary>
    sealed class ForgePage : PanelPage
    {
        readonly Forge room;
        readonly Text coins,
            words;
        readonly Ware[] wares = new Ware[Tuning.WeaponCount],
            moves = new Ware[FightTuning.Combos.Length];

        sealed class Ware
        {
            public Text State;
            public Forged Paper;
            public Image Picture;
        }

        public ForgePage(Stage stage, Session session)
            : base(stage, session, "Forge", 8)
        {
            room = session.Home.Forge;
            var top = Ui.Group("Top", Panel);
            Ui.Tall(top, 38);
            Ui.Title("Title", top, 38, Ui.White, TextAnchor.MiddleLeft, "Forge").Fill();
            coins = Ui.Words("Coins", top, 19, Ui.Gold, true, TextAnchor.MiddleRight).Fill();
            words = Ui.Words("Words", Panel, 15, Ui.Soft);
            Ui.Tall(words, 38);
            for (int i = 0; i < wares.Length; i++)
            {
                var weapon = (Weapon)i;
                var t = Tuning.Of(weapon);
                var w = wares[i] = MakeWare(t.Name, Panel, () => room.Tap(weapon));
                Ui.Tall(w.Paper, 70);
                w.Picture = Ui.Picture("Picture", w.Paper.transform, Ui.White, Resources.Load<Sprite>("Icons/" + weapon))
                    .Put(8, 10, 50, 50);
                w.Picture.preserveAspect = true;
                Ui.Title("Name", w.Paper.transform, 20, Ui.White, text: t.Name).Row(6, 22, 66, 90);
                w.State = Ui.Words("State", w.Paper.transform, 15, Ui.Ink, true, TextAnchor.UpperRight).Row(8, 20, 160, 14);
                Ui.Words("Words", w.Paper.transform, 13, Ui.Ink, text: t.Text).Row(28, 34, 66, 12);
            }
            for (int i = 0; i < moves.Length; i += 2)
            {
                var row = Ui.Group("Combos", Panel);
                Ui.Columns(row, 8);
                Ui.Tall(row, 80);
                for (int n = i; n < i + 2 && n < moves.Length; n++)
                {
                    var kind = (ComboKind)n;
                    var t = FightTuning.Of(kind);
                    var w = moves[n] = MakeWare(t.Name, row, () => room.Tap(kind));
                    Ui.Title("Name", w.Paper.transform, 19, Ui.White, text: t.Name).Row(7, 21, 12, 60);
                    w.State = Ui.Words("State", w.Paper.transform, 14, Ui.Ink, true, TextAnchor.UpperRight).Row(9, 20, 70, 12);
                    for (int k = 0; k < t.Keys.Length; k++)
                        Ui.Arrow("Way", w.Paper.transform, Ui.Ink).Put(9 + k * 25, 29, 24, 26).Way = t.Keys[k];
                    Ui.Words("Words", w.Paper.transform, 13, Ui.Ink, text: t.Text).Row(56, 18, 12, 4);
                }
            }
            stage.Lit(Ui.Press("Back", Panel, "Back", true, 26, 54, session.ShowMenu));
        }

        static Ware MakeWare(string name, Transform parent, UnityEngine.Events.UnityAction click)
        {
            var paper = Ui.Plate(name, parent, Ui.Stone);
            Ui.Pressable(paper, click);
            return new Ware { Paper = paper };
        }

        public override bool Here => In(room);

        protected override void Show()
        {
            coins.text = Save.Coins + " coins";
            words.text =
                room.Refused
                ?? $"Tap to buy. Tap a combo you own to pack it or leave it. You carry {Save.carried.Count} of {Hunter.MostMoves}.";
            words.color = room.Refused != null ? Ui.Gold : Ui.Soft;
            for (int i = 0; i < wares.Length; i++)
            {
                var w = (Weapon)i;
                Price(wares[i], Save.Owns(w), Save.Weapon == w, Tuning.Of(w).Price, "In hand");
            }
            for (int i = 0; i < moves.Length; i++)
            {
                var k = (ComboKind)i;
                Price(moves[i], Save.Owns(k), Save.Carries(k), FightTuning.Of(k).Price, "Packed");
            }
        }

        void Price(Ware w, bool owned, bool used, int price, string usedWord)
        {
            bool can = Save.Coins >= price;
            w.State.text =
                used ? usedWord
                : owned ? "Yours"
                : price.ToString();
            w.State.color =
                used ? Ui.Blade
                : owned ? Ui.Soft
                : can ? Ui.Gold
                : Ui.Hex(0x8b97bf);
            w.Paper.color = used ? Ui.Lit : Ui.Stone;
            w.Paper.Bright = used ? 1 : 0;
            if (w.Picture != null)
                w.Picture.color = owned ? Ui.White : Ui.Hex(0x7b84a6);
        }

        public override void Back() => Session.ShowMenu();
    }
}
