using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>
/// What a chain sounds like: its notes rise and fit the music, and the music opens with it. And how the music holds its breath before a blow
/// you cannot parry: only then, only the music, and never for good.
/// </summary>
static class Chains
{
    const double dt = 1 / 60.0;
    static readonly int[] minor = { 0, 2, 3, 5, 7, 8, 10 }; // semitones above D

    /// <summary>How many things are wrong.</summary>
    public static int Check() => Notes() + Swells() + Breath(dies: false) + Breath(dies: true);

    static int Fail(string what)
    {
        Console.WriteLine("chain: " + what);
        return 1;
    }

    static int Notes()
    {
        var ears = new Ears(new Random(1), new Duck(), () => Weapon.Sword);
        var climb = new Climb(ears);
        var run = new Run(0, Weapon.Sword, 1);
        int wrong = 0;
        List<double> Rings(EventKind kind, int times, bool perfect = false)
        {
            ears.Plays.Clear();
            for (int i = 0; i < times; i++)
            {
                ears.Pass(0.3);
                climb.Hear(run, new GameEvent { Kind = kind, Flag = perfect });
            }
            return ears.Plays.Select(p => Math.Round(12 * Math.Log2(p.Pitch), 6)).ToList();
        }
        var notes = Rings(EventKind.Cut, 200);
        if (notes.Count != 200 || notes.Any(n => !minor.Contains((int)(n + 120) % 12) || n != Math.Floor(n)))
            wrong += Fail("a cut rings no note, or one that is not in D minor, the key of the music");
        if (notes.Min() < -12 || notes.Max() > 12)
            wrong += Fail($"the notes go from {notes.Min()} to {notes.Max()}, too far from the recording");
        if (Enumerable.Range(1, 5).Any(i => notes[i] <= notes[i - 1]) || Enumerable.Range(0, 30).Any(i => notes[i + 6] <= notes[i]))
            wrong += Fail("a chain does not rise");
        Rings(EventKind.Drop, 1);
        if (Rings(EventKind.Cut, 1)[0] != notes[0])
            wrong += Fail("once the chain is dropped, a cut does not ring the bottom note");
        Rings(EventKind.Hurt, 1);
        var parries = Rings(EventKind.Parry, 5);
        if (parries.Count != 5 || Enumerable.Range(0, 5).Any(i => parries[i] != notes[i]))
            wrong += Fail("after you are hurt, parries do not climb from the bottom");
        if (Rings(EventKind.Parry, 1, perfect: true).Max() != 12)
            wrong += Fail("a perfect parry does not ring the top note");
        return wrong;
    }

    static int Swells()
    {
        int wrong = Opens(new Run(0, Weapon.Sword, 1), "on the road");
        foreach (bool boss in new[] { false, true })
        {
            var run = new Run(0, Weapon.Sword, 1);
            run.StartFight(run.Course.Items.OfType<Arena>().First(a => a.Boss == boss));
            wrong += Opens(run, boss ? "against the king" : "in a fight");
        }
        var late = new Run(0, Weapon.Sword, 1);
        late.StartFight(late.Course.Items.OfType<Arena>().First(a => a.Boss));
        late.Fight.Boss.NextStage();
        return wrong + Opens(late, "once the king is hurt");
    }

    static int Opens(Run run, string where)
    {
        var (tune, drums) = Swell.Parts(run);
        var (thinTune, thinDrums) = (tune, drums);
        for (int chain = 1; chain <= 60; chain++)
        {
            run.Tally.AddChain();
            var (fuller, louder) = Swell.Parts(run);
            if (fuller < tune || louder < drums || fuller > 1 || louder > 1)
                return Fail($"{where} the music does not open up at {chain}");
            (tune, drums) = (fuller, louder);
        }
        return tune > thinTune && drums > thinDrums ? 0 : Fail($"{where} the music stays as it is");
    }

    // The king comes at somebody who does nothing at all, and the whole game listens
    static int Breath(bool dies)
    {
        var session = new Session(new SaveData(), new Look(), () => 1);
        var hearing = new Hearing(session);
        double clock = 0;
        void Frame()
        {
            session.Frame(dt);
            clock += dt;
            hearing.Frame(dt, 0, clock, song => true);
            hearing.Ears.Plays.Clear();
            hearing.Conductor.Band.Starts.Clear();
        }
        void Wait(double seconds)
        {
            for (double t = 0; t < seconds; t += dt)
                Frame();
        }
        double Down() => 20 * Math.Log10(hearing.Levels.Music) - Mixer.Master;

        session.StartRun();
        var run = session.Run;
        run.StartFight(run.Course.Items.OfType<Arena>().First(a => a.Boss));
        bool Near(bool canParry) =>
            run.Fight.Attack is Attack a && a.Now.Kind.CanParry == canParry && a.Left / session.Pace < 0.1 && a.Left > 0;
        while (!Near(canParry: true) && clock < 60)
            Alive();
        int wrong = Down() < -6 ? Fail("the music holds its breath before a blow you can parry") : 0;
        while (!Near(canParry: false) && clock < 60)
            Alive();
        if (clock >= 60)
            return wrong + Fail("the king never threw a blow you cannot parry");
        if (Down() > -12)
            wrong += Fail("the music goes on over the warning of a blow you cannot parry");
        if (hearing.Levels.Buses[(int)Bus.Threats] != Mixer.Gain(Mixer.Master + Mixer.Mix[(int)Bus.Threats]))
            wrong += Fail("what warns of a blow is turned down with the music");
        if (!dies)
        {
            session.Pause();
            Wait(1);
            return Math.Abs(Down() + 10) < 0.5 ? wrong : wrong + Fail($"paused in that breath the music is {Down():0.0} dB down");
        }
        run.Health.Lives = 1;
        Wait(3);
        if (run.Active)
            return wrong + Fail("that blow did not end the run, so its end was not heard");
        return Down() > -1 ? wrong : wrong + Fail($"after the blow that ends the run the music stays {Down():0.0} dB down");

        void Alive()
        {
            run.Health.Lives = run.Health.Max;
            Frame();
        }
    }
}
