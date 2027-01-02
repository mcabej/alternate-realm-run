using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>A realm with nothing in it but everybody who may wait in it, one group after another and the king last.</summary>
sealed class EveryFight : Inside
{
    public EveryFight(Realm realm)
        : base(realm) { }

    protected override Course Build(Visit visit, Chance chance)
    {
        var course = new Course();
        var groups =
            from garrison in Kit.Garrisons
            from post in garrison.Posts
            from makers in post.Groups
            select (makers, post.Later.Concat(post.Last));
        double at = 40;
        foreach (var (makers, later) in groups)
        {
            course.Items.Add(
                new Arena
                {
                    D = at,
                    Foes = makers.Select((make, n) => make((n - 1) * 1.95, 3, visit.Gate.Tough)).ToList(),
                    More = later.ToList(),
                }
            );
            at += 20;
        }
        course.Items.Add(
            new Arena
            {
                D = at,
                Boss = true,
                Foes = new List<Foe> { Kit.King(0, 3.3, visit.Gate.Tough, visit.Gate.KingHp) },
                More = new List<FoeMaker>(),
            }
        );
        course.End = at;
        return course;
    }
}
