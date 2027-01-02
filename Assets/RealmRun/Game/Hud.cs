using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>Everything flat: lives and bars while you play, the menu, the pause, the end and the credits. Every screen has its own Hud file, and every room of the base is a RoomPage. It only reads the session.</summary>
    public sealed partial class Hud
    {
        internal const float Points = 390; // the play area is always this many points wide
        const float Foot = 116; // how tall the menu's line of words and its buttons are

        readonly Session session;
        readonly GateRoom room;
        readonly Canvas canvas;
        RectTransform stage,
            play,
            menu,
            foot,
            pause,
            end,
            crown;
        CanvasGroup menuGroup,
            crownGroup,
            switchGroup;
        readonly List<VerticalLayoutGroup> stacks = new List<VerticalLayoutGroup>();
        readonly List<Forged> lit = new List<Forged>();
        readonly Image shade,
            flash,
            through;

        // The other pages
        Text gateWords,
            startWord,
            atStake,
            endTitle,
            endPay,
            endGain,
            endWords;

        readonly RoomPage[] rooms;

        public Hud(Session session, GateRoom room, Transform parent)
        {
            this.session = session;
            this.room = room;
            var root = new GameObject("Screens", typeof(Canvas), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2; // Forged.shader needs them
            MakeEventSystem(parent);
            stage = Ui.Group("Stage", root.transform);
            stage.anchorMin = stage.anchorMax = stage.pivot = Vector2.zero;

            shade = Ui.Picture("Top shade", stage, Ui.Hex(0x0d1122, 0.75f), Skin.Fade).Row(0, 190);
            shade.transform.localScale = new Vector3(1, -1, 1);
            shade.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flash = Ui.Picture("Flash", stage, Ui.Red, Skin.Haze).Fill();
            MakePlay();
            MakeMenu();
            MakeSwitches();
            MakePause();
            MakeEnd();
            MakeHunter();
            rooms = new RoomPage[] { new ForgePage(this, session), new MirrorPage(this, session, room) };
            MakeCredits();
            through = Ui.Block("Through the gate", stage, Ui.Clear).Fill();
        }

        static void MakeEventSystem(Transform parent)
        {
            if (EventSystem.current != null)
                return;
            var e = new GameObject("Event system", typeof(EventSystem));
            e.transform.SetParent(parent, false);
#if ENABLE_INPUT_SYSTEM && REALMRUN_INPUT_SYSTEM
            e.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            e.AddComponent<StandaloneInputModule>();
#endif
        }

        // Rows stacked up from the bottom of the screen, on the dark the hall fades into
        internal RectTransform MakePanel(string name, float gap)
        {
            var r = Ui.Group(name, stage);
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(1, 0);
            r.pivot = new Vector2(0.5f, 0);
            r.sizeDelta = Vector2.zero;
            r.gameObject.AddComponent<Rise>();
            var dark = Ui.Hex(0x0d1122, 0.93f);
            var floor = Ui.Block("Dark", r, dark).Fill(0, 40, 0, -40);
            floor.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            floor.raycastTarget = true; // it goes on below, so the page can rise
            var fade = Ui.Picture("Fade", r, dark, Skin.Fade);
            fade.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var f = fade.rectTransform;
            f.anchorMin = new Vector2(0, 1);
            f.anchorMax = Vector2.one;
            f.pivot = new Vector2(0.5f, 0);
            f.sizeDelta = new Vector2(0, 150);
            f.anchoredPosition = new Vector2(0, -40);
            stacks.Add(Ui.Stack(r, 18, 20, 20, gap));
            r.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return r;
        }

        // All of the screen, for a page that lays itself out
        internal RectTransform MakeScreen(string name)
        {
            var r = Ui.Group(name, stage).Fill();
            r.gameObject.AddComponent<Rise>();
            return r;
        }

        /// <summary>A button that glows in the colour of the gate.</summary>
        internal void Lit(Forged button) => lit.Add(button);

        /// <summary>The hero can look like somebody else.</summary>
        internal void Wear(PersonRole who)
        {
            var picture = Resources.Load<Sprite>("Icons/" + who.Name + " face");
            if (picture != null)
                face.transform.Find("Hole/Face").GetComponent<Image>().sprite = toHunter.Picture.sprite = toMirror.Picture.sprite = picture;
        }

        // Somebody's face in a frame, a little larger than the frame
        static Forged Portrait(string name, Transform parent, out Image face)
        {
            var frame = Ui.Plate(name, parent, Ui.Hex(0x39456f));
            var hole = Ui.Group("Hole", frame.transform).Fill(4, 4, 4, 4);
            hole.gameObject.AddComponent<RectMask2D>();
            (face = Ui.Picture("Face", hole, Ui.White, null)).Fill(-1, 0, -1, -2);
            return frame;
        }

        static Sprite FaceOf(string whose) => Resources.Load<Sprite>($"Icons/{whose} face");

        // ---------- Sizes ----------
        public void Fit(Rect area, Rect safe) // in pixels
        {
            float k = area.width / Points;
            canvas.scaleFactor = k;
            stage.anchoredPosition = new Vector2(area.x / k, 0);
            stage.sizeDelta = new Vector2(Points, area.height / k);
            // a thumb wobbles further than a mouse
            if (EventSystem.current != null)
                EventSystem.current.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(8 * k));
            float top = Mathf.Max(16, (area.height - safe.yMax) / k + 6),
                bottom = safe.yMin / k;
            play.Fill(16, top, 16);
            switches.Row(top, 40, 16, 16);
            crown.Row(top - 4, 96);
            foot.offsetMin = new Vector2(18, Mathf.Max(22, bottom + 6));
            foot.offsetMax = new Vector2(-18, foot.offsetMin.y + Foot);
            creditsPage.Fill(0, top);
            creditsStack.padding.bottom = Mathf.RoundToInt(bottom + 40);
            combos.anchorMin = Vector2.zero;
            combos.anchorMax = new Vector2(1, 0);
            combos.pivot = new Vector2(0.5f, 0);
            combos.offsetMin = new Vector2(10, Mathf.Max(12, bottom));
            combos.offsetMax = new Vector2(-10, Mathf.Max(12, bottom) + 108);
            foreach (var s in stacks)
            {
                s.padding.bottom = Mathf.RoundToInt(Mathf.Max(20, bottom));
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform)s.transform);
            }
            foreach (var r in rooms)
                r.Fit(area.height / k, top, bottom);
            hint.Reset();
            call.Reset();
        }

        /// <summary>Nothing flat at all, for a clean picture.</summary>
        public bool Hidden
        {
            get => !canvas.enabled;
            set
            {
                if (canvas.enabled == value)
                    canvas.enabled = !value;
            }
        }

        /// <summary>Whether the pause button is under this spot, in pixels.</summary>
        public bool Covers(Vector2 at) =>
            !Hidden && stopper.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(stopper, at, null);

        /// <summary>Escape, or the back button on Android.</summary>
        public void Back()
        {
            if (room.Going > 0)
                return;
            if (credits.gameObject.activeSelf)
                HideCredits();
            else if (session.Paused)
            {
                session.Resume();
                ShowPage();
            }
            else if (session.Page == Page.Hunter || session.Page == Page.Room)
                session.ShowMenu();
            else
                session.Pause();
        }

        static void On(Component c, bool on)
        {
            if (c.gameObject.activeSelf != on)
                c.gameObject.SetActive(on);
        }

        // ---------- Pages ----------
        public void ShowPage()
        {
            bool named = credits.gameObject.activeSelf,
                waiting = session.Paused && session.CountDown == 0;
            On(menu, session.Page == Page.Menu && !named);
            On(crown, session.Page == Page.Menu && !named);
            On(pause, waiting);
            On(end, session.Page == Page.End);
            On(hunter, session.Page == Page.Hunter && !named);
            foreach (var r in rooms)
            {
                bool enters = r.Here && !r.Panel.gameObject.activeSelf;
                On(r.Panel, r.Here);
                if (enters)
                    r.Open();
            }
            shownLives = shownChain = shownStage = -1;
            shownCharge = -1;
            shownKeys = null;
            shownGate = null;
            shownSide = null;
            // only what he carries
            for (int i = 0; i < cards.Length; i++)
                On(cards[i].Group, session.Save.Carries((ComboKind)i));
            On(switches, waiting || session.Page == Page.Menu && !named);
            bool bare = session.Page == Page.Menu;
            musicSwitch.Stand(46, bare);
            soundSwitch.Stand(0, bare);
            ShowSwitches();
            if (session.Page == Page.Hunter)
                ShowHunter();
            foreach (var r in rooms)
                if (r.Here)
                    r.Show();
            if (session.Page == Page.Menu)
                ShowMenuPage();
            if (session.Page == Page.Playing)
            {
                PlaceMarks();
                NameKing();
                if (lastPage != Page.Playing)
                    blaze = 1;
            }
            lastPage = session.Page;
            if (waiting)
                ShowPausePage();
            if (session.Page == Page.End)
                ShowEndPage();
        }

        // ---------- Every frame ----------
        public void Show(float dt)
        {
            Listen();
            bool running = session.Page == Page.Playing,
                playing = running && !session.Paused;
            beat += dt;
            float going = room.Going;
            blaze = Mathf.Max(0, blaze - dt / 0.6f);
            var light = session.Run != null ? GateRoom.ColorOf(session.Run.Tier) : room.Light;
            var glow = Color.Lerp(light, Color.white, 0.45f);
            glow.a = Mathf.Max(Mathf.InverseLerp(0.75f, 1, going), blaze * blaze);
            through.color = glow;
            On(through, glow.a > 0);
            foreach (var piece in lit)
                piece.Light = light;
            crownGroup.alpha = switchGroup.alpha = 1 - Mathf.Clamp01(going * 3);
            if (going > 0)
                menuGroup.alpha = crownGroup.alpha;
            menuGroup.interactable = going <= 0;
            On(play, running);
            On(stopper, playing);
            On(shade, running);
            bool last = running && session.Run.Active && session.Run.Health.Lives == 1;
            flash.color = Ui.Hex(0xf0463a, Mathf.Max((float)session.RedFlash * 0.9f, last ? 0.24f + 0.06f * Mathf.Sin(beat * 5) : 0));
            hint.Show(playing ? session.Hint?.Words : null, 20, Points - 40, dt);
            call.Show(playing ? session.Call : null, session.CallBig ? 32 : 24, Points - 32, dt);
            ready.Show(session.Paused && session.CountDown > 0 ? session.CountDown.ToString() : null, 96, 200, dt);
            var c = playing ? session.Combo : null;
            On(combos, c != null);
            if (c != null)
                ShowCombo(c);
            else
                shownKeys = null;
            var gate = playing ? session.NextGate() : null;
            On(choices, gate != null);
            if (gate != null)
                ShowChoices(gate);
            if (!running)
                return;

            var r = session.Run;
            var f = r.Fight;
            var king = f?.Boss;
            if (r.Health.Lives != shownLives || r.Health.Max != shownMax)
                ShowLives(r.Health.Lives, r.Health.Max);
            PopLives(dt);
            if (r.Tally.Charge != shownCharge || (f != null) != shownFight)
            {
                shownCharge = r.Tally.Charge;
                shownFight = f != null;
                firstStrike.text = session.FirstStrikeWords;
                firstStrike.color = r.Tally.Charge > 0 ? Ui.Ink : Ui.Soft;
                charge.Part = (float)(r.Tally.Charge / Tuning.FullCharge);
                charge.Bright = 1;
            }
            On(strike, f == null);
            On(runBars, king == null);
            On(bossBars, king != null);
            if (king != null)
                ShowKing(king, king.Stage + 1, dt);
            else
            {
                was = 1;
                far.Part = (float)(r.You.D / r.Course.End);
                foreach (var m in marks)
                    m.Stone.color =
                        r.You.D > m.At - 0.5 ? Ui.Blade
                        : m.At >= r.Course.End ? Ui.Red
                        : Ui.Ink;
            }
            bool chained = r.Tally.Chain > 0 && f == null;
            On(chain, chained);
            if (!chained)
                return;
            if (r.Tally.Chain != shownChain)
            {
                if (r.Tally.Chain > shownChain && shownChain >= 0)
                    grew = 1;
                shownChain = r.Tally.Chain;
                count.text = r.Tally.Chain.ToString();
                chainWord.Put(count.preferredWidth + 12, 26, 80, 27);
            }
            grew = Mathf.Max(0, grew - dt * 6);
            count.transform.localScale = Vector3.one * (1 + grew * 0.22f);
            float left = (float)(r.Tally.ChainLeft / r.Tally.ChainTime);
            hold.Part = left;
            hold.Light = left < 0.3f ? Ui.Red : Ui.Blade;
        }
    }
}
