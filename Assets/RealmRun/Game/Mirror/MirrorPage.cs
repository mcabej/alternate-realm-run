using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    /// <summary>Where you choose how you look. He stands free in the upper part of the screen, and everything to touch lies under him, within a thumb's reach.</summary>
    sealed class MirrorPage : HudPage
    {
        const float Share = 0.42f, // of the screen's height, at most
            Least = 272,
            Most = 330,
            Side = 18,
            Heading = 62;
        readonly Mirror mirror;
        readonly GateRoom gateRoom;
        readonly RectTransform controls,
            foot,
            tray,
            heading;
        readonly Text done;
        readonly TabRail rail;
        readonly Button undo;
        readonly Image undoSign;
        readonly Dictionary<Tab, SectionLine> lines = new Dictionary<Tab, SectionLine>();
        readonly Dictionary<Section, Drawer> drawers = new Dictionary<Section, Drawer>();
        readonly Dictionary<Tab, Section> last = new Dictionary<Tab, Section>();
        Tab tab;
        Section section;
        Looks seen;
        float room,
            line; // how high the words of a tab are, when they have the usual size

        public MirrorPage(Stage stage, Session session, GateRoom gateRoom)
            : base(stage, session, Ui.Group("Mirror", stage.Area).Fill())
        {
            mirror = session.Home.Mirror;
            this.gateRoom = gateRoom;
            Panel.gameObject.AddComponent<Rise>();
            var air = Ui.Block("Turn him", Panel, Ui.Clear).Fill();
            air.raycastTarget = true;
            var pad = air.gameObject.AddComponent<TurnPad>();
            pad.Held = gateRoom.Turning.Hold;
            pad.LetGo = gateRoom.Turning.LetGo;
            pad.Turned = gateRoom.Turning.Push;
            pad.Zoomed = gateRoom.Closer;

            controls = Ui.Group("Controls", Panel);
            controls.anchorMin = Vector2.zero;
            controls.anchorMax = new Vector2(1, 0);
            controls.pivot = new Vector2(0.5f, 0);
            var dark = Ui.Hex(0x0d1122, 0.94f);
            Ui.Block("Dark", controls, dark).Fill(0, 14, 0, -40).raycastTarget = true; // it goes on below, so the page can rise
            var fade = Ui.Picture("Fade", controls, dark, Skin.Fade).rectTransform;
            fade.anchorMin = new Vector2(0, 1);
            fade.anchorMax = Vector2.one;
            fade.pivot = new Vector2(0.5f, 0);
            fade.sizeDelta = new Vector2(0, 74);
            fade.anchoredPosition = new Vector2(0, -14);

            tray = Ui.Group("Tray", controls);
            rail = TabRail.Make(controls, n => Open(Tab.All[n]));
            foot = Ui.Group("Foot", controls);
            undo = Ui.Press("Undo", foot, "", false, 15, 54, mirror.Undo).Fill(0, 0, 282);
            undoSign = Ui.Picture("Sign", undo.transform, Ui.Ink, Glyphs.Undo.Sprite).Fill(14, 9, 14, 9);
            undoSign.preserveAspect = true;
            var leave = Ui.Press("Done", foot, "", true, 30, 54, Leave).Fill(81, 0, 81);
            done = leave.GetComponentInChildren<Text>();
            stage.Lit(leave);
            var surprise = Ui.Press("Surprise me", foot, "", false, 15, 54, mirror.Surprise).Fill(282);
            surprise.GetComponent<Forged>().Light = Ui.Gold;
            Ui.Picture("Sign", surprise.transform, Ui.Gold, Glyphs.Surprise.Sprite).Fill(14, 9, 14, 9).preserveAspect = true;

            heading = Ui.Group("Heading", Panel);
            Ui.Title("Title", heading, 34, Ui.White, TextAnchor.MiddleCenter, "Create your hero").Row(0, 42).Lift();
            Ui.Words("Words", heading, 15, Ui.Ink, false, TextAnchor.UpperCenter, "You can change all of it later").Row(42, 20).Lift();
        }

        void Leave()
        {
            mirror.Settle();
            Session.ShowMenu();
        }

        public override bool Here => In(mirror);

        // Later they are on the menu, but whoever comes here first has not been there
        public override SwitchPlace Switches => mirror.First ? SwitchPlace.Corners : SwitchPlace.Nowhere;

        public override void Back()
        {
            if (!mirror.First) // there is nothing yet to go back to
                Leave();
        }

        public override void Fit()
        {
            float under = Mathf.Max(12, Stage.Bottom + 4),
                usable = Mathf.Clamp(Stage.Tall * Share, Least, Most), // above the bar some phones have at the bottom
                all = usable + under - 12,
                small = Mathf.InverseLerp(Most, Least, usable), // a short screen gets lower buttons
                footHigh = Mathf.Lerp(54, 48, small),
                railHigh = Mathf.Lerp(52, 46, small);
            line = Mathf.Lerp(38, 34, small);
            controls.sizeDelta = new Vector2(0, all);
            void Place(RectTransform r, float from, float tall, float side)
            {
                r.anchorMin = Vector2.zero;
                r.anchorMax = new Vector2(1, 0);
                r.offsetMin = new Vector2(side, from);
                r.offsetMax = new Vector2(-side, from + tall);
            }
            Place(foot, under, footHigh, Side);
            Place(rail.Box, under + footHigh + 15, railHigh, Side);
            float from = under + footHigh + railHigh + 21;
            room = all - from;
            Place(tray, from, room, 0);
            foreach (var pair in lines)
                pair.Value.Box.Row(0, High(pair.Key));
            foreach (var pair in drawers)
                Lay(pair.Key, pair.Value);
            heading.Row(Stage.Top, Heading);
            Ui.On(heading, mirror.First);
            gateRoom.Free = new Vector2((all + 26) / Stage.Tall, 1 - (Stage.Top + 6 + (mirror.First ? Heading : 0)) / Stage.Tall);
            if (Here)
                Show();
        }

        // A tab with one word under it says nothing its sign does not say
        static bool Worded(Tab t) => t.Sections.Count > 1;

        float High(Tab t) => line + t.Letters - 21;

        void Lay(Section s, Drawer d)
        {
            float over = 0;
            foreach (var t in Tab.All)
                if (Worded(t) && t.Sections.Contains(s))
                    over = High(t) + 2;
            d.Box.Fill(0, over);
            d.Fit(room - over);
        }

        protected override void Enter()
        {
            last.Clear();
            done.text = mirror.First ? "Begin" : "Done";
            Fit();
            seen = mirror.Looks.Copy();
            Open(Tab.All[0]);
        }

        void Open(Tab to)
        {
            tab = to;
            for (int i = 0; i < Tab.All.Count; i++)
                if (Tab.All[i] == to)
                    rail.Pick(i);
            if (!lines.ContainsKey(to))
                (lines[to] = new SectionLine(mirror, to, tray, Choose)).Box.Row(0, High(to));
            foreach (var pair in lines)
                pair.Value.Box.gameObject.SetActive(pair.Key == to && Worded(to));
            Open(last.TryGetValue(to, out var s) && Fits(s) ? s : to.First(mirror.Looks));
        }

        void Choose(Section to)
        {
            to.Choose(mirror);
            Open(to);
        }

        // While you make your first hero, the word that burns also says whether that is a woman or a man
        bool Fits(Section s) => mirror.First ? s.About(mirror.Looks) : s.Wanted(mirror.Looks);

        void Open(Section to)
        {
            section = last[tab] = to;
            if (!drawers.ContainsKey(to))
                Lay(to, drawers[to] = to.Open(mirror, tray));
            foreach (var pair in drawers)
                pair.Value.Box.gameObject.SetActive(pair.Key == to);
            gateRoom.Present(to.View, to.Turn);
            lines[tab].Show(to, High(tab), true);
            drawers[to].Show(true);
        }

        protected override void Show()
        {
            if (section == null)
                return;
            if (!Fits(section))
                Open(tab.First(mirror.Looks));
            lines[tab].Show(section, High(tab), false);
            drawers[section].Show(false);
            undo.interactable = mirror.CanUndo;
            undoSign.color = mirror.CanUndo ? Ui.Ink : Ui.Hex(0x66739f);
            Changed();
        }

        // Light runs over him when he becomes somebody else, and a little of it for one new thing
        void Changed()
        {
            var now = mirror.Looks;
            int things = 0,
                colours = 0;
            foreach (var slot in Wardrobe.Slots)
                if (now[slot] != seen[slot])
                    things++;
            foreach (var dye in Dyes.All)
                if (now[dye] != seen[dye])
                    colours++;
            seen = now.Copy();
            if (things + colours > 0)
                gateRoom.Flash(
                    things > 1 || colours > 4 ? 1
                    : things > 0 ? 0.5f
                    : 0.22f
                );
        }
    }
}
