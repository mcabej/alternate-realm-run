namespace RealmRun
{
    /// <summary>He keeps behind his shield, whether he walks or waits.</summary>
    sealed class ShieldmanLook : ItemLook<Shieldman>
    {
        protected override void Draw(Cast cast, Pen pen, Run s, Shieldman man)
        {
            var o = cast.StanceOf<Walker>(man);
            o.GoTo(man.X, man.D, 1, cast.Time.Tick);
            o.Turn(s.You, man, cast.Time.Tick);
            pen.At(man.X, man.Y, man.D, 0, o.Face, -o.Sway);
            var f = cast.Stand(man, Roles.Shieldman, pen.Base, man.Y);
            f.Right = Parts.Cleaver;
            f.Gaze = 0.5;
            double t = s.Time + man.Nerve * 9;
            if (o.Walks)
            {
                o.Go(f, 1);
                f.Above(Clips.ReadyShield, t % Clips.ReadyShield.Length);
            }
            else
                f.OnGuard(Clips.ReadyShield, t, 0.2);
            f.Hold(true, new Vec(0.18, 1.05, 0.34), default);
            pen.Put(Parts.Shield, 0, 0.92, 0.46);
        }
    }
}
