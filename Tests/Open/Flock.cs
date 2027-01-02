using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>Flyers that fight side by side: who is far away and who is near, and that you see and feel each blow where it is.</summary>
static class Flock
{
    const double dt = 1 / 60.0;

    public static void Check(Findings findings, Realm realm)
    {
        for (uint seed = 1; seed <= 4; seed++)
            Fight(findings, realm, seed);
        Duel(findings, realm);
        Wings(findings, realm);
        Moods(findings);
    }

    static void Fight(Findings findings, Realm realm, uint seed)
    {
        var session = Stage.Fight(
            Tuning.Gates.Length - 1,
            realm,
            seed,
            new Skua(0, 3.3, BlowKind.Cut),
            new Skua(-2.4, 4.7, BlowKind.Slam),
            new Skua(2.4, 4.7, BlowKind.Cut)
        );
        var run = session.Run;
        var happened = new List<GameEvent>();
        session.Happened += happened.Add;
        for (int n = 0; n < 60 * 60; n++)
        {
            run.Health.Lives = 50;
            run.You.TargetX = Math.Sin(n / 40.0) * 3; // never where the last blow was
            if (n % 50 == 0)
                run.Tap();
            var before = run.Fight?.Attack;
            var thrower = before?.Now.Foe;
            double aim = before?.Aim ?? 0;
            happened.Clear();
            session.Frame(dt);
            var models = session.Look.Pen.Models;
            foreach (var e in happened.Where(e => e.Kind == EventKind.Swing && e.Blow == BlowKind.Slam))
            {
                findings.Saw("slam from the side");
                if (thrower.Z > 4)
                    findings.Wrong($"a mate slams the floor in front of you from {thrower.Z:0.0} metres away");
                if (e.X != aim)
                    findings.Wrong("a slam from the side does not land where it was aimed");
                if (!models.Any(m => m.Part == Parts.Puff && Math.Abs(m.Place.Apply(0, 0, 0).X - e.X) < 0.5))
                    findings.Wrong("a slam from the side raises no dust where it lands");
            }
            foreach (var e in happened.Where(e => e.Kind == EventKind.Hit))
            {
                findings.Saw("flyer hit");
                if (models.Where(m => m.Part == Parts.Gem).All(m => m.Place.Apply(0, 0, 0).Y < 1.2 + 1))
                    findings.Wrong("sparks fly below the flyer you hit");
            }
            var attack = run.Fight?.Attack;
            if (attack != null)
                Dark(findings, attack, session.Look.Cast);
            int waves = models.Count(m => m.Part == Parts.Wave);
            if (waves > 0)
                findings.Saw("wave from a flyer");
            if (waves > (attack?.Blows.Skip(attack.Index).Count(b => b.IsWave) ?? 0))
                findings.Wrong("there is a wave that nobody sent");
        }
    }

    // Dark is the one whose black blow is on its way, and nobody for a mate
    static void Dark(Findings findings, Attack attack, List<Figure> cast)
    {
        var left = attack.Blows.Skip(attack.Index).ToList();
        if (left.Count > 1 && left[0].IsWave && left[1].Foe != left[0].Foe && !left[1].Kind.CanParry)
            findings.Saw("slam of a mate after a wave");
        foreach (var f in cast.Where(f => f.Who is Foe && f.Eclipsed > 0))
            if (!left.Any(b => b.Foe == f.Who && !b.Kind.CanParry))
                findings.Wrong("a flyer goes dark for the blow of a mate");
    }

    // You just run on, so its blow has to get you, however high it flies
    static void Duel(Findings findings, Realm realm)
    {
        var run = new Run(0, Weapon.Sword, 1, null, realm);
        Stage.Clear(run);
        var jay = new Jay { D = run.You.D + 30, Mood = Mood.Duel };
        jay.Placed(new Chance(1));
        run.Course.Items.Insert(0, jay);
        int hits = run.Tally.Hits;
        for (int n = 0; n < 60 * 6; n++)
            run.Step(dt);
        findings.Saw(jay.Past ? "flyer struck in a duel" : "flyer without a duel");
        if (jay.Past && run.Tally.Hits == hits)
            findings.Wrong("a flyer cannot hurt you in a duel");
    }

    // A thing on the road brings its own dust with its look
    static void Wings(Findings findings, Realm realm)
    {
        var session = Stage.Set(0, realm);
        var run = session.Run;
        Stage.Clear(run);
        run.Course.Items.Insert(0, new Jay { X = 1, D = run.You.D + 30 });
        session.Frame(dt);
        if (!session.Look.Pen.Models.Any(m => m.Part == Parts.Puff && Math.Abs(m.Place.Apply(0, 0, 0).Z + run.You.D + 30) < 2))
            findings.Wrong("a creature's look cannot raise dust");
    }

    // One in the crowd may be a real fighter, and a flyer no less
    static void Moods(Findings findings)
    {
        var tempers = new Tempers(new Chance(1));
        for (int n = 0; n < 400; n++)
        {
            var jay = new Jay { D = n * 20 };
            jay.Placed(new Chance(1));
            tempers.Give(jay, 6, false);
            if (jay.Mood == Mood.Duel)
                findings.Saw("flyer picked for a duel");
        }
    }
}
