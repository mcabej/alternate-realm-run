using System;
using System.Collections.Generic;
using RealmRun;

/// <summary>
/// Somebody with quick thumbs at home: he looks at gates, buys, raises his points, flicks the switches, and runs a gate now and then, which he
/// pauses, leaves halfway, wins and loses. Most of a gate is skipped, because the other players see all of it. A song takes a while to load.
/// </summary>
sealed class Evening
{
    const int thinks = 20; // frames between two taps at home

    readonly Random dice;
    readonly Session session;
    readonly Film film;
    readonly GateTest.Fighter fighter;
    readonly Dictionary<Song, double> asked = new Dictionary<Song, double>();
    readonly double loading;
    Course skipped;
    double going,
        dt; // of this frame: a phone does not keep time
    bool falls,
        leaves;

    public Evening(uint seed)
    {
        dice = new Random((int)seed);
        loading = seed % 2;
        var save = new SaveData { xp = Growth.XpFor(6) };
        for (int i = 0; i < 4; i++)
            save.Pays(i, 1);
        save.wallet.Add(Goods.Coins, 900);
        save.weapons.Add("Hammer");
        save.Repair();
        uint runs = seed * 100;
        var cosmetic = new Random((int)seed);
        session = new Session(save, new Look(cosmetic.NextDouble), () => runs++, () => 1000) { Width = 390 };
        film = new Film($"home {seed}", session, (int)seed);
        fighter = new GateTest.Fighter(
            new GateTest.Player
            {
                Name = "home",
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
            dt = 1 / (25 + dice.NextDouble() * 95);
            if (going > 0)
                RunIn();
            else if (session.Page == Page.Playing)
                Play(session.Run);
            else if (film.Lines.Count % thinks == 0)
                Tap();
            foreach (var song in film.Coming())
                asked.TryAdd(song, film.Clock);
            film.Frame(dt, going, song => asked.TryGetValue(song, out double at) && film.Clock - at > loading);
        }
        return film;
    }

    bool Chance(double p) => dice.NextDouble() < p;

    T Any<T>()
        where T : struct, Enum
    {
        var all = Enum.GetValues<T>();
        return all[dice.Next(all.Length)];
    }

    void RunIn()
    {
        going += dt / 0.55;
        if (going < 1)
            return;
        going = 0;
        Begin();
    }

    void Begin()
    {
        falls = Chance(0.4);
        leaves = Chance(0.5);
        session.StartRun();
    }

    void Tap()
    {
        if (Chance(0.5))
            film.Tapped();
        switch (dice.Next(11))
        {
            case 0:
                session.Save.musicOff = Chance(0.3);
                break;
            case 1:
                session.Save.soundOff = Chance(0.3);
                break;
            case 2:
                session.Save.wallet.Add(Goods.Coins, 150);
                break;
            case 3:
                session.ShowMenu();
                break;
            case 4:
                session.ShowHunter();
                break;
            case 5:
                session.Visit(session.Forge);
                break;
            default:
                TapHere();
                break;
        }
    }

    void TapHere()
    {
        switch (session.Page)
        {
            case Page.Menu:
                if (Chance(0.3) && !session.Shut)
                    going = 0.001;
                else if (Chance(0.5))
                    session.PickGate(dice.Next(Tuning.Gates.Length));
                else
                    session.TurnGate(Chance(0.5) ? 1 : -1);
                break;
            case Page.Hunter:
                if (Chance(0.8))
                    session.Raise(Any<Stat>());
                else
                    session.TakeBack();
                break;
            case Page.Room:
                if (Chance(0.5))
                    session.Forge.Tap(Any<Weapon>());
                else
                    session.Forge.Tap(Any<ComboKind>());
                break;
            case Page.End:
                if (session.Run.Mode != Mode.Win)
                    Begin();
                else if (Chance(0.5))
                {
                    film.Seen["Deeper"] = film.Seen.GetValueOrDefault("Deeper") + 1;
                    session.GoDeeper();
                }
                else
                    session.Bank();
                break;
        }
    }

    void GoOn()
    {
        if (!leaves)
            session.Resume();
        else if (Chance(0.5))
            session.ShowMenu();
        else
            Begin();
    }

    void Play(Run run)
    {
        if (session.Paused)
        {
            if (session.CountDown == 0 && Chance(0.05))
                GoOn();
            return;
        }
        if (!run.Active)
            return;
        if (leaves ? run.Fight?.Attack?.Left < 0.2 && Chance(0.1) : Chance(0.003)) // with his blow in the air, which must not be heard in the next run
            session.Pause();
        if (skipped != run.Course && run.You.D > 60)
        {
            skipped = run.Course;
            run.You.D = run.Course.End - 50;
        }
        if (run.Fight != null)
            fighter.Play(run, film.Clock);
        else if (Chance(0.05))
            run.Jump();
        run.Health.Lives = falls ? Math.Min(run.Health.Lives, 1) : run.Health.Max;
    }
}
