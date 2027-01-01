using System;
using System.Collections.Generic;
using System.Linq;
using RealmRun;

/// <summary>A realm with one king in it and nothing else.</summary>
sealed class Den : Inside
{
    readonly Func<Foe> king;

    public Den(Func<Foe> king)
        : base(Realms.Behind(0)) => this.king = king;

    protected override Course Build(Visit visit, Chance chance)
    {
        var course = new Course { End = 30 };
        course.Items.Add(
            new Arena
            {
                D = 30,
                Boss = true,
                Foes = new List<Foe> { king() },
                More = new List<FoeMaker>(),
            }
        );
        return course;
    }
}
