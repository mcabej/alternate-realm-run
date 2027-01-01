using System;
using System.Collections.Concurrent;
using System.Linq;
using RealmRun;

/// <summary>What a made-up player does about a blow. He finds out by trying, so he can face a kind nobody has told him about.</summary>
sealed class Habit
{
    static readonly Habit[] all =
    {
        new Habit(0.05, s => s.Tap(), s => { }),
        new Habit(0.2, s => s.Jump(), s => s.Slide()),
        new Habit(0.2, s => s.Slide(), s => s.Jump()),
        new Habit(0.42, StepAside, s => { }),
    };
    static readonly ConcurrentDictionary<(BlowKind, bool), Habit> known = new ConcurrentDictionary<(BlowKind, bool), Habit>();

    /// <summary>Seconds before the blow lands.</summary>
    public readonly double Before;
    readonly Action<Run> right,
        wrong;

    Habit(double before, Action<Run> right, Action<Run> wrong)
    {
        Before = before;
        this.right = right;
        this.wrong = wrong;
    }

    /// <summary>misread: he takes it for another kind.</summary>
    public void Act(Run run, bool misread) => (misread ? wrong : right)(run);

    /// <summary>far: he throws it from down the hall. Null if nothing helps.</summary>
    public static Habit Find(BlowKind kind, bool far) => known.GetOrAdd((kind, far), blow => all.FirstOrDefault(h => h.Beats(kind, far)));

    public static Habit Against(Blow blow) =>
        Find(blow.Kind, blow.Far)
        ?? throw new InvalidOperationException($"No made-up player finds an answer to a {blow.Kind.GetType().Name}");

    bool Beats(BlowKind kind, bool far)
    {
        var run = Sparring.Meet(new Move((kind, 1.5)) { Far = far });
        var attack = run.Fight.Attack;
        bool did = false;
        while (run.Active && run.Fight.Attack == attack)
        {
            if (!did && attack.Left <= Before)
            {
                did = true;
                right(run);
            }
            run.Step(1 / 60.0);
        }
        return run.Moment.Events.Exists(e => e.Kind == EventKind.Parry || e.Kind == EventKind.Dodge);
    }

    static void StepAside(Run s)
    {
        double aim = s.Fight.Attack.Aim;
        s.You.TargetX = aim + (aim > 0 ? -1.7 : 1.7);
    }
}
