using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>Everything flat: lives and bars while you play, the menu, the pause, the end and the credits. Growing.cs has the hunter, and every room of the base is a RoomPage. It only reads the session.</summary>
    public sealed partial class Hud
    {
        sealed class Switch { public Forged Face; public Image Picture; public GameObject Off; public Held Held; public void Stand(float fromRight, bool bare) { Face.color = bare ? Ui.Clear : Ui.Stone; var r = Face.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(bare && fromRight > 0 ? 0 : 1, 1); r.anchoredPosition = new Vector2(bare ? 0 : -fromRight, 0); } public void Show(bool on) { Picture.color = Ui.Hex(on ? 0xeef2ff : 0x6b7599); Off.SetActive(!on); } }

        const float Points = 390, Foot = 116; // the play area is always this many points wide. Foot: how tall the menu's line of words and its buttons are

        readonly Session session; readonly GateRoom room; readonly Canvas canvas; readonly RectTransform stage, play, menu, foot, pause, end, crown; readonly CanvasGroup menuGroup, crownGroup, switchGroup; readonly List<VerticalLayoutGroup> stacks = new List<VerticalLayoutGroup>(); readonly List<Forged> lit = new List<Forged>();
        readonly Image shade, flash, through;
        readonly RectTransform switches; readonly Switch musicSwitch, soundSwitch;
        // While you play
        readonly RectTransform lives, runBars, bossBars, chain, choices, combos, stopper, strike; readonly Text firstStrike, count, chainWord, kingStage; readonly Forged face, far, hold, charge, kingFace, kingHp, kingGuard; readonly Bubble hint, call, ready;
        readonly List<Forged> hearts = new List<Forged>(); readonly List<Mark> marks = new List<Mark>(); readonly Card[] cards = new Card[FightTuning.Combos.Length]; readonly Side[] sides = new Side[2]; int shownLives = -1, shownMax = -1, shownChain = -1, shownStage = -1; double shownCharge = -1; string shownKeys; bool shownFight; Page lastPage; Item shownGate; bool? shownSide; float lost, grew, was = 1, beat, blaze;
        // The other pages
        readonly Text gateWords, startWord, atStake, endTitle, endPay, endGain, endWords; readonly Pick toHunter, toForge; readonly Sprite[] weaponPictures; readonly Forged start; readonly Component[] turns = new Component[2]; readonly Text[] scores = new Text[4]; readonly Text again, back; readonly Forged endPart, endBar;

        readonly RoomPage[] rooms;

        sealed class Card { public Forged Paper; public CanvasGroup Group; public Arrow[] Arrows; public Image[] Lit; }
        sealed class Side { public Text Name, Words; public Forged Paper; }
        sealed class Mark { public Image Stone; public double At; }

        public Hud(Session session, GateRoom room, Transform parent)
        {
            this.session = session; this.room = room;
            var root = new GameObject("Screens", typeof(Canvas), typeof(GraphicRaycaster)); root.transform.SetParent(parent, false); canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2; // Forged.shader needs them
            MakeEventSystem(parent);
            stage = Ui.Group("Stage", root.transform); stage.anchorMin = stage.anchorMax = stage.pivot = Vector2.zero;

            shade = Ui.Picture("Top shade", stage, Ui.Hex(0x0d1122, 0.75f), Skin.Fade).Row(0, 190); shade.transform.localScale = new Vector3(1, -1, 1); shade.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flash = Ui.Picture("Flash", stage, Ui.Red, Skin.Haze).Fill();

            // ---------- While you play ----------
            play = Ui.Group("Play", stage);
            face = Portrait("Hero face", play, 54); face.Put(0, 0, 54, 54); lives = Ui.Group("Lives", play).Put(63, 1, 200, 26);
            strike = Ui.Group("First strike", play).Put(61, 32, 190, 20); charge = Ui.Track("Charge", strike, Ui.Blade, 4).Put(0, 4, 96, 13); firstStrike = Ui.Words("Words", strike, 13, Ui.Ink, true, TextAnchor.MiddleLeft).Put(102, 0, 120, 20).Lift();
            stopper = Ui.Block("Pause", play, Ui.Clear).rectTransform; stopper.anchorMin = stopper.anchorMax = stopper.pivot = Vector2.one; stopper.sizeDelta = new Vector2(66, 62); stopper.anchoredPosition = new Vector2(16, 12); stopper.GetComponent<Image>().raycastTarget = true;
            var stopFace = Ui.Plate("Face", stopper, Ui.Stone).Put(8, 12, 42, 42); for (int i = 0; i < 2; i++) Ui.Block("Bar", stopFace.transform, Ui.Ink).Put(14 + i * 9, 13, 5, 16); stopFace.gameObject.AddComponent<Squeeze>(); var stop = stopper.gameObject.AddComponent<Button>(); stop.transition = Selectable.Transition.None; stop.navigation = new Navigation { mode = Navigation.Mode.None }; stop.onClick.AddListener(() => Ui.Tapped?.Invoke()); stop.onClick.AddListener(session.Pause);
            runBars = Ui.Group("Run bars", play).Row(64, 12); far = Ui.Track("Distance", runBars, Ui.Ink).Row(1, 10);
            bossBars = Ui.Group("King bars", play).Row(64, 62); kingFace = Portrait("King face", bossBars, 62); kingFace.Light = Ui.Red; kingFace.Bright = 0.8f; var corner = kingFace.rectTransform; corner.anchorMin = corner.anchorMax = corner.pivot = Vector2.one; corner.sizeDelta = new Vector2(62, 62); corner.anchoredPosition = Vector2.zero;
            Ui.Title("King", bossBars, 24, Ui.White, text: "The King").Row(-3, 28, 4, 68); kingStage = Ui.Words("Stage", bossBars, 14, Ui.Ink, true, TextAnchor.UpperRight).Row(5, 20, 0, 72).Lift();
            kingHp = Ui.Track("Health", bossBars, Ui.Red, 3).Row(26, 19, 0, 66); kingGuard = Ui.Track("Guard", bossBars, Ui.Gold).Row(48, 11, 0, 72);
            chain = Ui.Group("Chain", play).Put(0, 84, 130, 80); count = Ui.Title("Count", chain, 60, Ui.White).Put(4, 0, 130, 64); count.GetComponent<Etch>().Lean = 0.16f; chainWord = Ui.Title("Word", chain, 22, Ui.White, TextAnchor.LowerLeft, "chain"); chainWord.GetComponent<Etch>().Lean = 0.16f; hold = Ui.Track("Time left", chain, Ui.Blade).Put(0, 66, 118, 12);
            choices = Ui.Group("Choices", stage); choices.anchorMin = new Vector2(0, 0.76f); choices.anchorMax = new Vector2(1, 0.76f); choices.pivot = new Vector2(0.5f, 1); choices.offsetMin = new Vector2(12, -112); choices.offsetMax = new Vector2(-12, 0); Ui.Columns(choices, 10); for (int i = 0; i < 2; i++) sides[i] = MakeSide(Ui.Hex(i == 0 ? 0x5a8cff : 0xa066ff)); // like the two veils they belong to
            combos = Ui.Group("Combos", stage); Ui.Columns(combos, 6); for (int i = 0; i < cards.Length; i++) cards[i] = MakeCard(FightTuning.Combos[i]);
            hint = new Bubble("Hint", stage, 0.83f, 16, 11, true); call = new Bubble("Call", stage, 0.2f, 0, 0, false); ready = new Bubble("Ready", stage, 0.42f, 0, 0, false);

            // ---------- Menu ----------
            // The gate room is the menu: the gate shows its own rank, you swipe to turn to another, and he holds what you will fight with. Keep words and plates off it
            menu = Ui.Group("Menu", stage).Fill(); menu.gameObject.AddComponent<Rise>(); menuGroup = menu.GetComponent<CanvasGroup>();
            var wipe = Ui.Block("Swipe", menu, Ui.Clear).Fill(); wipe.raycastTarget = true; wipe.gameObject.AddComponent<Swipe>().Turned = session.TurnGate;
            var dusk = Ui.Picture("Dusk", menu, Ui.Hex(0x0d1122, 0.95f), Skin.Fade).rectTransform; dusk.anchorMin = Vector2.zero; dusk.anchorMax = new Vector2(1, 0); dusk.pivot = new Vector2(0.5f, 0); dusk.sizeDelta = new Vector2(0, 300); dusk.anchoredPosition = new Vector2(0, -30);
            crown = Ui.Group("Name", stage); crownGroup = crown.gameObject.AddComponent<CanvasGroup>(); crownGroup.blocksRaycasts = false; var logo = Ui.Picture("Name", crown, Ui.White, Resources.Load<Sprite>("Icons/Logo")).Fill(); logo.preserveAspect = true;
            for (int i = 0; i < 2; i++)
            {
                int way = i * 2 - 1; var turn = Ui.Block(way < 0 ? "Easier gate" : "Harder gate", menu, Ui.Clear); turn.raycastTarget = true; var r = turn.rectTransform; r.anchorMin = r.anchorMax = new Vector2(i, 1 - GateRoom.Middle); r.pivot = new Vector2(i, 0.5f); r.sizeDelta = new Vector2(58, 110); r.anchoredPosition = Vector2.zero;
                var tip = Ui.Arrow("Way", turn.transform, Ui.White).Fill(); tip.Way = way < 0 ? 'l' : 'r'; tip.Bare = true; var dark = tip.gameObject.AddComponent<Shadow>(); dark.effectColor = Ui.Hex(0x080a16, 0.9f); dark.effectDistance = new Vector2(0, -2);
                turn.gameObject.AddComponent<Squeeze>(); var b = turn.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None }; b.onClick.AddListener(() => session.TurnGate(way)); turns[i] = turn;
            }
            foot = Ui.Group("Foot", menu); foot.anchorMin = Vector2.zero; foot.anchorMax = new Vector2(1, 0); foot.pivot = new Vector2(0.5f, 0);
            gateWords = Ui.Words("Gate words", foot, 16, Ui.Ink, false, TextAnchor.UpperCenter).Row(0, 20).Lift();
            weaponPictures = new Sprite[Tuning.WeaponCount]; for (int i = 0; i < weaponPictures.Length; i++) weaponPictures[i] = Resources.Load<Sprite>("Icons/" + (Weapon)i);
            var row = Ui.Group("Buttons", foot).Row(Foot - 82, 82); toHunter = Ui.Choice("To hunter", row, "", 14, Ui.Gold, Resources.Load<Sprite>("Icons/Hero face"), session.ShowHunter); toHunter.Face.Put(0, 0, 84, 82);
            toForge = Ui.Choice("To forge", row, "Forge", 14, Ui.Blade, weaponPictures[0], () => session.Visit(session.Forge)); toForge.Face.Put(270, 0, 84, 82); start = Ui.Press("Start", row, "", true, 42, 82, () => room.Enter(session.StartRun)).GetComponent<Forged>().Fill(93, 0, 93); startWord = start.GetComponentInChildren<Text>(); lit.Add(start);

            // ---------- The two switches, side by side on a plate each in the pause. On the menu only their pictures, one in each corner, clear of the name ----------
            switches = Ui.Group("Switches", stage); switchGroup = switches.gameObject.AddComponent<CanvasGroup>(); musicSwitch = MakeSwitch("Music", 46, () => { if (Woken(musicSwitch)) return; session.Save.musicOff = !session.Save.musicOff; session.Keep(); ShowPage(); }); soundSwitch = MakeSwitch("Sound", 0, () => { if (Woken(soundSwitch)) return; session.Save.soundOff = !session.Save.soundOff; session.Keep(); ShowPage(); });

            // ---------- Paused ----------
            pause = MakePanel("Paused", 12); Ui.Title("Title", pause, 50, Ui.White, text: "Paused"); atStake = Ui.Words("At stake", pause, 16, Ui.Soft); lit.Add(Ui.Press("Carry on", pause, "Carry on", true, 28, 62, () => { session.Resume(); ShowPage(); }).GetComponent<Forged>()); Ui.Press("Leave", pause, "Leave the run", false, 16, 48, session.ShowMenu);

            // ---------- The end ----------
            end = MakePanel("End", 12);
            endTitle = Ui.Title("Title", end, 64, Ui.White); endPay = Ui.Words("Pay", end, 22, Ui.Ink, true); var part = Ui.Group("Part", end); Ui.Tall(part, 16); endPart = Ui.Track("Bar", part, Ui.Ink).Fill(); endGain = Ui.Words("Gain", end, 17, Ui.Gold, true); endBar = MakeBar(end);
            string[] scoreNames = { "Enemies cut on the run", "Blows parried or dodged", "Combos landed", "Hits taken" }; var table = Ui.Group("Scores", end); Ui.Stack(table, 0, 0, 0, 0);
            for (int i = 0; i < 4; i++) { var line = Ui.Group(scoreNames[i], table); Ui.Tall(line, 32); Ui.Block("Rule", line, Ui.Line).Row(0, 1); Ui.Words("Name", line, 16, Ui.Soft, false, TextAnchor.MiddleLeft, scoreNames[i]).Fill(); scores[i] = Ui.Words("Value", line, 17, Ui.Ink, true, TextAnchor.MiddleRight).Fill(); }
            endWords = Ui.Words("Words", end, 16, Ui.Ink);
            again = Ui.Press("Again", end, "", true, 28, 62, () => { if (session.Run.Mode == Mode.Win) session.GoDeeper(); else session.StartRun(); }).GetComponentInChildren<Text>(); lit.Add(again.GetComponentInParent<Forged>());
            back = Ui.Press("Back", end, "", false, 16, 48, () => { if (session.Run.Mode == Mode.Win) session.Bank(); else { session.ShowMenu(); if (session.Save.Points > 0) session.ShowHunter(); } }).GetComponentInChildren<Text>();
            MakeHunter(); rooms = new RoomPage[] { new ForgePage(this, session) }; MakeCredits(); through = Ui.Block("Through the gate", stage, Ui.Clear).Fill();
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

        // A small plate with a picture on it. When it is off the picture is dim and struck through
        Switch MakeSwitch(string icon, float fromRight, UnityEngine.Events.UnityAction click)
        {
            var s = new Switch { Face = Ui.Plate(icon + " switch", switches, Ui.Stone) }; var r = s.Face.rectTransform; r.anchorMin = r.anchorMax = r.pivot = Vector2.one; r.sizeDelta = new Vector2(40, 40); r.anchoredPosition = new Vector2(-fromRight, 0);
            s.Picture = Ui.Picture("Picture", s.Face.transform, Ui.Ink, Resources.Load<Sprite>("Icons/" + icon)).Fill(9, 9, 9, 9); var dark = s.Picture.gameObject.AddComponent<Shadow>(); dark.effectColor = Ui.Hex(0x080a16, 0.9f); dark.effectDistance = new Vector2(0, -2); var bar = Ui.Block("Off", s.Face.transform, Ui.Red).rectTransform; bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0.5f); bar.sizeDelta = new Vector2(3, 30); bar.localRotation = Quaternion.Euler(0, 0, 45); s.Off = bar.gameObject;
            s.Held = s.Face.gameObject.AddComponent<Held>(); Ui.Pressable(s.Face, click); return s;
        }

        // A browser lets no sound out until the first touch, so until then both switches look off: nothing can be heard. If that first touch is
        // on a switch, it only lets the sound in. Turning it straight off again would leave the game silent with the switch saying it is on
        bool heard; float heardAt = float.MaxValue;
        bool Woken(Switch s) { if (!heard) return true; if (heardAt >= s.Held.At - 0.1f) { heardAt = float.MinValue; return true; } return false; }
        void Listen() { bool now = Sounds.Audible(); if (now == heard) return; heard = now; heardAt = now ? Time.unscaledTime : float.MaxValue; ShowSwitches(); }
        void ShowSwitches() { musicSwitch.Show(heard && !session.Save.musicOff); soundSwitch.Show(heard && !session.Save.soundOff); }

        // Rows stacked up from the bottom of the screen, on the dark the hall fades into
        internal RectTransform MakePanel(string name, float gap)
        {
            var r = Ui.Group(name, stage); r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(0.5f, 0); r.sizeDelta = Vector2.zero; r.gameObject.AddComponent<Rise>(); var dark = Ui.Hex(0x0d1122, 0.93f);
            var floor = Ui.Block("Dark", r, dark).Fill(0, 40, 0, -40); floor.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; floor.raycastTarget = true; // it goes on below, so the page can rise
            var fade = Ui.Picture("Fade", r, dark, Skin.Fade); fade.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; var f = fade.rectTransform; f.anchorMin = new Vector2(0, 1); f.anchorMax = Vector2.one; f.pivot = new Vector2(0.5f, 0); f.sizeDelta = new Vector2(0, 150); f.anchoredPosition = new Vector2(0, -40);
            stacks.Add(Ui.Stack(r, 18, 20, 20, gap)); r.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize; return r;
        }

        /// <summary>A button that glows in the colour of the gate.</summary>
        internal void Lit(Forged button) => lit.Add(button);

        /// <summary>The hero can look like somebody else. who: the same as Troupe.Hero.</summary>
        internal void Wear(string who) { var picture = Resources.Load<Sprite>("Icons/" + who + " face"); if (picture != null) face.transform.Find("Hole/Face").GetComponent<Image>().sprite = toHunter.Picture.sprite = picture; }

        // Somebody's face in a frame, a little larger than the frame
        static Forged Portrait(string icon, Transform parent, float size)
        {
            var frame = Ui.Plate(icon, parent, Ui.Hex(0x39456f)); var hole = Ui.Group("Hole", frame.transform).Fill(4, 4, 4, 4); hole.gameObject.AddComponent<RectMask2D>(); Ui.Picture("Face", hole, Ui.White, Resources.Load<Sprite>("Icons/" + icon)).Fill(-1, 0, -1, -2); return frame;
        }

        Side MakeSide(Color light)
        {
            var c = new Side { Paper = Ui.Plate("Choice", choices, Ui.Stone) }; c.Paper.Light = light; Ui.Stack(c.Paper, 14, 13, 12, 4); var half = c.Paper.gameObject.AddComponent<LayoutElement>(); half.preferredWidth = 0; half.flexibleWidth = 1; c.Name = Ui.Title("Name", c.Paper.transform, 25, Ui.White); c.Words = Ui.Words("Words", c.Paper.transform, 15, Ui.Ink); return c;
        }

        Card MakeCard(ComboTuning t)
        {
            var paper = Ui.Plate(t.Name, combos, Ui.Stone); paper.Light = Ui.Gold; var c = new Card { Paper = paper, Group = paper.gameObject.AddComponent<CanvasGroup>(), Arrows = new Arrow[t.Keys.Length], Lit = new Image[t.Keys.Length] };
            Ui.Title("Name", paper.transform, 20, Ui.White, TextAnchor.UpperCenter, t.Name).Row(9, 22, 2, 2);
            for (int i = 0; i < t.Keys.Length; i++)
            {
                var lit = Ui.Block("Arrow", paper.transform, Ui.Clear); var r = lit.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 1); r.pivot = new Vector2(0.5f, 1); r.sizeDelta = new Vector2(24, 26); r.anchoredPosition = new Vector2((i - (t.Keys.Length - 1) / 2f) * 25, -36);
                c.Lit[i] = lit; c.Arrows[i] = Ui.Arrow("Way", lit.transform, Ui.Ink).Fill();
            }
            Ui.Words("Words", paper.transform, 13, Ui.Ink, false, TextAnchor.UpperCenter, t.Text).Row(67, 34, 6, 6); return c;
        }

        // ---------- Sizes ----------
        public void Fit(Rect area, Rect safe) // in pixels
        {
            float k = area.width / Points; canvas.scaleFactor = k; stage.anchoredPosition = new Vector2(area.x / k, 0); stage.sizeDelta = new Vector2(Points, area.height / k); if (EventSystem.current != null) EventSystem.current.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(8 * k)); // a thumb wobbles further than a mouse
            float top = Mathf.Max(16, (area.height - safe.yMax) / k + 6), bottom = safe.yMin / k; play.Fill(16, top, 16); switches.Row(top, 40, 16, 16); crown.Row(top - 4, 96); foot.offsetMin = new Vector2(18, Mathf.Max(22, bottom + 6)); foot.offsetMax = new Vector2(-18, foot.offsetMin.y + Foot); creditsPage.Fill(0, top); creditsStack.padding.bottom = Mathf.RoundToInt(bottom + 40);
            combos.anchorMin = Vector2.zero; combos.anchorMax = new Vector2(1, 0); combos.pivot = new Vector2(0.5f, 0); combos.offsetMin = new Vector2(10, Mathf.Max(12, bottom)); combos.offsetMax = new Vector2(-10, Mathf.Max(12, bottom) + 108);
            foreach (var s in stacks) { s.padding.bottom = Mathf.RoundToInt(Mathf.Max(20, bottom)); LayoutRebuilder.MarkLayoutForRebuild((RectTransform)s.transform); } hint.Reset(); call.Reset();
        }

        /// <summary>Nothing flat at all, for a clean picture.</summary>
        public bool Hidden { get => !canvas.enabled; set { if (canvas.enabled == value) canvas.enabled = !value; } }

        /// <summary>Whether the pause button is under this spot, in pixels.</summary>
        public bool Covers(Vector2 at) => !Hidden && stopper.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(stopper, at, null);

        /// <summary>Escape, or the back button on Android.</summary>
        public void Back()
        {
            if (room.Going > 0) return; if (credits.gameObject.activeSelf) HideCredits(); else if (session.Paused) { session.Resume(); ShowPage(); } else if (session.Page == Page.Hunter || session.Page == Page.Room) session.ShowMenu(); else session.Pause();
        }

        static void On(Component c, bool on) { if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        // ---------- Pages ----------
        public void ShowPage()
        {
            bool named = credits.gameObject.activeSelf, waiting = session.Paused && session.CountDown == 0;
            On(menu, session.Page == Page.Menu && !named); On(crown, session.Page == Page.Menu && !named); On(pause, waiting); On(end, session.Page == Page.End); On(hunter, session.Page == Page.Hunter && !named); foreach (var r in rooms) On(r.Panel, r.Here); shownLives = shownChain = shownStage = -1; shownCharge = -1; shownKeys = null; shownGate = null; shownSide = null;
            for (int i = 0; i < cards.Length; i++) On(cards[i].Group, session.Save.Carries((ComboKind)i)); // only what he carries
            On(switches, waiting || session.Page == Page.Menu && !named); bool bare = session.Page == Page.Menu; musicSwitch.Stand(46, bare); soundSwitch.Stand(0, bare); ShowSwitches();
            if (session.Page == Page.Hunter) ShowHunter(); foreach (var r in rooms) if (r.Here) r.Show();
            if (session.Page == Page.Menu)
            {
                var save = session.Save; bool shut = session.Shut; gateWords.text = session.GateWords; On(turns[0], session.Shown > 0); On(turns[1], session.Shown < Tuning.Gates.Length - 1);
                start.Kind = shut ? Forged.Shape.Plate : Forged.Shape.Gate; start.color = shut ? Ui.Stone : Ui.White; start.Bright = shut ? 0 : 0.9f; start.GetComponent<Button>().interactable = !shut; startWord.text = shut ? "Closed" : "Run"; startWord.fontSize = shut ? 28 : 42; startWord.color = shut ? Ui.Hex(0x8b97bf) : Ui.White;
                toHunter.Name.text = save.Points > 1 ? $"{save.Points} points" : save.Points > 0 ? "1 point" : $"Level {save.Level}"; toHunter.Name.color = save.Points > 0 ? Ui.Gold : Ui.Ink; toHunter.Face.Bright = save.Points > 0 ? 1 : 0; toForge.Picture.sprite = weaponPictures[(int)save.Weapon]; toForge.Name.color = Ui.Ink;
            }
            if (session.Page == Page.Playing) { PlaceMarks(); if (lastPage != Page.Playing) blaze = 1; } lastPage = session.Page;
            if (waiting) { int pot = session.Run.Pot; atStake.text = pot > 0 ? $"Leave now and you lose the {pot} coins you have at stake." : $"Gate {session.Run.Gate.Name}. A run you leave pays nothing."; }
            if (session.Page == Page.End)
            {
                var r = session.Run; bool won = r.Mode == Mode.Win; endTitle.text = session.EndTitle; endPay.text = session.EndPay; endPay.color = won ? Ui.Gold : Ui.Ink; endWords.text = session.EndWords; endPart.Light = won ? Ui.Gold : Ui.Red; endPart.Part = won ? r.BasePay / (float)r.Gate.Worth : (float)(r.D / r.End); endGain.text = session.GainWords; endBar.Part = (float)session.LevelPart;
                scores[0].text = $"{r.Cuts} of {r.Total}"; scores[1].text = $"{r.Answered} of {r.Blows}"; scores[2].text = r.Combos.ToString(); scores[3].text = r.Hits.ToString();
                again.text = won ? $"Go deeper for {session.NextPayTimes}×" : "Run again"; back.text = won ? $"Bank {r.Pot} coins" : session.Save.Points > 0 ? "Spend your points" : "Back to the menu";
            }
        }

        // A stone on the bar for every fight ahead. The big one is the king
        void PlaceMarks()
        {
            var r = session.Run; int n = 0;
            foreach (var i in r.Items) if (i.Kind == ItemKind.Arena)
            {
                if (n == marks.Count) { var made = new Mark { Stone = Ui.Block("Fight", far.transform.parent, Ui.Ink) }; made.Stone.transform.localRotation = Quaternion.Euler(0, 0, 45); made.Stone.gameObject.AddComponent<Outline>().effectColor = Ui.Paper; marks.Add(made); }
                var m = marks[n++]; m.At = i.D; float size = i.Boss ? 14 : 9; var t = m.Stone.rectTransform; t.anchorMin = t.anchorMax = new Vector2(Mathf.Lerp(0.02f, 0.98f, (float)(i.D / r.End)), 0.5f); t.sizeDelta = new Vector2(size, size); t.anchoredPosition = i.Boss ? new Vector2(-9, 0) : Vector2.zero;
            }
            for (int i = 0; i < marks.Count; i++) On(marks[i].Stone, i < n);
        }

        // ---------- Every frame ----------
        public void Show(float dt)
        {
            Listen();
            bool running = session.Page == Page.Playing, playing = running && !session.Paused; beat += dt; float going = room.Going; blaze = Mathf.Max(0, blaze - dt / 0.6f); var light = session.Run != null ? GateRoom.ColorOf(session.Run.Tier) : room.Light; var glow = Color.Lerp(light, Color.white, 0.45f); glow.a = Mathf.Max(Mathf.InverseLerp(0.75f, 1, going), blaze * blaze); through.color = glow; On(through, glow.a > 0);
            foreach (var piece in lit) piece.Light = light; crownGroup.alpha = switchGroup.alpha = 1 - Mathf.Clamp01(going * 3); if (going > 0) menuGroup.alpha = crownGroup.alpha; menuGroup.interactable = going <= 0; On(play, running); On(stopper, playing); On(shade, running);
            bool last = running && session.Run.Active && session.Run.Lives == 1; flash.color = Ui.Hex(0xf0463a, Mathf.Max((float)session.RedFlash * 0.9f, last ? 0.24f + 0.06f * Mathf.Sin(beat * 5) : 0));
            hint.Show(playing ? session.Hint?.Words : null, 20, Points - 40, dt); call.Show(playing ? session.Call : null, session.CallBig ? 32 : 24, Points - 32, dt);
            ready.Show(session.Paused && session.CountDown > 0 ? session.CountDown.ToString() : null, 96, 200, dt);
            var c = playing ? session.Combo : null; On(combos, c != null); if (c != null) ShowCombo(c); else shownKeys = null;
            var gate = playing ? session.NextGate() : null; On(choices, gate != null); if (gate != null) ShowChoices(gate);
            if (!running) return;

            var r = session.Run; var f = r.Fight; var king = f != null && f.Boss ? f.Foes[0] : null;
            if (r.Lives != shownLives || r.MaxLives != shownMax) ShowLives(r.Lives, r.MaxLives); PopLives(dt);
            if (r.Charge != shownCharge || (f != null) != shownFight) { shownCharge = r.Charge; shownFight = f != null; firstStrike.text = session.FirstStrikeWords; firstStrike.color = r.Charge > 0 ? Ui.Ink : Ui.Soft; charge.Part = (float)(r.Charge / Tuning.FullCharge); charge.Bright = 1; }
            On(strike, f == null); On(runBars, king == null); On(bossBars, king != null);
            if (king != null) ShowKing(king, f.Stage + 1, dt);
            else { was = 1; far.Part = (float)(r.D / r.End); foreach (var m in marks) m.Stone.color = r.D > m.At - 0.5 ? Ui.Blade : m.At >= r.End ? Ui.Red : Ui.Ink; }
            bool chained = r.Chain > 0 && f == null; On(chain, chained); if (!chained) return;
            if (r.Chain != shownChain) { if (r.Chain > shownChain && shownChain >= 0) grew = 1; shownChain = r.Chain; count.text = r.Chain.ToString(); chainWord.Put(count.preferredWidth + 12, 26, 80, 27); }
            grew = Mathf.Max(0, grew - dt * 6); count.transform.localScale = Vector3.one * (1 + grew * 0.22f); float left = (float)(r.ChainLeft / r.ChainTime); hold.Part = left; hold.Light = left < 0.3f ? Ui.Red : Ui.Blade;
        }

        void ShowKing(Foe king, int stage, float dt)
        {
            float hp = (float)(king.Hp / king.MaxHp); was = hp > was ? hp : Mathf.MoveTowards(was, hp, dt * 0.25f); kingHp.Part = hp; kingHp.Was = was; kingGuard.Part = (float)(king.Guard / king.MaxGuard);
            if (stage != shownStage) { shownStage = stage; kingStage.text = $"Stage {stage} of 3"; }
        }

        void ShowLives(int left, int all)
        {
            if (left < shownLives) lost = 1; shownLives = left; shownMax = all;
            while (hearts.Count < all) { var heart = Ui.Life("Life", lives).Put(hearts.Count * 28, 0, 26, 26); heart.rectTransform.pivot = Vector2.one / 2; heart.rectTransform.anchoredPosition += new Vector2(13, -13); heart.Bright = 0.7f; hearts.Add(heart); }
            for (int i = 0; i < hearts.Count; i++) { On(hearts[i], i < all); hearts[i].Part = i < left ? 1 : 0; } face.Light = left == 1 ? Ui.Red : Ui.Blade; face.Bright = left == 1 ? 1 : 0.35f;
        }

        // The one just lost swells as it goes out, and the last one left beats
        void PopLives(float dt)
        {
            lost = Mathf.Max(0, lost - dt * 3); for (int i = 0; i < hearts.Count; i++) hearts[i].transform.localScale = Vector3.one * (i == shownLives ? 1 + lost * 0.6f : i == 0 && shownLives == 1 ? 1.06f + 0.1f * Mathf.Sin(beat * 10) : 1);
        }

        void ShowCombo(Combo c)
        {
            if (c.Keys == shownKeys) return; shownKeys = c.Keys;
            for (int n = 0; n < cards.Length; n++)
            {
                string keys = FightTuning.Combos[n].Keys; bool fits = Run.Fits((ComboKind)n, c.Keys); if (fits && !keys.StartsWith(c.Keys, StringComparison.Ordinal)) keys = Run.SwapSides(keys); cards[n].Group.alpha = fits ? 1 : 0.35f; cards[n].Paper.Bright = fits && c.Keys.Length > 0 ? 1 : 0;
                for (int i = 0; i < keys.Length; i++) { cards[n].Arrows[i].Way = keys[i]; bool lit = fits && i < c.Keys.Length; cards[n].Lit[i].color = lit ? Ui.Gold : Ui.Clear; cards[n].Arrows[i].color = lit ? Ui.Paper : Ui.Ink; }
            }
        }

        void ShowChoices(Item gate)
        {
            bool right = session.Run.X >= 0; if (gate == shownGate && right == shownSide) return; shownGate = gate; shownSide = right;
            for (int i = 0; i < 2; i++)
            {
                var p = session.PowerOn(i == 0 ? -1 : 1, gate); bool here = right == (i == 1); sides[i].Name.text = Tuning.NameOf(p); sides[i].Words.text = Tuning.TextOf(p);
                sides[i].Paper.color = here ? Ui.Lit : Ui.Stone; sides[i].Paper.Bright = here ? 1 : 0;
            }
        }
    }

    /// <summary>When a press on it began.</summary>
    sealed class Held : MonoBehaviour, IPointerDownHandler { public float At; public void OnPointerDown(PointerEventData e) => At = Time.unscaledTime; }
}
