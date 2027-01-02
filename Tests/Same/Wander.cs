using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>
/// Somebody with busy thumbs who wanders over every screen: turns the gates, buys, packs, spends points and takes them back, flicks the
/// switches, runs, pauses in the middle of anything, leaves, falls, wins, banks and goes deeper. Everything goes in through the session, as
/// fingers and keys do. Most of a gate is skipped, because the other players see all of it. For some a song takes a while to load.
/// </summary>
sealed class Wander
{
    readonly Random dice;
    readonly SaveData save;
    readonly Session session;
    readonly Film film;
    readonly GateTest.Fighter fighter;
    readonly Dictionary<Song, double> asked = new Dictionary<Song, double>();
    readonly double loading;
    long now = 5000;
    double going, // 0 to 1 while he runs into the gate
        thumbX = 195,
        thumbY = 600,
        hurry = 0.05; // how soon he taps on once it is over
    bool thumb,
        skilled,
        leaves;

    public Wander(uint seed)
    {
        dice = new Random((int)seed);
        loading = seed % 3 / 2.0;
        save = new SaveData { xp = Growth.XpFor(1 + (int)seed * 2), seen = seed % 2 == 0 ? 0 : 100 };
        save.wallet.Add(Goods.Coins, 800 * (int)seed);
        for (int i = 0; i < seed % 7; i++)
            save.Pays(i, 1);
        uint next = seed * 7919;
        var cosmetic = new Random((int)seed);
        session = new Session(save, new Look(cosmetic.NextDouble), () => next += 101, () => now) { Controls = { Width = 390 } };
        film = new Film($"wanderer {seed}", session, (int)seed);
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
    }

    public Film Spend(int frames)
    {
        while (film.Lines.Count < frames)
        {
            double dt = 1 / (25 + dice.NextDouble() * 95); // a phone does not keep time
            if (going > 0)
                RunIn(dt);
            else
                Do();
            foreach (var song in film.Coming())
                asked.TryAdd(song, film.Clock);
            film.Frame(dt, going, song => asked.TryGetValue(song, out double at) && film.Clock - at > loading);
        }
        return film;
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
        if (session.Page != Page.Playing)
            Fiddle();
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

    // What can be done on any screen but the run
    void Fiddle()
    {
        if (Chance(0.02))
            film.Tapped();
        if (Chance(0.005))
            save.musicOff = Chance(0.3);
        if (Chance(0.005))
            save.soundOff = Chance(0.3);
        if (Chance(0.005))
            save.wallet.Add(Goods.Coins, 150);
        if (Chance(hurry / 16))
            session.ShowMenu();
        else if (Chance(hurry / 16))
            session.ShowHunter();
        else if (Chance(hurry / 16))
            session.Visit(session.Home.Forge);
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
        else if (Chance(0.03))
            Start();
        else if (!session.Choice.Shut && Chance(0.06))
            going = 0.001;
    }

    void RunIn(double dt)
    {
        going += dt / 0.55;
        if (going < 1)
            return;
        going = 0;
        Start();
    }

    void Start()
    {
        if (Chance(0.6)) // so that hints are given again
            save.known.Clear();
        skilled = Chance(0.7);
        hurry = Chance(0.3) ? 0.001 : 0.05; // some stay until the song is over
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
        if (!Chance(hurry))
            return;
        bool won = session.Run.Mode == Mode.Win;
        if (won && Chance(0.8))
        {
            skilled = Chance(0.7);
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
        if (!Chance(session.CountDown == 0 ? 0.05 : 0.002)) // again and again, and it never gets to 0
            return;
        if (!leaves)
            session.Resume();
        else if (Chance(0.5))
            session.ShowMenu();
        else
            Start();
    }

    void OnTheRun()
    {
        var run = session.Run;
        bool fights = (skilled || Chance(0.5)) && run.Active && run.Fight != null;
        if (fights)
            fighter.Play(run, film.Clock);
        if (run.Active && run.Health.Lives < 2 && Chance(skilled ? 1 : 0.002))
            run.Health.Lives = run.Health.Max;
        if (Chance(fights ? 0.0004 : 0.001))
            Pause(0.3);
        if (run.Fight?.Attack?.Left < 0.2 && Chance(0.0015)) // with the blow in the air, which must not be heard in the next run
            Pause(0.7);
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

    void Pause(double leaving)
    {
        session.Pause();
        leaves = Chance(leaving);
    }

    // One thumb that steers and flicks, and now and then another that only taps. busy: how often it starts something new
    void Thumbs(double busy)
    {
        double ms = film.Clock * 1000;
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
}
