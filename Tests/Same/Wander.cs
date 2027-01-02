using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using RealmRun;

/// <summary>
/// Somebody with busy thumbs who wanders over every screen: turns the gates, buys, packs, spends points and takes them back, runs, pauses in
/// the middle of anything, leaves, falls, wins, banks and goes deeper. Everything goes in through the session, as fingers and keys do.
/// </summary>
sealed class Wander
{
    const int frames = 7000;
    static readonly JsonSerializerOptions all = new JsonSerializerOptions { IncludeFields = true };

    readonly uint seed;
    readonly Random dice;
    readonly SaveData save;
    readonly Session session;
    readonly Ears ears;
    readonly GateTest.Fighter fighter;
    long now = 5000;
    double clock,
        thumbX = 195,
        thumbY = 600;
    bool thumb,
        skilled;
    ulong happened;

    Wander(uint seed)
    {
        this.seed = seed;
        dice = new Random((int)seed);
        save = new SaveData { xp = Growth.XpFor(1 + (int)seed * 2), seen = seed % 2 == 0 ? 0 : 100 };
        save.wallet.Add(Goods.Coins, 800 * (int)seed);
        for (int i = 0; i < seed % 7; i++)
            save.Pays(i, 1);
        uint next = seed * 7919;
        var cosmetic = new Random((int)seed);
        session = new Session(save, new Look(cosmetic.NextDouble), () => next += 101, () => now) { Controls = { Width = 390 } };
        ears = new Ears(session, (int)seed);
        fighter = new GateTest.Fighter(
            new GateTest.Player
            {
                Name = "good",
                Slow = 0.08,
                Off = 0.03,
                Wrong = 0.05,
            },
            (int)seed
        );
        session.Happened += e => happened = SameTest.Mix(SameTest.Mix(happened, (ulong)e.Kind), session.Call);
        session.Saved += () => happened = SameTest.Mix(SameTest.Mix(happened, 101), save.Coins);
        session.PageChanged += () => happened = SameTest.Mix(SameTest.Mix(happened, 102), (ulong)session.Page);
        session.Buzz += f => happened = SameTest.Mix(SameTest.Mix(happened, 103), (ulong)f);
    }

    public static List<string> Play(uint seed, Dictionary<string, int> seen) => new Wander(seed).Play(seen);

    List<string> Play(Dictionary<string, int> seen)
    {
        var lines = new List<string>();
        void Count(string what) => seen[what] = seen.GetValueOrDefault(what) + 1;
        string hint = null;
        session.PageChanged += () =>
            Count(
                "Page"
                    + session.Page
                    + (
                        session.Paused ? "Paused"
                        : session.Page == Page.End ? session.Run.Mode.ToString() + session.Run.Depth
                        : ""
                    )
            );
        while (lines.Count < frames)
        {
            Do();
            double dt = Chance(0.02) ? 0.05 : 1 / 60.0;
            session.Frame(dt);
            clock += dt;
            ears.Frame(dt, 0, clock, s => true);
            if (session.Hint?.Words != hint && session.Hint != null)
                Count("Hint " + session.Hint.Words);
            hint = session.Hint?.Words;
            lines.Add(
                $"wanderer {seed} {lines.Count} {SameTest.Mix(SameTest.Rules(session), happened):x} {SameTest.Picture(session.Look):x} {SameTest.Sound(ears):x} {Screen():x} {SameTest.Mix(6, JsonSerializer.Serialize(save, all)):x}"
            );
        }
        return lines;
    }

    bool Chance(double chance) => dice.NextDouble() < chance;

