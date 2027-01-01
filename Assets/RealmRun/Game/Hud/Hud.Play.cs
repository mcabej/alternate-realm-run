using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>While you play: lives, bars, the chain, the combos and the choice between two gates.</summary>
    public sealed partial class Hud
    {
        sealed class Card
        {
            public Forged Paper;
            public CanvasGroup Group;
            public Arrow[] Arrows;
            public Image[] Lit;
        }

        sealed class Side
        {
            public Text Name,
                Words;
            public Forged Paper;
        }

        sealed class Mark
        {
            public Image Stone;
            public double At;
        }

        // While you play
        RectTransform lives,
            runBars,
            bossBars,
            chain,
            choices,
            combos,
            stopper,
            strike;
        Image kingFace;
        Text firstStrike,
            count,
            chainWord,
            kingName,
            kingStage;
        Forged face,
            far,
            hold,
            charge,
            kingHp,
            kingGuard;
        Bubble hint,
            call,
            ready;
        readonly List<Forged> hearts = new List<Forged>();
        readonly List<Mark> marks = new List<Mark>();
        readonly Card[] cards = new Card[FightTuning.Combos.Length];
        readonly Side[] sides = new Side[2];
        int shownLives = -1,
            shownMax = -1,
            shownChain = -1,
            shownStage = -1;
        double shownCharge = -1;
        string shownKeys;
        bool shownFight;
        Page lastPage;
        PowerGate shownGate;
        bool? shownSide;
        float lost,
            grew,
            was = 1,
            beat,
            blaze;

        // ---------- While you play ----------
        void MakePlay()
        {
            play = Ui.Group("Play", stage.Area);
            face = Ui.Portrait("Hero face", play, out var hero);
            hero.sprite = Ui.FaceOf("Hero");
            face.Put(0, 0, 54, 54);
            lives = Ui.Group("Lives", play).Put(63, 1, 200, 26);
            strike = Ui.Group("First strike", play).Put(61, 32, 190, 20);
            charge = Ui.Track("Charge", strike, Ui.Blade, 4).Put(0, 4, 96, 13);
            firstStrike = Ui.Words("Words", strike, 13, Ui.Ink, true, TextAnchor.MiddleLeft).Put(102, 0, 120, 20).Lift();
            stopper = Ui.Block("Pause", play, Ui.Clear).rectTransform;
            stopper.anchorMin = stopper.anchorMax = stopper.pivot = Vector2.one;
            stopper.sizeDelta = new Vector2(66, 62);
            stopper.anchoredPosition = new Vector2(16, 12);
            stopper.GetComponent<Image>().raycastTarget = true;
            var stopFace = Ui.Plate("Face", stopper, Ui.Stone).Put(8, 12, 42, 42);
            for (int i = 0; i < 2; i++)
                Ui.Block("Bar", stopFace.transform, Ui.Ink).Put(14 + i * 9, 13, 5, 16);
            stopFace.gameObject.AddComponent<Squeeze>();
            var stop = stopper.gameObject.AddComponent<Button>();
            stop.transition = Selectable.Transition.None;
            stop.navigation = new Navigation { mode = Navigation.Mode.None };
            stop.onClick.AddListener(() => Ui.Tapped?.Invoke());
            stop.onClick.AddListener(session.Pause);
            runBars = Ui.Group("Run bars", play).Row(64, 12);
            far = Ui.Track("Distance", runBars, Ui.Ink).Row(1, 10);
            bossBars = Ui.Group("King bars", play).Row(64, 62);
            var frame = Ui.Portrait("King face", bossBars, out kingFace);
            frame.Light = Ui.Red;
            frame.Bright = 0.8f;
            var corner = frame.rectTransform;
            corner.anchorMin = corner.anchorMax = corner.pivot = Vector2.one;
            corner.sizeDelta = new Vector2(62, 62);
            corner.anchoredPosition = Vector2.zero;
            kingName = Ui.Title("King", bossBars, 24, Ui.White).Row(-3, 28, 4, 68);
            kingStage = Ui.Words("Stage", bossBars, 14, Ui.Ink, true, TextAnchor.UpperRight).Row(5, 20, 0, 72).Lift();
            kingHp = Ui.Track("Health", bossBars, Ui.Red, 3).Row(26, 19, 0, 66);
            kingGuard = Ui.Track("Guard", bossBars, Ui.Gold).Row(48, 11, 0, 72);
            chain = Ui.Group("Chain", play).Put(0, 84, 130, 80);
            count = Ui.Title("Count", chain, 60, Ui.White).Put(4, 0, 130, 64);
            count.GetComponent<Etch>().Lean = 0.16f;
            chainWord = Ui.Title("Word", chain, 22, Ui.White, TextAnchor.LowerLeft, "chain");
            chainWord.GetComponent<Etch>().Lean = 0.16f;
            hold = Ui.Track("Time left", chain, Ui.Blade).Put(0, 66, 118, 12);
            choices = Ui.Group("Choices", stage.Area);
            choices.anchorMin = new Vector2(0, 0.76f);
            choices.anchorMax = new Vector2(1, 0.76f);
            choices.pivot = new Vector2(0.5f, 1);
            choices.offsetMin = new Vector2(12, -112);
            choices.offsetMax = new Vector2(-12, 0);
            Ui.Columns(choices, 10);
            // like the two veils they belong to
            for (int i = 0; i < 2; i++)
                sides[i] = MakeSide(Ui.Hex(i == 0 ? 0x5a8cff : 0xa066ff));
            combos = Ui.Group("Combos", stage.Area);
            Ui.Columns(combos, 6);
            for (int i = 0; i < cards.Length; i++)
                cards[i] = MakeCard(FightTuning.Combos[i]);
            hint = new Bubble("Hint", stage.Area, 0.83f, 16, 11, true);
            call = new Bubble("Call", stage.Area, 0.2f, 0, 0, false);
            ready = new Bubble("Ready", stage.Area, 0.42f, 0, 0, false);
        }

        Side MakeSide(Color light)
        {
            var c = new Side { Paper = Ui.Plate("Choice", choices, Ui.Stone) };
            c.Paper.Light = light;
            Ui.Stack(c.Paper, 14, 13, 12, 4);
            var half = c.Paper.gameObject.AddComponent<LayoutElement>();
            half.preferredWidth = 0;
            half.flexibleWidth = 1;
            c.Name = Ui.Title("Name", c.Paper.transform, 25, Ui.White);
            c.Words = Ui.Words("Words", c.Paper.transform, 15, Ui.Ink);
            return c;
        }

        Card MakeCard(ComboTuning t)
        {
            var paper = Ui.Plate(t.Name, combos, Ui.Stone);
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

        // A stone on the bar for every fight ahead. The big one is the king
        void PlaceMarks()
        {
            var r = session.Run;
            int n = 0;
            foreach (var i in r.Course.Items)
                if (i is Arena arena)
                {
                    if (n == marks.Count)
                    {
                        var made = new Mark { Stone = Ui.Block("Fight", far.transform.parent, Ui.Ink) };
                        made.Stone.transform.localRotation = Quaternion.Euler(0, 0, 45);
                        made.Stone.gameObject.AddComponent<Outline>().effectColor = Ui.Paper;
                        marks.Add(made);
                    }
                    var m = marks[n++];
                    m.At = i.D;
                    float size = arena.Boss ? 14 : 9;
                    var t = m.Stone.rectTransform;
                    t.anchorMin = t.anchorMax = new Vector2(Mathf.Lerp(0.02f, 0.98f, (float)(i.D / r.Course.End)), 0.5f);
                    t.sizeDelta = new Vector2(size, size);
                    t.anchoredPosition = arena.Boss ? new Vector2(-9, 0) : Vector2.zero;
                }
            for (int i = 0; i < marks.Count; i++)
                Ui.On(marks[i].Stone, i < n);
        }

        void NameKing()
        {
            var king = session.Run.Course.Items.OfType<Arena>().LastOrDefault(a => a.Boss)?.Foes[0];
            if (king == null)
                return;
            kingName.text = "The " + king.Name;
            kingFace.sprite = Ui.FaceOf(king.Face);
        }

        void ShowKing(Foe king, int stage, float dt)
        {
            float hp = (float)(king.Hp / king.MaxHp);
            was = hp > was ? hp : Mathf.MoveTowards(was, hp, dt * 0.25f);
            kingHp.Part = hp;
            kingHp.Was = was;
            kingGuard.Part = (float)(king.Guard / king.MaxGuard);
            if (stage != shownStage)
            {
                shownStage = stage;
                kingStage.text = $"Stage {stage} of {king.Stages}";
            }
        }

        void ShowLives(int left, int all)
        {
            if (left < shownLives)
                lost = 1;
            shownLives = left;
            shownMax = all;
            while (hearts.Count < all)
            {
                var heart = Ui.Life("Life", lives).Put(hearts.Count * 28, 0, 26, 26);
                heart.rectTransform.pivot = Vector2.one / 2;
                heart.rectTransform.anchoredPosition += new Vector2(13, -13);
                heart.Bright = 0.7f;
                hearts.Add(heart);
            }
            for (int i = 0; i < hearts.Count; i++)
            {
                Ui.On(hearts[i], i < all);
                hearts[i].Part = i < left ? 1 : 0;
            }
            face.Light = left == 1 ? Ui.Red : Ui.Blade;
            face.Bright = left == 1 ? 1 : 0.35f;
        }

        // The one just lost swells as it goes out, and the last one left beats
        void PopLives(float dt)
        {
            lost = Mathf.Max(0, lost - dt * 3);
            for (int i = 0; i < hearts.Count; i++)
                hearts[i].transform.localScale =
                    Vector3.one
                    * (
                        i == shownLives ? 1 + lost * 0.6f
                        : i == 0 && shownLives == 1 ? 1.06f + 0.1f * Mathf.Sin(beat * 10)
                        : 1
                    );
        }

        void ShowCombo(Combo c)
        {
            if (c.Keys == shownKeys)
                return;
            shownKeys = c.Keys;
            for (int n = 0; n < cards.Length; n++)
            {
                string keys = FightTuning.Combos[n].Keys;
                bool fits = Combo.Fits((ComboKind)n, c.Keys);
                if (fits && !keys.StartsWith(c.Keys, StringComparison.Ordinal))
                    keys = Combo.SwapSides(keys);
                cards[n].Group.alpha = fits ? 1 : 0.35f;
                cards[n].Paper.Bright = fits && c.Keys.Length > 0 ? 1 : 0;
                for (int i = 0; i < keys.Length; i++)
                {
                    cards[n].Arrows[i].Way = keys[i];
                    bool lit = fits && i < c.Keys.Length;
                    cards[n].Lit[i].color = lit ? Ui.Gold : Ui.Clear;
                    cards[n].Arrows[i].color = lit ? Ui.Paper : Ui.Ink;
                }
            }
        }

        void ShowChoices(PowerGate gate)
        {
            bool right = session.Run.You.X >= 0;
            if (gate == shownGate && right == shownSide)
                return;
            shownGate = gate;
            shownSide = right;
            for (int i = 0; i < 2; i++)
            {
                var p = session.PowerOn(i == 0 ? -1 : 1, gate);
                bool here = right == (i == 1);
                sides[i].Name.text = Tuning.NameOf(p);
                sides[i].Words.text = Tuning.TextOf(p);
                sides[i].Paper.color = here ? Ui.Lit : Ui.Stone;
                sides[i].Paper.Bright = here ? 1 : 0;
            }
        }
    }
}
