using System.Linq;
using RealmRun;

/// <summary>One gull cut out of the air just before a floor that changes: onto a ramp, onto a low platform, or at the brink of a gap. From every distance, and however many frames a second there are.</summary>
sealed class Falls
{
    const double at = 90; // where the floor changes

    readonly Findings findings;
    readonly Realm realm;

    public Falls(Findings findings, Realm realm)
    {
        this.findings = findings;
        this.realm = realm;
    }

    public void Play(int gate, double dt)
    {
        for (double d = at - 8; d < at + 12; d += 0.5)
        {
            Cut(gate, dt, d - 12, 0, c => c.Decks.Add(Platform(1.9, ramp: 4.5))); // all of them before the ramp
            Cut(gate, dt, d, 0, c => c.Pits.Add(Gap(20)));
            Cut(gate, dt, d, 0, c => c.Pits.Add(Gap(1))); // he may touch the far brink on his way down
            Cut(gate, dt, d + 20, 0.2, c => c.Decks.Add(Platform(0.2, ramp: 0)));
        }
    }

    static Deck Platform(double height, double ramp) =>
        new Deck
        {
            D = at,
            From = -Tuning.HalfWidth,
            To = Tuning.HalfWidth,
            Len = 60,
            Height = height,
            Ramp = ramp,
        };

    static Pit Gap(double len) =>
        new Pit
        {
            D = at,
            From = -Tuning.HalfWidth,
            To = Tuning.HalfWidth,
            Len = len,
        };

    // d, floor: where the gull is put, and how high the floor is there
    void Cut(int gate, double dt, double d, double floor, System.Action<Course> lay)
    {
        var session = Stage.Set(gate, realm);
        var run = session.Run;
        run.Course.Items.Clear();
        run.Course.Pits.Clear();
        run.Course.Decks.Clear();
        lay(run.Course);
        var gull = new Gull
        {
            X = 1.1,
            Y = floor + Gull.High,
            D = d,
        };
        run.Course.Items.Add(gull);
        var corpses = new Corpses(findings);
        bool cut = false;
        session.Happened += e => cut |= e.Mob == gull;
        for (double t = 0; t < 9 && !(gull.Done && session.Look.Cast.All(f => f.Who != gull)); t += dt)
        {
            run.Health.Lives = 50;
            if (d - run.You.D < run.You.Speed * 0.35) // over whatever he stands before
                run.Jump();
            session.Frame(dt);
            corpses.Watch(run, session.Look);
        }
        if (cut)
            findings.Saw("gull cut where the floor changes");
    }
}
