using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>What you do to one that flies happens up where it is, its dust lies on the floor, and out of a leap it comes down where it aimed.</summary>
static class Aloft
{
    const double dt = 1 / 60.0;
    const double hop = 0.9; // higher than any dust flies up off the floor

    static readonly EventKind[] onIt =
    {
        EventKind.Hit,
        EventKind.Parry,
        EventKind.Clash,
        EventKind.Break,
        EventKind.Slash,
        EventKind.Combo,
        EventKind.Kill,
    };

    static readonly GameEvent[] throwing =
    {
        new GameEvent { Kind = EventKind.Hit },
        new GameEvent { Kind = EventKind.Hit, Pressed = true },
        new GameEvent { Kind = EventKind.Break },
        new GameEvent { Kind = EventKind.Slash },
        new GameEvent { Kind = EventKind.Combo, Combo = ComboKind.Flurry },
        new GameEvent { Kind = EventKind.Kill, Foe = new Harpy(0, 0, 1) },
    };

    public static void Check(Findings findings, Realm realm)
    {
        foreach (var e in throwing)
            Chips(findings, Stage.Fight(0, realm, 1, new Harpy(0, 3.3, 1)), e);
        for (uint seed = 1; seed <= 4; seed++)
        {
            Fight(findings, Stage.Fight(0, realm, seed, new Harpy(0, 3.3, 1), new Harpy(-2.4, 4.7, 1), new Harpy(2.4, 4.7, 1)), 20);
            Fight(findings, Stage.Fight(3, realm, seed, new Roc(0, 3.3, 1, hardy: 1e6)), 60);
            OverAGap(findings, Stage.Fight(3, realm, seed, new Roc(0, 3.3, 1, hardy: 1e6)));
        }
    }

    static void Fight(Findings findings, Session session, double lasts)
    {
        var run = session.Run;
        double flies = run.Course.Items.OfType<Arena>().First(a => !a.Done).Foes.Min(f => f.Flies);
        var happened = new List<GameEvent>();
        session.Happened += happened.Add;
        for (int n = 0; n < 60 * lasts; n++)
        {
            run.Health.Lives = 50;
            Play(run, n);
            double aim = run.Fight?.Attack?.Aim ?? 0;
            happened.Clear();
            session.Frame(dt);
            var models = session.Look.Pen.Models;
            foreach (var e in happened)
            {
                if (onIt.Contains(e.Kind))
                    Up(findings, e, flies);
                if (e.Kind == EventKind.Clash && !Spots(models, Parts.Puff).Any(p => p.Y < 0.3 && Math.Abs(p.X - e.X) < 0.5))
                    findings.Wrong("a clash raises no dust off the floor");
                if (e.Kind == EventKind.Swing && e.Blow == BlowKind.Slam && e.Flag)
                    Down(findings, e, aim, run.You.D, models);
            }
            if (Spots(models, Parts.Puff).Any(p => p.Y > hop))
                findings.Wrong("dust hangs in the air under a flyer");
        }
    }

    // Nothing else is in the air, so these are all of them
    static void Chips(Findings findings, Session session, GameEvent e)
    {
        var run = session.Run;
        var look = session.Look;
        (e.X, e.Y, e.Z) = (1.5, 2.5, 3);
        look.Draw(run, 0);
        if (Sparks(look.Pen.Models).Any())
            findings.Wrong("there are chips before anybody is hit");
        look.Seen(run, e);
        look.Draw(run, 0);
        var chips = Sparks(look.Pen.Models).ToList();
        if (chips.Count < (e.Pressed ? 6 : 2))
            findings.Wrong($"too few chips fly off a flyer at a {e.Kind}");
        if (chips.Any(p => Math.Abs(p.X - e.X) > 1.5 || p.Y < e.Y + 0.5 || p.Y > e.Y + 2.5 || Math.Abs(-p.Z - run.You.D - e.Z) > 1))
            findings.Wrong($"the chips of a {e.Kind} are not where the flyer is");
    }

    // There is no floor to raise dust from
    static void OverAGap(Findings findings, Session session)
    {
        var run = session.Run;
        run.Course.Pits.Add(
            new Pit
            {
                D = run.You.D + 1,
                From = -Tuning.HalfWidth,
                To = Tuning.HalfWidth,
                Len = 30,
            }
        );
        bool clashed = false;
        session.Happened += e => clashed |= e.Kind == EventKind.Clash;
        for (int n = 0; n < 60 * 20; n++)
        {
            run.Health.Lives = 50;
            Play(run, n);
            clashed = false;
            session.Frame(dt);
            if (clashed)
                findings.Saw("Clash over a gap");
            if (Spots(session.Look.Pen.Models, Parts.Puff).Any(p => p.Y < 0))
                findings.Wrong("dust at the bottom of a gap");
        }
    }

    static void Play(Run run, int n)
    {
        if (run.Fight?.Combo is Combo combo)
        {
            if (n % 20 == 0)
                run.Flick(FightTuning.Of(ComboKind.Flurry).Keys[combo.Keys.Length]);
        }
        else if (run.Fight?.Attack is Attack a && a.Left < 0.04 && n % 3 > 0 || n % 24 == 0)
            run.Tap();
    }

    static void Up(Findings findings, GameEvent e, double flies)
    {
        findings.Saw($"{e.Kind} in the air");
        if (e.Y < flies)
            findings.Wrong($"a {e.Kind} with a flyer happens {e.Y:0.0} metres up, and it flies at {flies:0.0}");
    }

    static void Down(Findings findings, GameEvent e, double aim, double d, IEnumerable<Placed> models)
    {
        findings.Saw("slam out of a leap");
        if (e.X != aim)
            findings.Wrong("a slam out of a leap does not land where it was aimed");
        if (Spots(models, Parts.Puff).Count(p => Math.Abs(p.X - aim) < 0.5 && p.Y < 0.3 && Math.Abs(-p.Z - d - 1.6) < 0.5) < 10)
            findings.Wrong("a slam out of a leap raises no dust where it lands");
    }

    /// <summary>What flies off somebody who is hit: chips, or threads of light.</summary>
    internal static IEnumerable<Vec> Sparks(IEnumerable<Placed> models) => Spots(models, Parts.Gem).Concat(Spots(models, Parts.Pull));

    static IEnumerable<Vec> Spots(IEnumerable<Placed> models, Part part) =>
        models.Where(m => m.Part == part).Select(m => m.Place.Apply(0, 0, 0));
}
