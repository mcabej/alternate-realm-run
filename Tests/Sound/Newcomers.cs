using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>One of the crowd and a trap that the game has never met, put on an empty road: each is heard by what its own class says and nothing else.</summary>
static class Newcomers
{
    const double dt = 1 / 60.0;

    sealed class Bat : Mob
    {
        public readonly Cue Flap = new Cue("Flap")
        {
            Bus = Bus.Threats,
            Takes = 2,
            Peak = 0.25,
        };

        public readonly Cue Chirp = new Cue("Chirp") { Bus = Bus.Threats, Takes = 1 };

        internal override Cue Swish => Flap;

        internal override void Aims(Ears ears) => ears.Say(Chirp);

        internal override void Come(Crowd crowd, double away, double soon, double dt) { }

        internal override void Dies(Ears ears, double x) { }
    }

    sealed class Mill : Item
    {
        internal override Hum Hum { get; } = new Hum(Loop.Saw, ahead: 12, behind: 4);

        internal override void Meet(Run run, double away, double gap, double dt) { }
    }

    /// <summary>How many things are wrong.</summary>
    public static int Check()
    {
        var run = new Run(0, Weapon.Sword, 1);
        var ears = new Ears(new Random(1), new Duck(), () => Weapon.Sword);
        var crowd = new CrowdThreats(ears);
        var hums = new Hums();
        foreach (var item in run.Course.Items)
            item.Done = true;
        run.Course.Pits.Clear();
        run.Course.Decks.Clear();
        var bat = new Bat { D = run.You.D + 40, Mood = Mood.Duel };
        var mill = new Mill { D = run.You.D + 90, X = 2 };
        run.Course.Items.InsertRange(0, new Item[] { bat, mill });

        var peaks = new List<double>();
        double landed = -9,
            clock = 0,
            due = 0,
            before = 0,
            near = 0;
        while (run.You.D < mill.D + 20 && clock < 30)
        {
            run.Health.Lives = run.Health.Max;
            run.Step(dt);
            run.Moment.Events.Clear();
            clock += dt;
            ears.Pass(dt);
            crowd.Frame(run, 1);
            hums.Frame(run);
            peaks.AddRange(ears.Plays.Where(p => p.Cue == bat.Flap).Select(p => clock + p.Delay + p.Cue.Peak - p.Skip));
            ears.Plays.Clear();
            if (due > 0 && bat.Due <= 0)
                landed = clock;
            due = bat.Due;
            double away = mill.D - run.You.D,
                hum = hums.Loudness(Loop.Saw);
            if (away > 12)
                before = Math.Max(before, hum);
            else if (Math.Abs(away) < 1)
                near = Math.Max(near, hum);
        }
        int wrong = 0;
        void Expect(bool right, string otherwise)
        {
            if (right)
                return;
            wrong++;
            Console.WriteLine(otherwise);
        }
        Expect(landed > 0, "the bat never struck");
        Expect(peaks.Any(p => Math.Abs(p - landed) < 0.035), "the bat's own swing is not loudest as its blow lands");
        new RunSounds(ears).Hear(run, new GameEvent { Kind = EventKind.Aim, Mob = bat });
        Expect(ears.Plays.Select(p => p.Cue).SequenceEqual(new[] { bat.Chirp }), "the bat is not heard as it aims, or not alone");
        Expect(before == 0, "the mill is heard from further than it says");
        Expect(near > 0.5 && hums.Pan(Loop.Saw) > 0, "the mill is not heard as you pass it, or not from its side");
        return wrong;
    }
}
