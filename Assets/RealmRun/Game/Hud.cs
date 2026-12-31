using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>Everything flat: lives and bars while you play, the menu, and the end screen. It only reads the session.</summary>
    public sealed partial class Hud
    {
        const float Points = 390; // the play area is always this many points wide

        readonly Session session; readonly Canvas canvas; readonly RectTransform stage, play, menu, end;
        readonly CanvasGroup flash; readonly List<VerticalLayoutGroup> stacks = new List<VerticalLayoutGroup>();
        // While you play
        readonly RectTransform lives, runBars, bossBars, chain, choices, combos; readonly Text firstStrike, count; readonly Image far, hold, kingHp, kingGuard; readonly Bubble hint, call;
        readonly List<Heart> hearts = new List<Heart>(); readonly Card[] cards = new Card[FightTuning.Combos.Length]; readonly Choice[] sides = new Choice[2]; int shownLives = -1, shownMax = -1, shownChain = -1; double shownCharge = -1; string shownKeys; bool shownFight; Item shownGate; bool? shownSide;
        // Menu and end
        readonly Text menuTitle, menuXp, goal, gateWords, weaponWords, toHunter, toForge, endTitle, endPay, endGain, endWords; readonly Image menuBar, endBar; readonly Button[] gateButtons, weaponButtons; readonly Text[] scores = new Text[4]; readonly Text again, back;

        sealed class Card { public CanvasGroup Group; public Arrow[] Arrows; public Image[] Lit; }
        sealed class Choice { public Text Name, Words; public Image Paper; public Image[] Edge; }

        public Hud(Session session, Transform parent)
        {
            this.session = session;
            var root = new GameObject("Screens", typeof(Canvas), typeof(GraphicRaycaster)); root.transform.SetParent(parent, false); canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            MakeEventSystem(parent);
            stage = Ui.Group("Stage", root.transform); stage.anchorMin = stage.anchorMax = stage.pivot = Vector2.zero;

            var red = Ui.Group("Flash", stage).Fill(); Ui.Border(red, Ui.Red, 14); flash = red.gameObject.AddComponent<CanvasGroup>(); flash.alpha = 0; flash.blocksRaycasts = false;

            // ---------- While you play ----------
            play = Ui.Group("Play", stage);
            lives = Ui.Group("Lives", play).Put(0, 4, 200, 16); firstStrike = Ui.Words("First strike", play, 15, Ui.Ink, true, TextAnchor.MiddleRight).Row(0, 24);
            runBars = Ui.Group("Run bars", play).Row(24, 40); far = Ui.Track("Distance", runBars, Ui.Ink, 8, 6);
            bossBars = Ui.Group("King bars", play).Row(24, 40); kingHp = Ui.Track("Health", bossBars, Ui.Red, 8, 12); kingGuard = Ui.Track("Guard", bossBars, Ui.Gold, 24, 9);
            for (int i = 1; i < 3; i++) { var notch = Ui.Block("Stage mark", kingHp.transform.parent, Ui.White).rectTransform; notch.anchorMin = new Vector2(i / 3f, 0); notch.anchorMax = new Vector2(i / 3f, 1); notch.sizeDelta = new Vector2(3, 0); }
            chain = Ui.Group("Chain", play).Put(0, 50, 104, 50); count = Ui.Words("Count", chain, 38, Ui.Ink, true).Row(0, 38); hold = Ui.Track("Time left", chain, Ui.Ink, 44, 6);
            choices = Ui.Group("Choices", stage); choices.anchorMin = new Vector2(0, 0.76f); choices.anchorMax = new Vector2(1, 0.76f); choices.pivot = new Vector2(0.5f, 1); choices.offsetMin = new Vector2(12, -104); choices.offsetMax = new Vector2(-12, 0); Ui.Columns(choices, 10); for (int i = 0; i < 2; i++) sides[i] = MakeChoice();
            combos = Ui.Group("Combos", stage); Ui.Columns(combos, 6); for (int i = 0; i < cards.Length; i++) cards[i] = MakeCard(FightTuning.Combos[i]);
            hint = new Bubble("Hint", stage, 0.79f, 14, 9, Ui.Glass, Ui.White); call = new Bubble("Call", stage, 0.13f, 14, 6, Ui.Glass, Ui.Ink);

            // ---------- Menu ----------
            menu = MakePanel("Menu", 12);
            Ui.Words("Title", menu, 34, Ui.Ink, true, TextAnchor.UpperLeft, "Alternate Realm Run");
            var who = Ui.Group("Hunter", menu); Ui.Tall(who, 22); menuTitle = Ui.Words("Rank", who, 17, Ui.Gold, true, TextAnchor.MiddleLeft).Fill(); menuXp = Ui.Words("XP", who, 14, Ui.Soft, false, TextAnchor.MiddleRight).Fill(); menuBar = MakeBar(menu); goal = Ui.Words("Goal", menu, 15, Ui.Ink);
            var row = Ui.Group("Gates", menu); Ui.Columns(row, 7); Ui.Tall(row, 48); gateButtons = new Button[Tuning.Gates.Length]; for (int i = 0; i < gateButtons.Length; i++) { int gate = i; gateButtons[i] = Ui.Press("Gate " + Tuning.Gates[i].Name, row, Tuning.Gates[i].Name, false, 16, 48, () => session.PickGate(gate)); }
            gateWords = Ui.Words("Gate words", menu, 15, Ui.Soft);
            row = Ui.Group("Weapons", menu); Ui.Columns(row, 7); Ui.Tall(row, 48); weaponButtons = new Button[Tuning.WeaponCount]; for (int i = 0; i < weaponButtons.Length; i++) { var weapon = (Weapon)i; weaponButtons[i] = Ui.Press(weapon.ToString(), row, Tuning.Of(weapon).Name, false, 16, 48, () => session.PickWeapon(weapon)); }
            weaponWords = Ui.Words("Weapon words", menu, 15, Ui.Soft);
            row = Ui.Group("Growing", menu); Ui.Columns(row, 7); Ui.Tall(row, 48); toHunter = Ui.Press("To hunter", row, "", false, 16, 48, session.ShowHunter).GetComponentInChildren<Text>(); toForge = Ui.Press("To forge", row, "", false, 16, 48, session.ShowForge).GetComponentInChildren<Text>();
            Ui.Press("Start", menu, "Run", true, 21, 58, session.StartRun);

            // ---------- The end ----------
            end = MakePanel("End", 12);
            endTitle = Ui.Words("Title", end, 34, Ui.Ink, true); endPay = Ui.Words("Pay", end, 32, Ui.Ink, true); endGain = Ui.Words("Gain", end, 17, Ui.Gold, true); endBar = MakeBar(end);
            string[] names = { "Enemies cut on the run", "Blows parried or dodged", "Combos landed", "Hits taken" };
            for (int i = 0; i < 4; i++) { var line = Ui.Group(names[i], end); Ui.Tall(line, 22); Ui.Block("Rule", line, Ui.Line).Row(0, 1); Ui.Words("Name", line, 15, Ui.Ink, false, TextAnchor.LowerLeft, names[i]).Fill(); scores[i] = Ui.Words("Value", line, 15, Ui.Ink, true, TextAnchor.LowerRight).Fill(); }
            endWords = Ui.Words("Words", end, 16, Ui.Soft);
            again = Ui.Press("Again", end, "", true, 21, 58, () => { if (session.Run.Mode == Mode.Win) session.GoDeeper(); else session.StartRun(); }).GetComponentInChildren<Text>();
            back = Ui.Press("Back", end, "", false, 16, 48, () => { if (session.Run.Mode == Mode.Win) session.Bank(); else { session.ShowMenu(); if (session.Save.Points > 0) session.ShowHunter(); } }).GetComponentInChildren<Text>();
            MakeHunter(); MakeForge();
        }

        static void MakeEventSystem(Transform parent)
        {
            if (EventSystem.current != null) return; var e = new GameObject("Event system", typeof(EventSystem)); e.transform.SetParent(parent, false);
#if ENABLE_INPUT_SYSTEM && REALMRUN_INPUT_SYSTEM
            e.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            e.AddComponent<StandaloneInputModule>();
#endif
        }

        RectTransform MakePanel(string name, float gap)
        {
            var paper = Ui.Block(name, stage, Ui.Paper); var r = paper.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(0.5f, 0); r.sizeDelta = Vector2.zero;
            stacks.Add(Ui.Stack(paper, 18, 20, 20, gap)); paper.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize; return r;
        }

        Choice MakeChoice()
        {
            var c = new Choice { Paper = Ui.Block("Choice", choices, Ui.Glass) }; Ui.Stack(c.Paper, 12, 14, 12, 4); var half = c.Paper.gameObject.AddComponent<LayoutElement>(); half.preferredWidth = 0; half.flexibleWidth = 1; c.Name = Ui.Words("Name", c.Paper.transform, 19, Ui.Ink, true); c.Words = Ui.Words("Words", c.Paper.transform, 15, Ui.Ink); c.Edge = Ui.Border(c.Paper.transform, Ui.Line, 3); return c;
        }

        Card MakeCard(ComboTuning t)
        {
            var paper = Ui.Block(t.Name, combos, Ui.Glass); var c = new Card { Group = paper.gameObject.AddComponent<CanvasGroup>(), Arrows = new Arrow[t.Keys.Length], Lit = new Image[t.Keys.Length] };
            Ui.Words("Name", paper.transform, 15, Ui.Ink, true, TextAnchor.UpperCenter, t.Name).Row(8, 17, 2, 2);
            for (int i = 0; i < t.Keys.Length; i++)
            {
                var lit = Ui.Block("Arrow", paper.transform, Ui.Clear); var r = lit.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 1); r.pivot = new Vector2(0.5f, 1); r.sizeDelta = new Vector2(24, 26); r.anchoredPosition = new Vector2((i - (t.Keys.Length - 1) / 2f) * 25, -30);
                c.Lit[i] = lit; c.Arrows[i] = Ui.Arrow("Way", lit.transform, Ui.Ink).Fill();
            }
            Ui.Words("Words", paper.transform, 13, Ui.Soft, false, TextAnchor.UpperCenter, t.Text).Row(61, 32, 3, 3); Ui.Border(paper.transform, Ui.Line, 2); return c;
        }

        // ---------- Sizes ----------
        public void Fit(Rect area, Rect safe) // in pixels
        {
            float k = area.width / Points; canvas.scaleFactor = k; stage.anchoredPosition = new Vector2(area.x / k, 0); stage.sizeDelta = new Vector2(Points, area.height / k);
            float top = Mathf.Max(14, (area.height - safe.yMax) / k), bottom = safe.yMin / k; play.Fill(16, top, 16);
            combos.anchorMin = Vector2.zero; combos.anchorMax = new Vector2(1, 0); combos.pivot = new Vector2(0.5f, 0); combos.offsetMin = new Vector2(10, Mathf.Max(12, bottom)); combos.offsetMax = new Vector2(-10, Mathf.Max(12, bottom) + 98);
            foreach (var s in stacks) { s.padding.bottom = Mathf.RoundToInt(Mathf.Max(20, bottom)); LayoutRebuilder.MarkLayoutForRebuild((RectTransform)s.transform); } hint.Reset(); call.Reset();
        }

        static void On(Component c, bool on) { if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        // ---------- Pages ----------
        public void ShowPage()
        {
            On(menu, session.Page == Page.Menu); On(end, session.Page == Page.End); On(hunter, session.Page == Page.Hunter); On(forge, session.Page == Page.Forge); shownLives = shownChain = -1; shownCharge = -1; shownKeys = null; shownGate = null; shownSide = null;
            for (int i = 0; i < cards.Length; i++) On(cards[i].Group, session.Save.carried.Contains(i)); // only what he carries
            if (session.Page == Page.Hunter) ShowHunter(); if (session.Page == Page.Forge) ShowForge();
            if (session.Page == Page.Menu)
            {
                var save = session.Save; menuTitle.text = session.HunterTitle; menuXp.text = session.XpWords; Ui.SetPart(menuBar, session.LevelPart); goal.text = session.NextGoal;
                gateWords.text = session.GateWords; weaponWords.text = session.WeaponWords; Mark(gateButtons, save.gate, i => save.Beaten(i) ? Ui.Gold : save.Open(i) ? Ui.Ink : Ui.Line); Mark(weaponButtons, save.weapon, i => save.weapons.Contains(i) ? Ui.Ink : Ui.Hex(0x7d88ab));
                toHunter.text = save.Points > 0 ? $"Hunter ({save.Points} to spend)" : "Hunter"; toHunter.color = save.Points > 0 ? Ui.Gold : Ui.Ink; toForge.text = $"Forge ({save.coins} coins)";
            }
            if (session.Page == Page.End)
            {
                var r = session.Run; bool won = r.Mode == Mode.Win; endTitle.text = session.EndTitle; endPay.text = session.EndPay; endWords.text = session.EndWords; endGain.text = session.GainWords; Ui.SetPart(endBar, session.LevelPart);
                scores[0].text = $"{r.Cuts} of {r.Total}"; scores[1].text = $"{r.Answered} of {r.Blows}"; scores[2].text = r.Combos.ToString(); scores[3].text = r.Hits.ToString();
                again.text = won ? $"Go deeper for {session.NextPayTimes}×" : "Run again"; back.text = won ? $"Bank {r.Pot} coins" : session.Save.Points > 0 ? "Spend your points" : "Back to the menu";
            }
        }

        static void Mark(Button[] buttons, int picked, Func<int, Color> ink)
        {
            for (int i = 0; i < buttons.Length; i++) { buttons[i].targetGraphic.color = i == picked ? Ui.Deep : Ui.Paper; buttons[i].GetComponentInChildren<Text>().color = i == picked ? Ui.White : ink(i); }
        }

        // ---------- Every frame ----------
        public void Show()
        {
            flash.alpha = (float)session.RedFlash; bool playing = session.Page == Page.Playing; On(play, playing);
            hint.Show(playing ? session.Hint?.Words : null, 22, Points - 40); call.Show(playing ? session.Call : null, session.CallBig ? 30 : 24, Points - 24);
            var c = playing ? session.Combo : null; On(combos, c != null); if (c != null) ShowCombo(c); else shownKeys = null;
            var gate = playing ? session.NextGate() : null; On(choices, gate != null); if (gate != null) ShowChoices(gate);
            if (!playing) return;

            var r = session.Run; var f = r.Fight; var king = f != null && f.Boss ? f.Foes[0] : null;
            if (r.Lives != shownLives || r.MaxLives != shownMax) ShowLives(r.Lives, r.MaxLives);
            if (r.Charge != shownCharge || (f != null) != shownFight) { shownCharge = r.Charge; shownFight = f != null; firstStrike.text = session.FirstStrikeWords; }
            On(runBars, king == null); On(bossBars, king != null);
            if (king != null) { Ui.SetPart(kingHp, king.Hp / king.MaxHp); Ui.SetPart(kingGuard, king.Guard / king.MaxGuard); } else Ui.SetPart(far, r.D / r.End);
            bool chained = r.Chain > 0 && f == null; On(chain, chained); if (!chained) return;
            if (r.Chain != shownChain) { shownChain = r.Chain; count.text = r.Chain.ToString(); }
            Ui.SetPart(hold, r.ChainLeft / r.ChainTime);
        }

        void ShowLives(int left, int all)
        {
            shownLives = left; shownMax = all;
            while (hearts.Count < all) { var heart = Ui.Heart("Life", lives, Ui.Red).Put(hearts.Count * 23 - 1, -3, 22, 22); heart.gameObject.AddComponent<Outline>().effectColor = Ui.Paper; hearts.Add(heart); }
            for (int i = 0; i < hearts.Count; i++) { On(hearts[i], i < all); hearts[i].color = i < left ? Ui.Red : Ui.Hex(0x2a3150); }
        }

        void ShowCombo(Combo c)
        {
            if (c.Keys == shownKeys) return; shownKeys = c.Keys;
            for (int n = 0; n < cards.Length; n++)
            {
                string keys = FightTuning.Combos[n].Keys; bool fits = Run.Fits((ComboKind)n, c.Keys); if (fits && !keys.StartsWith(c.Keys, StringComparison.Ordinal)) keys = Run.SwapSides(keys); cards[n].Group.alpha = fits ? 1 : 0.25f;
                for (int i = 0; i < keys.Length; i++) { cards[n].Arrows[i].Way = keys[i]; bool lit = fits && i < c.Keys.Length; cards[n].Lit[i].color = lit ? Ui.Gold : Ui.Clear; cards[n].Arrows[i].color = lit ? Ui.Paper : Ui.Ink; }
            }
        }

        void ShowChoices(Item gate)
        {
            bool right = session.Run.X >= 0; if (gate == shownGate && right == shownSide) return; shownGate = gate; shownSide = right;
            for (int i = 0; i < 2; i++)
            {
                var p = session.PowerOn(i == 0 ? -1 : 1, gate); bool here = right == (i == 1); sides[i].Name.text = Tuning.NameOf(p); sides[i].Words.text = Tuning.TextOf(p);
                sides[i].Paper.color = here ? Ui.Hex(0x24367a, 0.95f) : Ui.Glass; foreach (var e in sides[i].Edge) e.color = here ? Ui.Ink : Ui.Line;
            }
        }
    }
}
