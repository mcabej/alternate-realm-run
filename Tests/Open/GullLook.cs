using RealmRun;

sealed class GullLook : ItemLook<Gull>
{
    protected override void Draw(Look look, Pen pen, Run s, Gull gull)
    {
        pen.At(gull.X, gull.Y, gull.D);
        var f = look.Enter(gull, Flyers.Gull, pen.Base);
        f.Floor = s.Course.FloorAt(gull.X, gull.D);
        f.Aloft = true;
        f.Loop(Flyers.Flap, s.Time, 0.2);
    }
}
