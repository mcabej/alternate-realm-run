using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>What the cuts on the road add up to: the first strike they charge, and the chain with the time left to go on with it. Both are away in a fight.</summary>
    sealed class PlayTally : PlayPart
    {
        readonly Text firstStrike,
            count,
            word;
        readonly Forged charge,
            hold;
        readonly RectTransform chain;
        double shownCharge = -1;
        int shownChain = -1;
        float grew;

        public PlayTally(Session session, Transform parent)
            : base(session, Ui.Group("Tally", parent).Fill())
        {
            var strike = Ui.Group("First strike", Body).Put(61, 32, 190, 20);
            charge = Ui.Track("Charge", strike, Ui.Blade, 4).Put(0, 4, 96, 13);
            charge.Bright = 1;
            firstStrike = Ui.Words("Words", strike, 13, Ui.Ink, true, TextAnchor.MiddleLeft).Put(102, 0, 120, 20).Lift();
            chain = Ui.Group("Chain", Body).Put(0, 84, 130, 80);
            count = Ui.Title("Count", chain, 60, Ui.White).Put(4, 0, 130, 64);
            count.GetComponent<Etch>().Lean = 0.16f;
            word = Ui.Title("Word", chain, 22, Ui.White, TextAnchor.LowerLeft, "chain");
            word.GetComponent<Etch>().Lean = 0.16f;
            hold = Ui.Track("Time left", chain, Ui.Blade).Put(0, 66, 118, 12);
        }

        protected override bool Now => Running && Run.Fight == null;

        public override void Renew()
        {
            shownCharge = -1;
            shownChain = -1;
        }

        protected override void Show(float dt)
        {
            var tally = Run.Tally;
            if (tally.Charge != shownCharge)
            {
                shownCharge = tally.Charge;
                firstStrike.text = Session.FirstStrikeWords;
                firstStrike.color = tally.Charge > 0 ? Ui.Ink : Ui.Soft;
                charge.Part = (float)(tally.Charge / Tuning.FullCharge);
            }
            Ui.On(chain, tally.Chain > 0);
            if (tally.Chain > 0)
                ShowChain(tally.Chain, (float)(tally.ChainLeft / tally.ChainTime), dt);
        }

        void ShowChain(int cuts, float left, float dt)
        {
            if (cuts != shownChain)
            {
                if (cuts > shownChain && shownChain >= 0)
                    grew = 1;
                shownChain = cuts;
                count.text = cuts.ToString();
                word.Put(count.preferredWidth + 12, 26, 80, 27);
            }
            grew = Mathf.Max(0, grew - dt * 6);
            count.transform.localScale = Vector3.one * (1 + grew * 0.22f);
            hold.Part = left;
            hold.Light = left < 0.3f ? Ui.Red : Ui.Blade;
        }
    }
}
