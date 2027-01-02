using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>Everything that was to be seen, heard and read while a made-up player fought one king.</summary>
sealed class Watched
{
    const double dt = 1 / 60.0;

    public readonly HashSet<string> Words = new HashSet<string>();
    public readonly HashSet<int> Colors = new HashSet<int>();

    /// <summary>Those to be seen after a blow was parried and before the next one is on its way.</summary>
    public readonly HashSet<int> ColorsParried = new HashSet<int>();

    /// <summary>When each sound was at its loudest, and when each kind of blow landed.</summary>
    public readonly List<(Cue Cue, double At)> Peaks = new List<(Cue, double)>();
    public readonly List<(BlowKind Kind, double At)> Landed = new List<(BlowKind, double)>();
    public double Widest { get; private set; }
    public bool Won { get; private set; }
    public int Answered { get; private set; }
    public int Blows { get; private set; }

    /// <summary>wrong: how often he misreads a blow.</summary>
    public Watched(Func<Foe> king, double wrong, double seconds)
    {
        var session = new Session(new SaveData(), new Look(new Random(1).NextDouble), () => 5) { OnlyRealm = new Den(king) };
        var hearing = new Hearing(session);
        session.StartRun();
        var run = session.Run;
        var player = new GateTest.Fighter(
            new GateTest.Player
            {
                Name = "watched",
                Off = 0.02,
                Wrong = wrong,
            },
            3
        );
        for (double clock = 0; session.Page == Page.Playing && clock < seconds; clock += dt)
        {
            if (run.Active && run.Fight != null)
                player.Play(run, clock);
            run.Health.Lives = run.Health.Max;
            var attack = run.Fight?.Attack;
            var blow = attack?.Now;
            double left = attack?.Left ?? 9;
            session.Frame(dt);
            if (blow != null && left > 0 && left <= dt * session.Pace)
                Landed.Add((blow.Kind, clock + left / session.Pace));
            hearing.Frame(dt, 0, clock, s => true);
            foreach (var p in hearing.Ears.Plays)
                Peaks.Add((p.Cue, clock + p.Delay + p.Cue.Peak - p.Skip));
            hearing.Ears.Plays.Clear();
            hearing.Conductor.Band.Starts.Clear();
            Words.Add(session.Hint?.Words);
            Words.Add(session.Call);
            var colors = session.Look.Pen.Models.Select(m => m.Color);
            Colors.UnionWith(colors);
            if (run.Fight?.Attack?.Parried == true)
                ColorsParried.UnionWith(colors);
            Widest = Math.Max(Widest, Math.Abs(run.You.X));
        }
        Won = run.Mode == Mode.Win;
        Answered = run.Tally.Answered;
        Blows = run.Tally.Blows;
    }
}
