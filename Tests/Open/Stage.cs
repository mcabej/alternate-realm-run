using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>A run that has just begun, with somebody looking at it.</summary>
static class Stage
{
    public static Session Set(int gate, Realm realm, uint seed = 1)
    {
        var save = new SaveData();
        for (int i = 0; i < gate; i++)
            save.Pays(i, 1);
        save.Gate = gate;
        var look = new Look(new Random((int)seed).NextDouble);
        var session = new Session(save, look, () => seed * 7919 + (uint)gate, () => 1000) { Controls = { Width = 390 }, OnlyRealm = realm };
        session.StartRun();
        return session;
    }

    /// <summary>You stand before these, and there is nothing else on the road.</summary>
    public static Session Fight(int gate, Realm realm, uint seed, params Foe[] foes)
    {
        var session = Set(gate, realm, seed);
        var stop = session.Run.Course.Items.OfType<Arena>().First();
        stop.Foes = foes.ToList();
        stop.More = new List<FoeMaker>();
        Clear(session.Run, stop);
        session.Run.You.D = stop.D - 0.05;
        return session;
    }

    /// <summary>Takes everything off the road.</summary>
    public static void Clear(Run run, Item but = null)
    {
        foreach (var i in run.Course.Items)
            i.Done = i != but;
        run.Course.Pits.Clear();
        run.Course.Decks.Clear();
    }
}
