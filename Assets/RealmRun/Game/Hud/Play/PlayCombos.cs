using System;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>A card for each combo he carries, while there is time to flick one. The ones that still fit stay bright, and the flicks you made light up.</summary>
    sealed class PlayCombos : PlayPart
    {
        sealed class Card
        {
            public Forged Paper;
            public CanvasGroup Group;
            public Arrow[] Arrows;
            public Image[] Lit;
        }

        readonly Card[] cards = new Card[FightTuning.Combos.Length];
        string shownKeys;

        public PlayCombos(Session session, Transform parent)
            : base(session, Ui.Group("Combos", parent))
        {
            Ui.Columns(Body, 6);
            for (int i = 0; i < cards.Length; i++)
                cards[i] = MakeCard(FightTuning.Combos[i]);
        }

        Card MakeCard(ComboTuning t)
        {
            var paper = Ui.Plate(t.Name, Body, Ui.Stone);
            paper.Light = Ui.Gold;
            var c = new Card
            {
                Paper = paper,
                Group = paper.gameObject.AddComponent<CanvasGroup>(),
                Arrows = new Arrow[t.Keys.Length],
                Lit = new Image[t.Keys.Length],
            };
            Ui.Title("Name", paper.transform, 20, Ui.White, TextAnchor.UpperCenter, t.Name).Row(9, 22, 2, 2);
            for (int i = 0; i < t.Keys.Length; i++)
            {
                var lit = Ui.Block("Arrow", paper.transform, Ui.Clear);
                var r = lit.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 1);
                r.pivot = new Vector2(0.5f, 1);
                r.sizeDelta = new Vector2(24, 26);
                r.anchoredPosition = new Vector2((i - (t.Keys.Length - 1) / 2f) * 25, -36);
                c.Lit[i] = lit;
                c.Arrows[i] = Ui.Arrow("Way", lit.transform, Ui.Ink).Fill();
            }
            Ui.Words("Words", paper.transform, 13, Ui.Ink, false, TextAnchor.UpperCenter, t.Text).Row(67, 34, 6, 6);
            return c;
        }

        protected override bool Now => Moving && Session.Combo != null;

        public override void Fit(Stage stage)
        {
            float bottom = Mathf.Max(12, stage.Bottom);
            Body.anchorMin = Vector2.zero;
            Body.anchorMax = new Vector2(1, 0);
            Body.pivot = new Vector2(0.5f, 0);
            Body.offsetMin = new Vector2(10, bottom);
            Body.offsetMax = new Vector2(-10, bottom + 108);
        }

        public override void Renew()
        {
            shownKeys = null;
            for (int i = 0; i < cards.Length; i++)
                Ui.On(cards[i].Group, Session.Save.Carries((ComboKind)i));
        }

        protected override void Show(float dt)
        {
            string made = Session.Combo.Keys;
            if (made == shownKeys)
                return;
            shownKeys = made;
            for (int n = 0; n < cards.Length; n++)
            {
                string keys = FightTuning.Combos[n].Keys;
                bool fits = Combo.Fits((ComboKind)n, made);
                if (fits && !keys.StartsWith(made, StringComparison.Ordinal))
                    keys = Combo.SwapSides(keys);
                cards[n].Group.alpha = fits ? 1 : 0.35f;
                cards[n].Paper.Bright = fits && made.Length > 0 ? 1 : 0;
                for (int i = 0; i < keys.Length; i++)
                {
                    cards[n].Arrows[i].Way = keys[i];
                    bool lit = fits && i < made.Length;
                    cards[n].Lit[i].color = lit ? Ui.Gold : Ui.Clear;
                    cards[n].Arrows[i].color = lit ? Ui.Paper : Ui.Ink;
                }
            }
        }
    }
}
