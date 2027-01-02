using System;
using System.Linq;
using RealmRun;

/// <summary>The king of the stone hall, his guard broken in the middle of his leap. He does not fly, so your combo finds him on the floor, and there he dies.</summary>
static class MidLeap
{
    const double dt = 1 / 60.0,
        hop = 0.3; // as high as the blow that kills him may throw him

    public static void Check(Findings findings)
    {
        Check(findings, gate: 0, stage: 1); // the king of the first gate leaps in no other
        Check(findings, gate: 1, stage: 2);
    }

    static void Check(Findings findings, int gate, int stage)
    {
        var session = Stage.Set(gate, new StoneHall());
        var run = session.Run;
        run.Course.Items.RemoveAll(i => !(i is Arena a && a.Boss));
        run.Course.Pits.Clear();
        run.Course.Decks.Clear();
        run.You.D = run.Course.Items[0].D - 20;
        var king = ((Arena)run.Course.Items[0]).Foes[0];
        king.Stage = stage;
        for (int n = 0; n < 60 * 60 && session.Page == Page.Playing; n++)
        {
            run.Health.Lives = 50;
            double high = king.Y;
            bool whole = run.Fight?.Combo == null;
            if (!king.Dead)
                Fight(run, king, n);
            session.Frame(dt);
            bool broken = run.Fight?.Combo != null;
            if (whole && broken && high > 1)
                findings.Saw($"guard of the king of gate {gate} broken in his leap");
            if (broken && king.Y != 0)
                findings.Wrong("a king whose guard you broke in his leap hangs in the air");
            foreach (var f in session.Look.Cast.Where(f => f.Who == king && f.Beaten))
                if (f.Body.Apply(0, 0, 0).Y > hop)
                    findings.Wrong("a king killed in his leap is still up there when he is dead");
        }
        if (king.Dead)
            findings.Saw("king killed after his leap");
    }

    static void Fight(Run run, Foe king, int n)
    {
        if (run.Fight?.Combo != null)
        {
            if (n % 20 == 0)
                run.Flick('u');
        }
        else if (run.Fight != null && king.Y > 1.5 && king.Z < 5)
        {
            king.Hp = Math.Min(king.Hp, 0.5);
            king.Guard = 0.01;
            run.Tap();
        }
    }
}
