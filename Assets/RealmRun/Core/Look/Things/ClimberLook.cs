using System;

namespace RealmRun
{
    /// <summary>He climbs the wall and turns to look at you, and scrambles once he has seen you.</summary>
    sealed class ClimberLook : ItemLook<Climber>
    {
        protected override void Draw(Look look, Pen pen, Run s, Climber man)
        {
            int side = Math.Sign(man.X);
            pen.At(Look.ToWall(man.X) - side * 0.5, man.Y - 0.75, man.D, 0, side * 1.25);
            var f = look.Enter(man, Role.Climber, pen.Base);
            Look.Loop(f, Clip.Climb, s.Time * (!s.Course.Asleep && man.Alert ? 2 : 1.2) + man.Nerve * 9, 0.2);
            f.Bow = -0.7;
            f.Nod = -0.5; // he is made with a hunch, and the clip bends him once more
        }
    }
}
