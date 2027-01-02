#if UNITY_EDITOR || REALMRUN_STAGING // only in the editor and in staging builds. The game people play has none of this in it
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RealmRun
{
    // Where the dev menu takes hold of the game. Without it these calls are not there at all
    public sealed partial class GameRoot
    {
        Dev dev;

        partial void Made() => dev = new Dev(session, room, hud, transform);

        partial void Fitted() => dev.Fit(area, safe);

        partial void Cover(Vector2 at, ref bool yes) => yes |= dev.Covers(at);

        partial void Return(ref bool done) => done |= dev.Close();

        partial void Before(ref double dt) => dev.Before(ref dt, ref held);

        partial void After() => dev.After();

        partial void Light(ref Run run)
        {
            if (dev.OldLight)
                run = null;
        }

        partial void Dress(Troupe troupe)
        {
            if (troupe.Hero == dev.Who)
                return;
            troupe.Hero = dev.Who;
            hud.Wear(dev.Who);
        }
    }

    /// <summary>
    /// Switches for whoever tests the game: go straight to a fight, never die, stop the time. It works from outside, on what the rules
    /// already show, so the rules are the same with it and without it. Nothing it sets is kept, except what it puts in the save.
    /// </summary>
    sealed partial class Dev
    {
        const float Points = 390;
        const int MostLives = 6;
        const double Frame = 1 / 60.0;
        const int Cushion = 2; // lives added for the length of a frame, so that nothing in it can be the last one

        readonly Session session;
        readonly GateRoom room;
        readonly Hud hud;
        readonly Canvas canvas;
        readonly RectTransform stage,
            panel,
            page,
            tag,
            strip;
        readonly CanvasGroup shown;
        readonly Text speed;
        readonly Forged tagFace;
        readonly ScrollRect scroll;
        readonly Transform list;
        readonly List<Action> rows = new List<Action>();

        bool open,
            undying,
            weak,
            quiet,
            frozen,
            bare,
            counting,
            sure;
        double pace = 1;
        int gate = -1,
            lives,
            kingStage,
            steps;
        Run last;
        bool cushioned;
        readonly HashSet<Foe> calmed = new HashSet<Foe>();

        /// <summary>The hall in the plain light it had before Night.cs.</summary>
        public bool OldLight { get; private set; }

        Run Run => session.Run;
        bool Playing => session.Page == Page.Playing && Run != null;
        SaveData Save => session.Save;
        bool Meddling => undying || weak || quiet || lives > 0 || pace != 1 || frozen || OldLight;

        public Dev(Session session, GateRoom room, Hud hud, Transform parent)
        {
            this.session = session;
            this.room = room;
            this.hud = hud;
            var root = new GameObject("Dev menu", typeof(Canvas), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
            stage = Ui.Group("Stage", root.transform);
            stage.anchorMin = stage.anchorMax = stage.pivot = Vector2.zero;

            // ---------- On the game: the way in, the time and the speed, each where nothing else ever is ----------
            var corner = Ui.Group("Corner", stage).Fill();
            shown = corner.gameObject.AddComponent<CanvasGroup>();
            tag = Spot("Dev", corner, "DEV", new Vector2(62, 46), 13, Open, out tagFace);
            tagFace.Light = Ui.Gold;
            strip = Ui.Group("Time", corner).Fill();
            var go = Spot(
                "Play",
                strip,
                "Play",
                new Vector2(92, 66),
                17,
                () =>
                {
                    frozen = false;
                    steps = 0;
                },
                out _
            );
            var step = Spot("Step", strip, "Step", new Vector2(92, 66), 17, null, out _);
            foreach (var r in new[] { go, step })
            {
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 0);
                r.anchoredPosition = new Vector2(r == go ? -6 : -98, 190);
            }
            step.gameObject.AddComponent<Held>().Act = () => steps++;
            speed = Ui.Words("Speed", corner, 12, Ui.Ink, true, TextAnchor.UpperRight).Lift();

            // ---------- The menu ----------
            panel = Ui.Block("Panel", stage, Ui.Hex(0x0b0e1c, 0.95f)).Fill().rectTransform;
            panel.GetComponent<Image>().raycastTarget = true;
            page = Ui.Group("Page", panel);
            Ui.Title("Title", page, 40, Ui.White, TextAnchor.MiddleLeft, "Dev menu").Row(0, 46, 18, 18);
            var close = (RectTransform)Ui.Press("Close", page, "Back to the game", true, 26, 58, () => Close()).transform;
            close.anchorMin = Vector2.zero;
            close.anchorMax = new Vector2(1, 0);
            close.pivot = new Vector2(0.5f, 0);
            close.offsetMin = new Vector2(18, 0);
            close.offsetMax = new Vector2(-18, 58);
            var window = Ui.Block("Window", page, Ui.Clear).Fill(0, 52, 0, 66);
            window.raycastTarget = true;
            window.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 18);
            var content = Ui.Group("List", window.transform);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            list = content;
            Ui.Stack(content, 18, 8, 24, 8);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = window.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            Fill();
            panel.gameObject.SetActive(false);
            Show();
        }

        // ---------- What is on it ----------
        // One line for each part, in the order they stand. Each has a file of its own
        void Fill()
        {
            GoToPart();
            WhoPart();
            YouPart();
            EnemiesPart();
            TimePart();
            LookPart();
            HapticsPart();
            SpeedPart();
            HavePart();
            AgainPart();
        }

        // ---------- Opening and closing ----------
        void Open()
        {
            if (bare)
            {
                bare = false;
                return;
            }
            // he is on his way through the gate
            if (room.Going > 0)
                return;
            open = true;
            sure = false;
            gate = Run != null ? Run.Tier : session.Choice.Shown;
            panel.gameObject.SetActive(true);
            scroll.verticalNormalizedPosition = 1;
            Show();
        }

        public bool Close()
        {
            if (!open)
                return false;
            open = false;
            panel.gameObject.SetActive(false);
            return true;
        }

        /// <summary>Whether a spot on the screen, in pixels, belongs to this and not to the game.</summary>
        public bool Covers(Vector2 at) =>
            open
            || Over(tag, at)
            || strip.gameObject.activeSelf && (Over((RectTransform)strip.GetChild(0), at) || Over((RectTransform)strip.GetChild(1), at));

        static bool Over(RectTransform r, Vector2 at) => RectTransformUtility.RectangleContainsScreenPoint(r, at, null);

        public void Fit(Rect area, Rect safe) // in pixels, the same way Hud does it
        {
            float k = area.width / Points;
            canvas.scaleFactor = k;
            stage.anchoredPosition = new Vector2(area.x / k, 0);
            stage.sizeDelta = new Vector2(Points, area.height / k);
            top = Mathf.Max(16, (area.height - safe.yMax) / k + 6);
            float bottom = safe.yMin / k;
            page.Fill(0, top, 0, Mathf.Max(18, bottom + 6));
            speed.Row(top + 128, 34, 0, 8);
        }

        // ---------- Every frame, before the game's own and after it ----------
        public void Before(ref double dt, ref bool held)
        {
            if (!Playing)
            {
                frozen = bare = false;
                steps = 0;
            }
            else if (Run != last)
                SetHunter();
            last = Run;
            bool stop = Playing && !session.Paused && (open || frozen);
            held = stop && (open || steps <= 0);
            if (Playing)
                dt = frozen && !held ? Frame : dt * pace;
            if (frozen && !held)
                steps--;
            // beside the pause button, but on the menu the name is there, and in the pause the switches
            tag.anchoredPosition =
                hud.CornerTaken ? new Vector2(-100, -top - 1)
                : session.Page == Page.Menu || session.Paused ? new Vector2(0, -top - 124)
                : new Vector2(-66, 8 - top);
            Count(stop);
            hud.Hidden = bare && !open && !session.Paused;
            shown.alpha = bare ? 0 : 1;
            tagFace.Bright = Meddling ? 1 : 0;
            bool stepping = frozen && !session.Paused;
            if (strip.gameObject.activeSelf != stepping)
                strip.gameObject.SetActive(stepping);
            if (held || !Playing || !Run.Active || session.Paused)
                return;

            // four points are a life
            if (undying)
            {
                cushioned = true;
                Run.Health.Lives += Cushion;
                Run.Gear.Hunter.Vitality += Cushion * 4;
            }
            if (kingStage > 0 && Run.Fight?.Boss != null)
            {
                ToStage(Run.Fight.Boss, kingStage);
                kingStage = 0;
            }
            if (weak && Run.Fight != null)
                Weaken(Run.Fight);
            if (quiet)
                Quieten();
        }

        public void After()
        {
            if (!cushioned)
                return;
            cushioned = false;
            last.Gear.Hunter.Vitality -= Cushion * 4;
            last.Health.Lives = Math.Max(1, last.Health.Lives - Cushion);
        }
    }
}
#endif
