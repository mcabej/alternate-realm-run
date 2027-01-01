using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>He throws one and the same attack for ever, and nothing you do brings him down.</summary>
sealed class Sparring : Foe
{
    readonly Move move;

    public Sparring(Move move)
        : base(0, 3.3, size: 1, hp: 1e6, guard: 1e6, temper: 1e6) => this.move = move;

    internal override bool Alone => true;
    internal override Body Body { get; } = new BladeBody();
    internal override Voice Voice { get; } = new BladeVoice();

    internal override Move Next(GateTuning gate, Chance chance) => move;

    internal override void Step(Fight fight, Runner you, double dt)
    {
        if (fight.IsAway(this))
            Footwork.LeapIn(this, fight, you, dt);
        else
            base.Step(fight, you, dt);
    }

    /// <summary>You face him, and his first blow is on its way.</summary>
    public static Run Meet(Move move)
    {
        var run = new Run(0, Weapon.Sword, 1);
        var stop = run.Course.Items.OfType<Arena>().Last();
        stop.Foes = new List<Foe> { new Sparring(move) };
        stop.More = new List<FoeMaker>();
        foreach (var i in run.Course.Items)
            i.Done = i != stop;
        run.Course.Pits.Clear();
        run.Course.Decks.Clear();
        run.You.D = stop.D - 0.05;
        while (run.Fight?.Attack == null)
            run.Step(1 / 60.0);
        run.Moment.Events.Clear();
        return run;
    }
}
