using System;
using System.Linq;
using System.Threading.Tasks;
using RealmRun;

/// <summary>
/// Every king, in every one of his stages, against somebody who only stands there, somebody who fights well and somebody who breaks his guard
/// in the middle of a leap, until he lies there beaten, at 60 and at 120 frames a second. However the blows follow on from each other, his
/// clips, his height, his attacks from afar and his fall may not jump from one frame to the next, and what glints before a blow is off the
/// floor. A blow of one on four legs does not land before his clip is there, unless you parry it, it is a wave, he could hardly
/// start it in time or your combo throws him back. How fast he moves up close is not looked at.
/// dotnet run -c Release
/// </summary>
static class MotionTest
{
    const double seconds = 75,
        lies = 3; // seconds he is looked at once he is beaten
    static readonly Findings findings = new Findings();

    static int Main()
    {
        var plays =
            from realm in Realms.All
            from stage in Enumerable.Range(0, realm.Kit.King(0, 0, 1).Stages)
            from gate in Enumerable.Range(0, Tuning.Gates.Length)
            from rival in new Func<int, Rival>[] { _ => new Idler(), seed => new Regular(seed), _ => new Spoiler() }
            from rate in new[] { 60, 120 }
            select (realm, stage, gate, rival, rate);
        Parallel.ForEach(plays, p => Play(p.realm, p.stage, p.gate, p.rival(p.gate), 1.0 / p.rate));
        findings.Expect(
            Realms
                .All.Select(r => r.Kit.King(0, 0, 1).Name)
                .SelectMany(n =>
                    new[] { $"{n}'s guard broken in his leap", $"{n} glinted", $"{n} drew back for a wave", $"{n} was beaten" }
                )
                .Concat(
                    new[] { "Alpha leapt twice running", "Alpha came down out of a leap", "Alpha landed a blow on time", "Alpha lay still" }
                )
                .ToArray()
        );
        Console.WriteLine(findings.Wrongs == 0 ? "all well" : $"{findings.Wrongs} things are wrong");
        return findings.Wrongs == 0 ? 0 : 1;
    }

    static void Play(Realm realm, int stage, int gate, Rival rival, double dt)
    {
        var run = new Run(gate, Weapon.Sword, (uint)gate + 1, null, realm);
        var stop = run.Course.Items.OfType<Arena>().Last(a => a.Boss);
        foreach (var i in run.Course.Items)
            i.Done = i != stop;
        run.Course.Pits.Clear();
        run.Course.Decks.Clear();
        run.You.D = stop.D - 0.05;
        while (run.Fight == null)
            run.Step(dt);
        var king = run.Fight.Boss;
        king.Stage = stage;
        king.Hp = king.MaxHp * (king.Stages - stage) / king.Stages;
        var look = new Look(new Random(gate).NextDouble);
        var steady = new Steady(king, findings, dt);
        for (double clock = 0, lain = 0; clock < seconds && lain < lies; clock += dt, lain += king.Dead ? dt : 0)
        {
            run.Health.Lives = 50;
            if (run.Active && run.Fight != null)
                rival.Play(run, king, clock);
            run.Step(dt);
            foreach (var e in run.Moment.Events)
                look.Seen(run, e);
            run.Moment.Events.Clear();
            look.Draw(run, dt);
            steady.See(run, look);
        }
    }
}
