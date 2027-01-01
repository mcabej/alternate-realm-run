using System;
using System.Collections.Generic;
using System.Linq;
using static RealmRun.Tuning;

namespace RealmRun
{
    public enum Page
    {
        Menu,
        Playing,
        End,
        Hunter,
        Room,
    }

    /// <summary>The few combat moments that earn a physical tap. Ordered by priority so a stronger moment wins if two land in one frame; keep in step with Web.jslib.</summary>
    public enum Feel
    {
        Parry,
        Clash,
        PerfectParry,
        Break,
        Hurt,
        Boss,
    }

    /// <summary>
    /// Everything between the player and the rules: which screen is up, the slow motion, the hints and the words. Tell it about
    /// fingers and keys, call Frame once a frame, then show its state. Session.Touch.cs has the fingers and Session.Words.cs the words.
    /// </summary>
    public sealed partial class Session
    {
        public readonly SaveData Save;
        public readonly Look Look;
        public readonly Controls Controls;

        // nothing while the menu is up
        public Run Run { get; private set; }
        public Page Page { get; private set; }

        // the hall that rolls by behind the menu
        public Run Demo { get; private set; }

        // 1 just after a hit, fading to 0
        public double RedFlash { get; private set; }
        public event Action Saved,
            PageChanged;
        public event Action<Feel> Buzz;
        public event Action<GameEvent> Happened;

        /// <summary>Every gate leads here instead of to its own realm.</summary>
        public Realm OnlyRealm;

        readonly Func<uint> newSeed;
        double wait,
            slow,
            pace = 1;

        /// <summary>How fast the rules run against the clock on the wall: less than 1 in slow motion.</summary>
        public double Pace => pace;

        public Session(SaveData save, Look look, Func<uint> newSeed, Func<long> clock = null)
        {
            Save = save;
            Look = look;
            this.newSeed = newSeed;
            this.clock = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Controls = new Controls(() => Playing ? Run : null, () => CountDown > 0);
            save.Repair();
            MakeRooms();
            ShowMenu();
        }

        /// <summary>Writes the save down. For a switch somebody has just flicked.</summary>
        public void Keep() => Saved?.Invoke();

        bool Playing => Run != null && Run.Active && !Paused;

        /// <summary>What to do about something new, or nothing.</summary>
        public Hint Hint => hints?.Now;
        Hints hints;
        public Combo Combo => Run?.Fight?.Combo;

        // ---------- Screens ----------
        void Begin(Run run)
        {
            Run = run;
            Room = null;
            felled.Clear();
            hints = new Hints(run, Save, Keep);
            callTime = slow = 0;
            Controls.LiftThumb();
            Paused = false;
            Look.Clear();
            Page = Page.Playing;
            PageChanged?.Invoke();
        }

        public void StartRun() => Begin(new Run(Save.Gate, Save.Weapon, newSeed(), Save.MakeHunter(), OnlyRealm));

        public void ShowMenu()
        {
            PassTime();
            Run = null;
            Room = null;
            Paused = false;
            locked = -1;
            Demo = new Run(0, Save.Weapon, 7);
            Demo.Course.Pits.Clear();
            Demo.Course.Decks.Clear();
            Demo.Course.Items.RemoveAll(i => !(i is Grunt) || i.Y >= 1.5 || Math.Abs(i.X) <= 1.5);
            Look.Clear();
            Page = Page.Menu;
            PageChanged?.Invoke();
        }

        public void PickGate(int gate)
        {
            locked = Save.Open(gate) ? -1 : gate;
            if (locked < 0)
            {
                Save.Gate = gate;
                Saved?.Invoke();
            }
            PageChanged?.Invoke();
        }

        /// <summary>One gate up or down the ranks. You can look at a closed one, but not run it.</summary>
        public void TurnGate(int way)
        {
            int to = Shown + way;
            if (to >= 0 && to < Gates.Length)
                PickGate(to);
        }

        /// <summary>The gate the menu stands in front of.</summary>
        public int Shown => locked >= 0 ? locked : Save.Gate;

        /// <summary>The realm behind it.</summary>
        public Realm Behind => OnlyRealm ?? Realms.Behind(Shown);
        public bool Shut => locked >= 0;

        // a gate you are looking at that is not open yet, or -1
        int locked = -1;
        public int Locked => locked;

        /// <summary>After a win: run a harder gate with the pot at stake.</summary>
        public void GoDeeper()
        {
            Run.GoDeeper();
            Begin(Run);
        }

        /// <summary>After a win: keep the pot and go home.</summary>
        public void Bank()
        {
            Save.wallet.Add(Goods.Coins, Run.Pot);
            Saved?.Invoke();
            ShowMenu();
        }

