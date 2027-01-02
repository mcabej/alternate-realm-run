using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>Whoever plays the easiest gate again and again meets a trap he does not know before the first fight of each run, until he knows them all.</summary>
static class NewFirst
{
    const double dt = 1 / 60.0;

    public static IEnumerable<string> Wrong(Realm realm)
    {
        var lessons = TrapLessons.All.Concat(DungeonLessons.All).ToArray();
        foreach (var lesson in lessons.Where(l => l.Tip == null || !Says(realm, l)))
            yield return $"{lesson.Taught.Name} does not say which tip it gives, or never gives it, so the road would think nobody has met it";
        foreach (var unknown in lessons.Where(l => l.Tip != null))
        {
            var save = new SaveData();
            foreach (var known in lessons.Where(l => l.Tip != null && l != unknown))
                save.Learn(known.Tip.Name);
            var kind = Trap(unknown);
            for (uint seed = 13; seed < 160000; seed += 7919) // small ones next to each other give the same luck
            {
                var course = new Run(0, Weapon.Sword, seed, save.MakeHunter(), realm).Course;
                if (course.Items.TakeWhile(i => !(i is Arena)).Any(i => i.GetType() == kind))
                    continue;
                yield return $"somebody who knows every trap but the {kind.Name} does not meet it before the first fight (seed {seed})";
                break;
            }
        }
    }

    // What the piece that teaches it has in it, besides the crowd
    static Type Trap(Lesson lesson)
    {
        var course = new Course();
        lesson.Taught.Make(new Layer(course, new Chance(1), false, 0, 1));
        return course.Items.First(i => !(i is Mob)).GetType();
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