    T Any<T>()
        where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        return values[dice.Next(values.Length)];
    }

    // ---------- What they do ----------
    void Do()
    {
        if (Chance(0.01))
            now += dice.Next(-50, 200);
        if (Chance(0.01))
            session.Return();
        switch (session.Page)
        {
            case Page.Menu:
                AtMenu();
                break;
            case Page.Hunter:
                AtHunter();
                break;
            case Page.Room:
                InForge();
                break;
            case Page.End:
                AtEnd();
                break;
            case Page.Playing when session.Paused:
                InPause();
                break;
            default:
                OnTheRun();
                break;
        }
    }

    void AtMenu()
    {
        Thumbs(0.05);
        if (Chance(0.03))
            session.Key("lrudx"[dice.Next(5)]);
        if (Chance(0.1))
            session.TurnGate(dice.Next(2) * 2 - 1);
        if (Chance(0.01))
            session.Pause();
        if (Chance(0.02))
            session.ShowHunter();
        else if (Chance(0.02))
            session.Visit(session.Home.Forge);
        else if (Chance(0.08))
            Start();
    }

    void Start()
    {
        if (Chance(0.6)) // so that hints are given again
            save.known.Clear();
        skilled = Chance(0.7);
        session.OnlyRealm = Chance(0.3) ? Realms.All[dice.Next(Realms.All.Count)] : null;
        session.StartRun();
        Skip();
    }

    // Most of the way is the same, so they start a little before one of the fights, or right in front of a gap
    void Skip()
    {
        var run = session.Run;
        var arenas = run.Course.Items.OfType<Arena>().ToList();
        if (run.Depth > 1)
            run.You.D = arenas.Last().D - 40;
        else if (Chance(0.7))
            run.You.D = arenas[dice.Next(arenas.Count)].D - 20 - 100 * dice.NextDouble();
        else if (run.Course.Pits.Count > 0)
            run.You.D = run.Course.Pits[dice.Next(run.Course.Pits.Count)].D - 10 - 20 * dice.NextDouble();
    }

    void AtHunter()
    {
        if (Chance(0.1))
            session.Sheet.Raise(Any<Stat>());
        if (Chance(0.01))
            session.Sheet.TakeBack();
        if (Chance(0.05))
            session.ShowMenu();
    }

    void InForge()
    {
        if (Chance(0.05))
            session.Home.Forge.Tap(Any<Weapon>());
        if (Chance(0.1))
            session.Home.Forge.Tap(Any<ComboKind>());
        if (Chance(0.05))
            session.ShowMenu();
    }

    void AtEnd()
    {
        Thumbs(0.1);
        if (!Chance(0.05))
            return;
        bool won = session.Run.Mode == Mode.Win;
        if (won && Chance(0.7))
        {
            skilled = Chance(0.5);
            session.GoDeeper();
            Skip();
        }
        else if (won)
            session.Bank();
        else if (Chance(0.5))
            Start();
        else
        {
            session.ShowMenu();
            session.ShowHunter();
        }
    }

    void InPause()
    {
        Thumbs(0.2);
        if (Chance(0.05))
            session.Key("lrudx"[dice.Next(5)]);
        if (Chance(0.003))
            session.Pause();
        if (Chance(session.CountDown == 0 ? 0.05 : 0.002)) // again and again, and it never gets to 0
            session.Resume();
        if (Chance(0.003))
            session.ShowMenu();
    }

    void OnTheRun()
    {
        var run = session.Run;
        bool fights = (skilled || Chance(0.5)) && run.Active && run.Fight != null;
        if (fights)
            fighter.Play(run, clock);
        if (run.Active && run.Health.Lives < 2 && Chance(skilled ? 1 : 0.002))
            run.Health.Lives = run.Health.Max;
        if (Chance(fights ? 0.0004 : 0.001))
            session.Pause();
        if (fights && run.Fight.Done > 0 && Chance(0.003)) // gone while it is still in slow motion
        {
            session.Pause();
            session.ShowMenu();
            return;
        }
        if (fights && run.Fight.Boss is Foe king)
        {
            if (Chance(0.05)) // or there would be no time left to see what comes after
            {
                king.Hp = Math.Min(king.Hp, king.Floor + 1);
                king.Guard = Math.Min(king.Guard, 1);
            }
            return;
        }
        Thumbs(fights ? 0.01 : 0.15);
        if (Chance(0.01))
            session.Key("lrudx"[dice.Next(5)]);
        if (Chance(0.01))
            session.Controls.HoldLeft = !session.Controls.HoldLeft;
        if (Chance(0.01))
            session.Controls.HoldRight = !session.Controls.HoldRight;
    }

    // One thumb that steers and flicks, and now and then another that only taps. busy: how often it starts something new
    void Thumbs(double busy)
    {
        double ms = clock * 1000;
        if (!thumb && Chance(busy))
        {
            thumb = true;
            thumbX = dice.NextDouble() * 390;
            thumbY = 300 + dice.NextDouble() * 300;
            session.Controls.Press(1, thumbX, thumbY, ms);
        }
        if (!thumb)
            return;
        bool flicks = Chance(0.3);
        thumbX += (dice.NextDouble() - 0.5) * (flicks ? 60 : 16);
        thumbY += (dice.NextDouble() - 0.5) * (flicks ? 90 : 6);
        session.Controls.Drag(1, thumbX, thumbY, ms);
        if (Chance(0.05))
            session.Controls.Press(2, 100, 500, ms);
        session.Controls.Drag(2, 120, 400, ms);
        if (Chance(0.1))
            session.Controls.Release(2);
        if (!Chance(0.03))
            return;
        session.Controls.Release(1);
        thumb = false;
    }

    // ---------- What the screens show ----------
    ulong Screen()
    {
        var end = new EndWords(session.Run, session.Gain, save);
        var said = new List<object>
        {
            session.Page,
            session.Paused,
            session.CountDown,
            session.Choice.Shown,
            session.Locked,
            session.Choice.Shut,
            session.Behind.GetType().Name,
            session.Choice.Words,
            session.Sheet.Title,
            session.Sheet.NextGoal,
            session.Sheet.LevelPart,
            session.Sheet.XpWords,
            session.Sheet.PointWords,
            session.Sheet.StatWords(Stat.Strength),
            session.Sheet.StatWords(Stat.Vitality),
            session.Sheet.StatWords(Stat.Senses),
            session.Room == session.Home.Forge,
            session.Home.Forge.Refused,
            session.Hint?.Words,
            session.Call,
            session.CallBig,
            session.Pace,
            session.RedFlash,
            session.Controls.HoldLeft,
            session.Controls.HoldRight,
            session.Combo?.Keys,
            session.Gain.Xp,
            session.Gain.Levels,
            session.Gain.Rank,
            session.Gain.Opened,
            end.Gained,
        };
        if (session.Run != null)
            said.AddRange(new object[] { session.Run.FirstStrikeWords, end.NextPayTimes, session.NextGate()?.D, session.Run.You.TargetX });
        if (session.Page == Page.End)
            said.AddRange(new object[] { end.Title, end.Pay, end.Story });
        return said.Aggregate(7ul, (h, thing) => SameTest.Mix(h, FormattableString.Invariant($"{thing}|")));
    }
}
