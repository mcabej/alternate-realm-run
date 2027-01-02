using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>Whoever plays the easiest gate again and again meets a trap he does not know in the first stretch of each run, until he knows them all.</summary>
static class NewFirst
{
    const double dt = 1 / 60.0;

    public static IEnumerable<string> Wrong(Realm realm)
    {
        var lessons = TrapLessons.All.Concat(DungeonLessons.All).ToArray();
        foreach (var lesson in lessons.Where(l => !Says(realm, l)))
            yield return $"{lesson.Taught.Name} never gives the tip it says it does, so the road would think nobody has met it";
        for (uint seed = 1; seed <= 40; seed++)
        {
            var told = new HashSet<string>();
            for (uint run = 0; run < lessons.Length; run++)
            {
                var first = realm.Kit.Rhythm.Write(new Chance(seed * 100 + run), told)[0];
                told.Add(lessons.Single(l => first.Contains(l.Taught)).Tip.Name);
            }
            if (told.Count != lessons.Length)
            {
                yield return $"after {lessons.Length} runs somebody has met {told.Count} of the {lessons.Length} traps in the first stretch (seed {seed})";
                yield break;
            }
        }
    }

    static bool Says(Realm realm, Lesson lesson)
    {
        var run = new Run(0, Weapon.Sword, 1, null, new OnePiece(realm, lesson.Taught, false));
        for (double clock = 0; run.You.D < run.Course.End && clock < 30; clock += dt)
        {
            run.Step(dt);
            run.Moment.Events.Clear();
            run.Health.Lives = run.Health.Max;
            if (run.Course.Items.Exists(i => i.AdviceFor(run) == lesson.Tip))
                return true;
        }
        return false;
    }
}
