using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>The two powers of the gate ahead, side by side. The one he runs towards is lit.</summary>
    sealed class PlayChoices : PlayPart
    {
        sealed class Side
        {
            public Text Name,
                Words;
            public Forged Paper;
        }

        readonly Side[] sides = new Side[2];
        PowerGate shownGate;
        bool shownRight;

        public PlayChoices(Session session, Transform parent)
            : base(session, Ui.Group("Choices", parent))
        {
            Body.anchorMin = new Vector2(0, 0.76f);
            Body.anchorMax = new Vector2(1, 0.76f);
            Body.pivot = new Vector2(0.5f, 1);
            Body.offsetMin = new Vector2(12, -112);
            Body.offsetMax = new Vector2(-12, 0);
            Ui.Columns(Body, 10);
            // like the two veils they belong to
            for (int i = 0; i < 2; i++)
                sides[i] = MakeSide(Ui.Hex(i == 0 ? 0x5a8cff : 0xa066ff));
        }

        Side MakeSide(Color light)
        {
            var c = new Side { Paper = Ui.Plate("Choice", Body, Ui.Stone) };
            c.Paper.Light = light;
            Ui.Stack(c.Paper, 14, 13, 12, 4);
            var half = c.Paper.gameObject.AddComponent<LayoutElement>();
            half.preferredWidth = 0;
            half.flexibleWidth = 1;
            c.Name = Ui.Title("Name", c.Paper.transform, 25, Ui.White);
            c.Words = Ui.Words("Words", c.Paper.transform, 15, Ui.Ink);
            return c;
        }

        protected override bool Now => Moving && Session.NextGate() != null;

        public override void Renew() => shownGate = null;

        protected override void Show(float dt)
        {
            var gate = Session.NextGate();
            bool right = Run.You.X >= 0;
            if (gate == shownGate && right == shownRight)
                return;
            shownGate = gate;
            shownRight = right;
            for (int i = 0; i < 2; i++)
            {
                var p = Session.PowerOn(i == 0 ? -1 : 1, gate);
                bool here = right == (i == 1);
                sides[i].Name.text = Tuning.NameOf(p);
                sides[i].Words.text = Tuning.TextOf(p);
                sides[i].Paper.color = here ? Ui.Lit : Ui.Stone;
                sides[i].Paper.Bright = here ? 1 : 0;
            }
        }
    }
}
