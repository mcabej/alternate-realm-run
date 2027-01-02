using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>What a chain sounds like: the notes of it fit the music and rise, the music opens with it, and steps back before a blow you cannot parry without touching what warns of it.</summary>
static class Chains
{
    const double dt = 1 / 60.0;
    static readonly int[] minor = { 0, 2, 3, 5, 7, 8, 10 }; // semitones above D

    /// <summary>How many things are wrong.</summary>
    public static int Check() => Notes() + Music() + Breath();

    static int Fail(string what)
    {
        Console.WriteLine("chain: " + what);
        return 1;
    }

    static int Notes()
    {
        var notes = Enumerable.Range(1, 200).Select(Climb.Note).ToList();
        int wrong = 0;
        if (notes.Any(n => !minor.Contains((int)(n + 120) % 12) || n != Math.Floor(n)))
            wrong += Fail("a note is not in D minor, the key of the music");
        if (notes.Min() < -12 || notes.Max() > 12)
            wrong += Fail($"the notes go from {notes.Min()} to {notes.Max()}, too far for the recording");
        if (Enumerable.Range(1, 5).Any(i => notes[i] <= notes[i - 1]))
            wrong += Fail("the first cuts do not rise");
        if (Enumerable.Range(0, 30).Any(i => notes[i + 6] <= notes[i]))
            wrong += Fail("a longer chain does not ring higher");
        if (Climb.Note(0) != notes[0])
            wrong += Fail("without a chain it is not at the bottom");
        return wrong;
    }

    static int Music()
    {
        var run = new Run(0, Weapon.Sword, 1);
        var (tune, drums) = Swell.Parts(run);
        int wrong = 0;
        for (int chain = 1; chain <= 60; chain++)
        {
            run.Tally.AddChain();
            var (fuller, louder) = Swell.Parts(run);
            if (fuller < tune || louder < drums || fuller > 1 || louder > 1)
                wrong += Fail($"the music does not open up at {chain}");
            (tune, drums) = (fuller, louder);
        }
        return wrong;
    }

    static int Breath()
    {
        var still = new Stillness();
        var levels = new Levels(new SaveData(), new Duck(), still, new Surroundings(null));
        var blows = new List<Blow>
        {
            new Blow { Kind = BlowKind.Cut, After = 1.2 },
            new Blow { Kind = BlowKind.Slam, After = 1.2 },
        };
        var attack = new Attack { Blows = blows };
        int wrong = 0;
        double Play()
        {
            for (attack.Time = 0; attack.Left > 0; attack.Time += dt)
            {
                still.Frame(attack, 1, dt);
                levels.Frame(false, dt);
            }
            return levels.Music;
        }
        double loud = Mixer.Gain(Mixer.Master);
        if (Play() != loud)
            wrong += Fail("the music steps back before a blow you can parry");
        attack.Index = 1;
        if (Play() > loud * Mixer.Gain(-12))
            wrong += Fail("the music goes on over the warning of a blow you cannot parry");
        for (double t = 0; t < 0.12; t += dt)
            still.Frame(null, 1, dt);
        if (still.Now != 0)
            wrong += Fail("the music is not back once the blow has come down");
        return wrong;
    }
}
