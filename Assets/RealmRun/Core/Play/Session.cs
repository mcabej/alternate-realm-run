using System;
using System.Collections.Generic;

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

    /// <summary>
    /// Everything between the player and the rules: which screen is up, how you get from one to another, and what goes on in one frame of it.
    /// Tell it and its Controls what the player does, call Frame once a frame, then show its state.
    /// </summary>
    public sealed class Session
    {
        public readonly SaveData Save;
        public readonly Look Look;
        public readonly Controls Controls;
        public readonly GateChoice Choice;
        public readonly HunterSheet Sheet;
        public readonly Home Home;

        // nothing while the menu is up
        public Run Run { get; private set; }
        public Page Page { get; private set; }

        /// <summary>The room you are in, or nothing.</summary>
        public Room Room { get; private set; }

        /// <summary>What the last gate you finished left you with.</summary>
        public Gain Gain { get; private set; } = new Gain();

        /// <summary>How the run that is over ended, if you fell and the end screen is up.</summary>
        public Defeat Defeat => Page == Page.End ? defeat : null;
        Defeat defeat;

        /// <summary>How far you had ever got at this gate before this run, as Reach counts it, or 0.</summary>
        public int Furthest { get; private set; }

        /// <summary>False right after a run, as long as your thumb may still be fighting.</summary>
        public bool Listens => breather?.Over != false;

        // the hall that rolls by behind the menu
        public Run Demo { get; private set; }

        public event Action Saved,
            PageChanged;
        public event Action<Feel> Buzz;
        public event Action<GameEvent> Happened;

        /// <summary>Every gate leads here instead of to its own realm.</summary>
        public Realm OnlyRealm;

        // What goes with the run
        readonly Func<uint> newSeed;
        readonly List<Foe> felled = new List<Foe>(); // in the fights of this gate
        readonly Callouts callouts = new Callouts();
        readonly Impact impact = new Impact();
        readonly Timing timing = new Timing();
        Breather breather; // nothing without the trial
        Hints hints;

        public Session(SaveData save, Look look, Func<uint> newSeed, Func<long> clock = null)
        {
            Save = save;
            Look = look;
            this.newSeed = newSeed;
            Controls = new Controls(() => Playing ? Run : null, () => CountDown > 0);
            save.Repair();
            Choice = new GateChoice(save);
            Sheet = new HunterSheet(save, Changed);
            Home = new Home(
                save,
                Changed,
                clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
                new Random((int)newSeed()).NextDouble
            );
            ShowMenu();
        }

        /// <summary>Writes the save down. For a switch somebody has just flicked.</summary>
        public void Keep() => Saved?.Invoke();

        // Something was bought, chosen or moved: write it down and show it
        void Changed()
        {
            Keep();
            PageChanged?.Invoke();
        }

        bool Playing => Run != null && Run.Active && !Paused;

        // ---------- What to show of the run ----------
        /// <summary>What to do about something new, or nothing.</summary>
        public Hint Hint => hints?.Now;

        /// <summary>A word or two for what has just happened, or nothing.</summary>
        public string Call => callouts.Words;
        public bool CallBig => callouts.Big;
        public Combo Combo => Run?.Fight?.Combo;

        /// <summary>1 just after a hit, fading to 0.</summary>
        public double RedFlash => impact.RedFlash;

        /// <summary>The side it came from: -1 left, 1 right, 0 from ahead. Nothing: all round.</summary>
        public double? HurtFrom => Look.HurtFrom;

        /// <summary>How fast the rules run against the clock on the wall: less than 1 in slow motion.</summary>
        public double Pace { get; private set; } = 1;

        /// <summary>The next pair of powers to choose between, once it is close enough to read.</summary>
        public PowerGate NextGate() =>
            Run == null || Run.Fight != null
                ? null
                : (PowerGate)
                    Run.Course.Items.Find(i => i is PowerGate && !i.Done && i.D - Run.You.D < Run.You.Speed * 2.6 && i.D > Run.You.D);

        public Power PowerOn(int side, PowerGate gate) =>
            ((PowerGate)Run.Course.Items.Find(i => i is PowerGate g && g.D == gate.D && g.Side == side)).Power;

        // ---------- Screens ----------
        void Begin(Run run)
        {
            bool oneMoreGo = Trials.OneMoreGo.On;
            breather = oneMoreGo ? new Breather() : null;
            Furthest = oneMoreGo ? Save.Reached(run.Tier) : 0;
            Run = run;
            Room = null;
            felled.Clear();
            hints = new Hints(run, Save, Keep);
            callouts.Hush();
            impact.Begin();
            Controls.LiftThumb();
            Paused = false;
            Look.Clear();
            Page = Page.Playing;
            PageChanged?.Invoke();
        }

        public void StartRun() => Begin(new Run(Save.Gate, Save.Weapon, newSeed(), Save.MakeHunter(), OnlyRealm));

        /// <summary>The game is opened: you make your own hero if you have none, and otherwise you are at the menu.</summary>
        public void Arrive()
        {
            ShowMenu();
            if (Home.Mirror.First)
                Visit(Home.Mirror);
        }

        public void ShowMenu()
        {
            Home.PassTime();
            Run = null;
            Room = null;
            Paused = false;
            Choice.LookAway();
            Demo = new Run(0, Save.Weapon, 7);
            Demo.Course.Pits.Clear();
            Demo.Course.Decks.Clear();
            Demo.Course.Items.RemoveAll(i => !(i is Grunt) || i.Y >= 1.5 || Math.Abs(i.X) <= 1.5);
            Look.Clear();
            Page = Page.Menu;
            PageChanged?.Invoke();
        }

        /// <summary>The menu moves one gate up or down the ranks.</summary>
        public void TurnGate(int way)
        {
            if (!Choice.Turn(way))
                return;
            if (!Choice.Shut)
                Keep();
            PageChanged?.Invoke();
        }

        /// <summary>The realm behind the gate the menu stands in front of.</summary>
        public Realm Behind => OnlyRealm ?? Realms.Behind(Choice.Shown);

        public void ShowHunter()
        {
            Room = null;
            Page = Page.Hunter;
            PageChanged?.Invoke();
        }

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
            Keep();
            ShowMenu();
        }

        public void Visit(Room room)
        {
            Home.PassTime();
            Room = room;
            room.Enter();
            Page = Page.Room;
            PageChanged?.Invoke();
        }

        /// <summary>Somebody comes back to the game after leaving it open behind something else.</summary>
        public void Return()
        {
            if (Run == null && Home.PassTime())
                PageChanged?.Invoke();
        }

        void ShowEnd()
        {
            var report = new Report(Run, felled, !Save.Beaten(Run.Tier));
            Gain = Gain.PutIn(Save, report);
            Home.Hear(report);
            defeat = breather != null && Run.Mode == Mode.Lose ? new Defeat(Run, Furthest, timing.TooEarly) : null;
            if (defeat != null)
            {
                Save.Reaches(Run.Tier, defeat.Far);
                if (Run.Fight != null)
                    Run.Fight.Attack = null; // he is done with you, and lowers his weapon
            }
            else if (breather?.Over == false)
                breather = new Breather(); // there is something to choose, so he who still fights gets the time to see it
            Keep();
            Page = Page.End;
            PageChanged?.Invoke();
        }

        /// <summary>A finger lands, as Controls.Press has it. After a fall it sends you back in, and the same finger steers at once.</summary>
        public void Press(int id, double x, double y, double ms)
        {
            GoAgain();
            Controls.Press(id, x, y, ms);
        }

        bool GoAgain()
        {
            breather?.Touch();
            if (Defeat == null || !Listens)
                return false;
            StartRun();
            return true;
        }

        /// <summary>A key goes down, as Controls.Key has them. On the menu the arrows turn the gates, and after a fall space runs again.</summary>
        public void Key(char key)
        {
            if (key == 'x' && GoAgain())
                return;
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
                    Pace = hints.Pace * impact.PaceOf(Run, dt);
                    Tick(dt);
                    if (Combo != null || NextGate() != null)
                        hints.TakeDown();
                }
                else
                {
                    breather?.Pass(dt);
                    if (impact.SinksIn(dt))
                        ShowEnd();
                }
            }
            else
            {
                Demo.Time += dt;
                Demo.You.D = 20 + Demo.Time * 3 % 260;
            }
            impact.Fade(dt);
            Look.Draw(Run ?? Demo, dt, Playing ? Pace : 1);
        }

        void Tick(double dt)
        {
            Controls.Hold(Run, dt);
            int n = Math.Max(1, (int)Math.Ceiling(dt * 60 - 0.01));
            for (int i = 0; i < n; i++)
                Run.Step(dt / n * Pace);
            callouts.Pass(dt);
            foreach (var e in Run.Moment.Events)
            {
                Look.Seen(Run, e);
                callouts.Hear(Run, e);
                timing.Hear(e);
                Happened?.Invoke(e);
                if (e.Kind == EventKind.Kill)
                    felled.Add(e.Foe);
            }
            if (impact.Land(Run) is Feel felt)
                Buzz?.Invoke(felt);
            Run.Moment.Events.Clear();
        }
    }
}
