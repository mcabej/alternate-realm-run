using System;
using System.Collections.Generic;
using RealmRun;

/// <summary>What you are told before a gap from side to side: jump it if you can, and take the wall if you cannot and there is one.</summary>
static class GapHints
{
    const string jump = "Jump the gap",
        wall = "Too wide. Jump, then push into a side wall to run on it";

    public static void Check(Findings findings, Realm open, Realm walled)
    {
        for (int gate = 0; gate < Tuning.Gates.Length; gate++)
        {
            double far = Tuning.Gates[gate].Speed * Tuning.JumpTime;
            foreach (double len in new[] { 6.5, 10, far - 0.1, far + 0.1, 19, 24 })
            {
                Expect(findings, gate, len, open, jump); // the builder leaves out whatever you cannot jump, so what is there you can
                Expect(findings, gate, len, walled, len <= far ? jump : wall);
            }
        }
    }

    static void Expect(Findings findings, int gate, double len, Realm realm, string words)
    {
        var session = Stage.Set(gate, realm);
        var course = session.Run.Course;
        course.Items.Clear();
        course.Decks.Clear();
        course.Pits.Clear();
        course.Pits.Add(
            new Pit
            {
                D = 150,
                From = -Tuning.HalfWidth,
                To = Tuning.HalfWidth,
                Len = len,
            }
        );
        var told = new HashSet<string>();
        while (session.Run.You.D < 150)
        {
            session.Frame(1 / 60.0);
            if (session.Hint != null)
                told.Add(session.Hint.Words);
        }
        foreach (string hint in new[] { jump, wall })
            if (told.Contains(hint) != (hint == words))
                findings.Wrong(
                    $"before a gap of {len:0.0} metres at gate {session.Run.Gate.Name}, {(realm.Walled ? "with" : "without")} walls, you are {(told.Contains(hint) ? "" : "not ")}told: {hint}"
                );
    }
}
