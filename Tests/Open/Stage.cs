using System;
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
}
