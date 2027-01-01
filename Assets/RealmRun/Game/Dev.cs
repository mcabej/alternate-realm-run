#if UNITY_EDITOR || REALMRUN_STAGING // only in the editor and in staging builds. The game people play has none of this in it
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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
    sealed class Dev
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

        /// <summary>Who runs: the hero, or one of the line-up in Models/Cast.</summary>
        public string Who { get; private set; } = nameof(Role.Hero);
        static readonly string[] cast = { "Ivory", "Knight", "Giant", "Frost", "Ember", "Night" };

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
        void Fill()
        {
            Head("Go to");
            var gates = Row(50);
            for (int i = 0; i < Tuning.Gates.Length; i++)
            {
                int n = i;
                var c = Ui.Choice(
                    "Gate " + Tuning.Gates[i].Name,
                    gates,
                    Tuning.Gates[i].Name,
                    26,
                    GateRoom.ColorOf(i),
                    null,
                    () =>
                    {
                        gate = n;
                        Show();
                    }
                );
                rows.Add(() => c.Mark(n == gate));
            }
            var first = Row(50);
            Chip(first, "The start", () => Go(-1));
            Chip(first, "Fight 1", () => Go(0));
            Chip(first, "Fight 2", () => Go(1));
            var king = Row(50);
            Chip(king, "King", () => Go(2));
            Chip(king, "King stage 2", () => Go(2, 1));
            Chip(king, "King stage 3", () => Go(2, 2));

            Head("Who you are");
            var people = new List<string>(cast);
            people.Insert(0, nameof(Role.Hero));
            for (int i = 0; i < people.Count; i += 4)
            {
                var row = Row(46);
                for (int k = i; k < Math.Min(i + 4, people.Count); k++)
                {
                    string n = people[k],
                        model = k == 0 ? n : "Cast/" + n;
                    Chip(row, n, () => Who = model, () => Who == model);
                }
            }

            Head("You");
            Switch("Can’t die", "You still get hit, but the last life stays", () => undying, on => undying = on);
            Number(
                "Lives",
                () => lives == 0 ? "As usual" : lives.ToString(),
                by =>
                {
                    lives = Mathf.Clamp(lives + by, 0, MostLives);
                    SetHunter();
                }
            );

            Head("Enemies");
            Switch("Weak", "One hit breaks a guard, then one combo ends it", () => weak, on => weak = on);
            Switch(
                "Peaceful",
                "Nobody strikes. Traps and shields still hurt",
                () => quiet,
                on =>
                {
                    quiet = on;
                    if (!on)
                        Rouse();
                }
            );

            Head("Time");
            var paces = Row(46);
            foreach (var (name, k) in new[] { ("Normal", 1.0), ("1/2", 0.5), ("1/4", 0.25), ("1/10", 0.1) })
            {
                double to = k;
                Chip(paces, name, () => pace = to, () => pace == to);
            }
            Chip(
                Row(46),
                "Freeze, then step frame by frame",
                () =>
                {
                    if (!Playing)
                        return;
                    frozen = true;
                    steps = 0;
                    Close();
                },
                () => frozen,
                () => Playing
            );

            Head("Look");
            var light = Row(46);
            Chip(light, "New light", () => OldLight = false, () => !OldLight);
            Chip(light, "Old light", () => OldLight = true, () => OldLight);
            Chip(
                Row(46),
                "Hide everything on the screen",
                () =>
                {
                    if (!Playing)
                        return;
                    bare = true;
                    Close();
                },
                () => bare,
                () => Playing
            );
            Ui.Words("How back", list, 14, Ui.Soft, text: "For clean pictures, in a run. Tap the spot where DEV was to get it all back.");

            Head("Haptics");
            var buzz1 = Row(46);
            Chip(buzz1, "Parry", () => Haptics.Play(Feel.Parry));
            Chip(buzz1, "Perfect", () => Haptics.Play(Feel.PerfectParry));
            Chip(buzz1, "Clash", () => Haptics.Play(Feel.Clash));
            var buzz2 = Row(46);
            Chip(buzz2, "Break", () => Haptics.Play(Feel.Break));
            Chip(buzz2, "Hurt", () => Haptics.Play(Feel.Hurt));
            Chip(buzz2, "Boss", () => Haptics.Play(Feel.Boss));
            var felt = Ui.Words("Felt", list, 14, Ui.Soft);
            rows.Add(() => felt.text = Haptics.Status());

            Head("Speed");
            Switch("Show it while you play", "Frames a second, and the slowest one", () => counting, on => counting = on);
            var found = Ui.Words("Found", list, 15, Ui.Ink);
            rows.Add(() => found.text = Found());
            Chip(Row(46), "Measure again", () => Array.Clear(places, 0, places.Length));

            Head("What you have");
            Number("Level", () => Save.Level.ToString(), by => SetLevel(Save.Level + by));
            foreach (Stat s in Enum.GetValues(typeof(Stat)))
            {
                var stat = s;
                Number(stat.ToString(), () => $"{Save.Of(stat)} of {Hunter.MostPoints}", by => SetStat(stat, Save.Of(stat) + by));
            }
            var coins = Ui.Words("Coins", list, 16, Ui.Gold, true);
            rows.Add(() => coins.text = $"{Save.Coins:N0} coins");
            var money = Row(46);
            Chip(money, "+1,000", () => Coins(1000));
            Chip(money, "+10,000", () => Coins(10000));
            Chip(money, "None", () => Coins(-Save.Coins));
            Chip(Row(46), "Own every weapon and combo", OwnAll, OwnsAll);
            Chip(Row(46), "Open every gate", OpenAll, () => Save.Open(Tuning.Gates.Length - 1));

            Head("Start over");
            Chip(Row(46), "Show the hints again", () => Save.known.Clear(), () => Save.known.Count == 0);
            var wipe = Chip(
                Row(46),
                "",
                () =>
                {
                    if (sure)
                        Wipe();
                    else
                        sure = true;
                }
            );
            rows.Add(() => wipe.text = sure ? "Tap again to lose it all" : "Be a brand new player");
            Ui.Words("Apart", list, 14, Ui.Soft, text: "This copy has a save of its own. Your real progress is not touched.");
        }

        void Head(string text)
        {
            var t = Ui.Title("Head", list, 26, Ui.White, TextAnchor.LowerLeft, text);
            Ui.Tall(t, 46);
        }

        RectTransform Row(float height)
        {
            var r = Ui.Group("Row", list);
            Ui.Columns(r, 6);
            Ui.Tall(r, height);
            return r;
        }

        // lit: whether it is how things are now. can: whether it does anything now
        Text Chip(Transform row, string text, Action act, Func<bool> lit = null, Func<bool> can = null)
        {
            var b = Ui.Press(text, row, text, false, 16, 46, () => Do(act));
            var face = b.GetComponent<Forged>();
            var words = b.GetComponentInChildren<Text>();
            rows.Add(() =>
            {
                bool on = lit != null && lit();
                face.Bright = on ? 1 : 0;
                face.color = on ? Ui.Lit : Ui.Stone;
                words.color = can != null && !can() ? Ui.Hex(0x66739f) : Ui.Ink;
            });
            return words;
        }

        void Switch(string name, string what, Func<bool> get, Action<bool> set)
        {
            var face = Ui.Plate(name, list, Ui.Stone);
            Ui.Tall(face, 60);
            Ui.Words("Name", face.transform, 17, Ui.Ink, true, text: name).Row(10, 22, 14, 62);
            Ui.Words("What", face.transform, 13, Ui.Soft, text: what).Row(33, 18, 14, 50);
            var state = Ui.Words("State", face.transform, 17, Ui.Ink, true, TextAnchor.MiddleRight).Fill(0, 0, 14);
            Ui.Pressable(face, () => Do(() => set(!get())));
            rows.Add(() =>
            {
                bool on = get();
                face.Bright = on ? 1 : 0;
                face.color = on ? Ui.Lit : Ui.Stone;
                state.text = on ? "On" : "Off";
                state.color = on ? Ui.Gold : Ui.Soft;
            });
        }

        void Number(string name, Func<string> get, Action<int> add) // tap to change it by one, hold to go on
        {
            var face = Ui.Plate(name, list, Ui.Stone);
            Ui.Tall(face, 52);
            Ui.Words("Name", face.transform, 17, Ui.Ink, true, TextAnchor.MiddleLeft, name).Fill(14);
            var value = Ui.Words("Value", face.transform, 17, Ui.Gold, true, TextAnchor.MiddleCenter);
            var v = value.rectTransform;
            v.anchorMin = v.anchorMax = v.pivot = new Vector2(1, 0.5f);
            v.sizeDelta = new Vector2(96, 30);
            v.anchoredPosition = new Vector2(-60, 0);
            rows.Add(() => value.text = get());
            for (int i = 0; i < 2; i++)
            {
                int by = i * 2 - 1;
                var b = Ui.Plate(by < 0 ? "Less" : "More", face.transform, Ui.Lit);
                b.raycastTarget = true;
                b.gameObject.AddComponent<Squeeze>();
                var r = b.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 0.5f);
                r.sizeDelta = new Vector2(50, 42);
                r.anchoredPosition = new Vector2(by < 0 ? -158 : -6, 0);
                Ui.Words("Sign", b.transform, 26, Ui.Ink, true, TextAnchor.MiddleCenter, by < 0 ? "−" : "+").Fill();
                b.gameObject.AddComponent<Held>().Act = () => Do(() => add(by));
            }
        }

        // A small button on the game itself, with room round it for a thumb
        RectTransform Spot(string name, Transform parent, string text, Vector2 size, int letters, Action act, out Forged face)
        {
            var spot = Ui.Block(name, parent, Ui.Clear);
            spot.raycastTarget = true;
            var r = spot.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one;
            r.sizeDelta = size;
            face = Ui.Plate("Face", r, Ui.Hex(0x1e2542, 0.7f)).Fill(5, 8, 5, 8);
            Ui.Words("Text", face.transform, letters, Ui.Ink, true, TextAnchor.MiddleCenter, text).Fill();
            spot.gameObject.AddComponent<Squeeze>();
            if (act == null)
                return r;
            var b = spot.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => act());
            return r;
        }

        void Do(Action act)
        {
            bool was = sure;
            act();
            if (was)
                sure = false;
            session.Keep();
            hud.ShowPage();
            Show();
        }

        void Show()
        {
            foreach (var row in rows)
                row();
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
            gate = Run != null ? Run.Tier : session.Shown;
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
            tag.anchoredPosition = session.Page == Page.Menu || session.Paused ? new Vector2(0, -top - 124) : new Vector2(-66, 8 - top); // beside the pause button, but on the menu the name is there, and in the pause the switches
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
                Run.Lives += Cushion;
                Run.Hunter.Vitality += Cushion * 4;
            }
            if (kingStage > 0 && Run.Fight != null && Run.Fight.Boss)
            {
                ToStage(Run.Fight, kingStage);
                kingStage = 0;
            }
            if (weak && Run.Fight != null)
                Weaken(Run.Fight);
            if (quiet)
                Quieten();
        }

        public void After()
        {
            Tuning.Lively = true;
            if (!cushioned)
                return;
            cushioned = false;
            last.Hunter.Vitality -= Cushion * 4;
            last.Lives = Math.Max(1, last.Lives - Cushion);
        }

        // ---------- Going somewhere ----------
        // stop: 0 and 1 for the fights on the way, 2 for the king, less for the start
        void Go(int stop, int stage = 0)
        {
            Save.Gate = gate;
            session.StartRun();
            kingStage = stage;
            frozen = bare = false;
            Close();
            if (stop < 0)
                return;
            var at = Run.Items.FindAll(i => i.Kind == ItemKind.Arena)[stop];
            Run.D = at.D - 12;
            // there is nothing in the last stretch before a fight
            foreach (var i in Run.Items)
                if (i.D < at.D)
                    i.Done = true;
        }

        void ToStage(Fight f, int stage)
        {
            var king = f.Foes.Find(e => e.Kind == FoeKind.King);
            if (king == null)
                return;
            f.Stage = stage;
            king.Hp = king.MaxHp * (3 - stage) / 3;
            Run.Events.Add(new GameEvent { Kind = EventKind.Stage, Number = stage });
        }

        // ---------- You ----------
        void SetLevel(int level)
        {
            Save.xp = Growth.XpFor(Mathf.Clamp(level, 1, Growth.MostLevel));
            if (Save.Points < 0)
                Save.strength = Save.vitality = Save.senses = 0;
            SetHunter();
        }

        void SetStat(Stat s, int to) // raises the level if there are not enough points
        {
            to = Mathf.Clamp(to, 0, Hunter.MostPoints);
            if (s == Stat.Strength)
                Save.strength = to;
            else if (s == Stat.Vitality)
                Save.vitality = to;
            else
                Save.senses = to;
            if (Save.Points < 0)
                Save.xp = Growth.XpFor(1 + Save.strength + Save.vitality + Save.senses);
            SetHunter();
        }

        void SetHunter() // the one in the run as well
        {
            if (Run == null)
                return;
            var from = Save.MakeHunter();
            var h = Run.Hunter;
            h.Strength = from.Strength;
            h.Vitality = from.Vitality;
            h.Senses = from.Senses;
            h.Moves = from.Moves;
            if (!Run.Active)
                return;
            if (lives > 0)
            {
                h.Vitality = Math.Max(h.Vitality, (lives - Run.Gate.Lives + (Run.Has(Power.Greed) ? 1 : 0)) * 4);
                Run.Lives = lives;
            }
            else
                Run.Lives = Math.Min(Run.Lives, Run.MaxLives);
        }

        void Coins(int more) => Save.wallet.Set(Goods.Coins, (int)Math.Min(9999999L, (long)Save.Coins + more));

        bool OwnsAll()
        {
            foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
                if (!Save.Owns(w))
                    return false;
            foreach (ComboKind k in Enum.GetValues(typeof(ComboKind)))
                if (!Save.Owns(k))
                    return false;
            return true;
        }

        void OwnAll()
        {
            foreach (Weapon w in Enum.GetValues(typeof(Weapon)))
                if (!Save.Owns(w))
                    Save.weapons.Add(Names<Weapon>.Of(w));
            foreach (ComboKind k in Enum.GetValues(typeof(ComboKind)))
            {
                var name = Names<ComboKind>.Of(k);
                if (!Save.Owns(k))
                    Save.moves.Add(name);
                if (!Save.Carries(k) && Save.carried.Count < Hunter.MostMoves)
                    Save.carried.Add(name);
            }
            SetHunter();
        }

        // the least a king pays
        void OpenAll()
        {
            for (int i = 0; i < Tuning.Gates.Length - 1; i++)
                Save.Pays(i, Tuning.Gates[i].Worth / 5);
        }

        void Wipe()
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new SaveData()), Save);
            Save.Repair();
            undying = weak = quiet = OldLight = false;
            Who = nameof(Role.Hero);
            Rouse();
            lives = 0;
            pace = 1;
            Close();
            session.ShowMenu();
        }

        // ---------- Enemies ----------
        static void Weaken(Fight f)
        {
            foreach (var e in f.Alive)
            {
                double floor = e.Kind == FoeKind.King && f.Stage < 2 ? e.MaxHp * (2 - f.Stage) / 3 + 0.5 : 1;
                e.Hp = Math.Min(e.Hp, floor);
                e.Guard = Math.Min(e.Guard, 0.01);
            }
        }

        void Quieten()
        {
            Tuning.Lively = false; // the crowd only stands there. After() wakes it, so the next hall is still built with a crowd in it
            for (int n = Run.First; n < Run.Items.Count; n++)
            {
                var i = Run.Items[n];
                if (i.D - Run.D > 60)
                    break;
                // he aims and aims
                if (i.Kind == ItemKind.Lancer)
                {
                    if (i.Charge > 0)
                    {
                        i.Charge = 1;
                        i.Aimed = -1;
                    }
                    continue;
                }
                if (i.Kind != ItemKind.Enemy)
                    continue;
                if (i.Beaten > 0)
                    i.Done = true;
                i.Mood = Mood.None;
                i.Coming = false;
            }
            var f = Run.Fight;
            if (f == null)
                return;
            f.Attack = null;
            f.Far = false;
            f.Wait = Math.Max(f.Wait, 1);
            // or hits on his guard would provoke him
            foreach (var e in f.Alive)
            {
                e.Heat = 0;
                e.Patience = 99;
                calmed.Add(e);
            }
        }

        void Rouse()
        {
            foreach (var e in calmed)
                e.Patience = e.Kind >= FoeKind.Brute ? 3 : 5;
            calmed.Clear();
        }

        // ---------- How fast it runs ----------
        struct Place
        {
            public int Frames,
                Slow;
            public float Time,
                Worst;
        }

        static readonly string[] names = { "On the run", "Fights", "The king" };
        readonly Place[] places = new Place[3];
        bool counted;
        int recent;
        float since,
            slowest,
            top;

        void Count(bool stopped)
        {
            float took = Time.unscaledDeltaTime;
            bool on = Playing && !stopped && !session.Paused && Run.Active,
                whole = on && counted && took < 0.5f;
            counted = on; // a longer one is the browser being away
            if (whole)
            {
                ref var p = ref places[
                    Run.Fight == null ? 0
                    : Run.Fight.Boss ? 2
                    : 1
                ];
                p.Frames++;
                p.Time += took;
                p.Worst = Mathf.Max(p.Worst, took);
                if (took > 1 / 40f)
                    p.Slow++;
            }
            bool seen = counting && Playing && !session.Paused;
            if (speed.enabled != seen)
                speed.enabled = seen;
            recent++;
            since += took;
            slowest = Mathf.Max(slowest, took);
            if (since < 0.5f)
                return;
            if (seen)
                speed.text = $"{recent / since:0} fps\n{slowest * 1000:0} ms";
            recent = 0;
            since = slowest = 0;
        }

        string Found()
        {
            string s = "";
            for (int i = 0; i < places.Length; i++)
            {
                var p = places[i];
                s +=
                    (i > 0 ? "\n" : "")
                    + names[i]
                    + ": "
                    + (
                        p.Frames < 30
                            ? "not played yet"
                            : $"{p.Frames / p.Time:0} fps, slowest {p.Worst * 1000:0} ms, {100f * p.Slow / p.Frames:0.#}% slow"
                    );
            }
            return s;
        }

        /// <summary>Does its work once for a tap, and again and again while a finger stays on it. A finger that scrolls does nothing.</summary>
        sealed class Held : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
        {
            public Action Act;
            PointerEventData finger;
            float next;
            bool went;

            public void OnPointerDown(PointerEventData e)
            {
                finger = e;
                next = Time.unscaledTime + 0.4f;
                went = false;
            }

            public void OnPointerUp(PointerEventData e) => finger = null;

            public void OnPointerClick(PointerEventData e)
            {
                if (!went)
                {
                    Ui.Tapped?.Invoke();
                    Act();
                }
            }

            void OnDisable() => finger = null;

            void Update()
            {
                if (finger == null || Time.unscaledTime < next)
                    return;
                if (finger.dragging)
                {
                    finger = null;
                    return;
                }
                went = true;
                next = Time.unscaledTime + 0.1f;
                Act();
            }
        }
    }
}
#endif
