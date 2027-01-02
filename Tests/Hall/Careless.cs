using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>Somebody who runs straight on and answers nothing. Every trap has to hurt him, or a good player who gets through it says nothing.</summary>
static class Careless
{
    const double dt = 1 / 60.0;
    static readonly double[] lanes = { -2.4, -1.2, 0, 1.2, 2.4 };

    static readonly Piece[] traps =
    {
        Alone("a boulder", p => p.Boulder(2, 0, 30)),
        Alone("a wrecking ball", p => p.Ball(14)),
        Alone("a ram", p => p.Ram(14, 1)),
        Alone("a bed of spikes", p => p.Spikes(14, -1, 1, 2)),
        Alone("low darts", p => p.Darts(14, 1, high: false)),
        Alone("high darts", p => p.Darts(14, 1, high: true)),
        Alone("fire", p => p.Fire(14, 1.5)),
        Alone("a portcullis", p => p.Gate(14)),
        Alone("a weak floor", p => p.Weak(14, -1, 1, 8)),
    };

    static Piece Alone(string name, Action<Layer> make) => new Piece(name, 1, 40, make);

    /// <summary>The traps of this realm that hurt nobody, whichever lane he runs in.</summary>
    public static IEnumerable<string> Harmless(Realm realm) =>
        from trap in traps
        from mirrored in new[] { false, true }
        where !lanes.Any(x => Hurts(realm, trap, mirrored, x))
        select trap.Name + (mirrored ? ", mirrored" : "");

    static bool Hurts(Realm realm, Piece trap, bool mirrored, double x)
    {
        var run = new Run(0, Weapon.Sword, 1, null, new OnePiece(realm, trap, mirrored));
        run.You.TargetX = x;
        for (double clock = 0; run.You.D < run.Course.End && clock < 30; clock += dt)
        {
            run.Step(dt);
            run.Moment.Events.Clear();
            if (run.Tally.Hits > 0)
                return true;
        }
        return false;
    }
}