        void ShowEnd()
        {
            Learn();
            Page = Page.End;
            PageChanged?.Invoke();
        }

        /// <summary>A key goes down, as Controls.Key has them. On the menu the arrows turn the gates.</summary>
        public void Key(char key)
        {
            if (Page == Page.Menu && (key == 'l' || key == 'r'))
                TurnGate(key == 'l' ? -1 : 1);
            Controls.Key(key);
        }

        // ---------- Pausing ----------
        const double Count = 0.5; // seconds for each number
        public bool Paused { get; private set; }

        /// <summary>3, 2, 1 before a paused run carries on, so your thumb is ready. 0 while it stays paused.</summary>
        public int CountDown => (int)Math.Ceiling(resuming / Count);
        double resuming;

        public void Pause()
        {
            if (!Playing && resuming <= 0)
                return;
            Paused = true;
            resuming = 0;
            Controls.LetGo();
            PageChanged?.Invoke();
        }

        public void Resume()
        {
            if (Paused)
                resuming = 3 * Count;
        }

        // ---------- One frame ----------
        public void Frame(double dt)
        {
            if (Paused)
            {
                if (resuming <= 0 || (resuming -= dt) > 0)
                    return;
                Paused = false;
                PageChanged?.Invoke();
            }
            if (Run != null)
            {
                if (Playing)
                {
                    hints.Pass(dt);
                    pace = hints.Pace * (slow > 0 ? 0.25 : 1);
                    slow -= dt;
                    Tick(dt);
                    if (Combo != null || NextGate() != null)
                        hints.TakeDown();
                }
                else if (wait > 0 && (wait -= dt) <= 0)
                    ShowEnd();
            }
            else
            {
                Demo.Time += dt;
                Demo.You.D = 20 + Demo.Time * 3 % 260;
            }
            red = Math.Max(0, red - dt);
            RedFlash = red / 0.35;
            Look.Draw(Run ?? Demo, dt, Playing ? pace : 1);
        }

        // felled: in the fights of this gate
        double red;
        readonly List<Foe> felled = new List<Foe>();

        void Tick(double dt)
        {
            Controls.Hold(Run, dt);
            int n = Math.Max(1, (int)Math.Ceiling(dt * 60 - 0.01));
            for (int i = 0; i < n; i++)
                Run.Step(dt / n * pace);
            callTime -= dt;
            bool flurry = Run.Moment.Events.Any(e => e.Kind == EventKind.Flurry);
            Feel? felt = null;
            void Want(Feel f)
            {
                if (felt == null || f > felt.Value)
                    felt = f;
            }
            foreach (var e in Run.Moment.Events)
            {
                Look.Seen(Run, e);
                Announce(e, flurry);
                Happened?.Invoke(e);
                switch (e.Kind)
                {
                    case EventKind.Parry:
                        Want(e.Flag ? Feel.PerfectParry : Feel.Parry);
                        break;
                    case EventKind.Clash:
                        Want(Feel.Clash);
                        break;
                    case EventKind.Break:
                        Want(Feel.Break);
                        break;
                    case EventKind.Hurt:
                        Want(Feel.Hurt);
                        red = 0.35;
                        break;
                    case EventKind.Stage:
                        Want(Feel.Boss);
                        break;
                    case EventKind.Kill:
                        if (e.Foe == Run.Fight?.Boss)
                            Want(Feel.Boss);
                        felled.Add(e.Foe);
                        // the last one falls in slow motion
                        if (e.Foe == Run.Fight?.Boss)
                            slow = 0.9;
                        else if (Run.Fight != null && Run.Fight.Done != 0)
                            slow = 0.4;
                        break;
                    case EventKind.Lose:
                        wait = 0.45;
                        break;
                    case EventKind.Win:
                        wait = 1.2;
                        break;
                }
            }
            if (felt != null)
                Buzz?.Invoke(felt.Value);
            Run.Moment.Events.Clear();
        }

        /// <summary>The next pair of powers to choose between, once it is close enough to read.</summary>
        public PowerGate NextGate() =>
            Run == null || Run.Fight != null
                ? null
                : (PowerGate)
                    Run.Course.Items.Find(i => i is PowerGate && !i.Done && i.D - Run.You.D < Run.You.Speed * 2.6 && i.D > Run.You.D);

        public Power PowerOn(int side, PowerGate gate) =>
            ((PowerGate)Run.Course.Items.Find(i => i is PowerGate g && g.D == gate.D && g.Side == side)).Power;
    }
}
