using RealmRun;

/// <summary>Its wings raise dust from the road below it.</summary>
sealed class JayLook : ItemLook<Jay>
{
    protected override void Draw(Cast cast, Pen pen, Run s, Jay jay)
    {
        pen.At(jay.X, jay.Y, jay.D);
        var f = cast.Enter(jay, Flyers.Jay, pen.Base);
        f.Aloft = true;
        f.Loop(Flyers.Flap, s.Time, 0.2);
    }

    protected override void Stir(Cast cast, Debris debris, CameraWork camera, Run s, Jay jay) => debris.Dust(jay.X, 0, jay.D, 1);
}
