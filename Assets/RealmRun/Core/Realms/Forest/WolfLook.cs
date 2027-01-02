using System;

namespace RealmRun
{
    /// <summary>It, and the line it will leap down.</summary>
    sealed class WolfLook : ItemLook<Wolf>
    {
        protected override void Draw(Look look, Pen pen, Run s, Wolf wolf)
        {
            bool springs = wolf.Hunt == Hunt.Crouching || wolf.Hunt == Hunt.Leaping;
            pen.At(wolf.X, wolf.Y, wolf.D, 0, wolf.Turn);
            double far = wolf.D - s.You.D + 1; // right up to your feet, however fast the gate is
            if (springs && far > 1)
            {
                pen.Home();
                var way = Swath.Floor(wolf.X, wolf.Y, wolf.D, 1.5, -far, -wolf.Turn);
                Eclipse.Lift(look, way, wolf.Hunt == Hunt.Crouching ? 0.4 + wolf.Since / Wolf.Crouch * 0.6 : 1, s.Time);
                Eclipse.DrawAlong(
                    look,
                    Swath.Floor(wolf.X, wolf.Y + 0.7, wolf.D, 1.3, -far, -wolf.Turn),
                    new Vec(-Math.Sin(wolf.Turn), 0.05, -Math.Cos(wolf.Turn)) * 5,
                    50,
                    s.Time,
                    1
                );
                pen.At(wolf.X, wolf.Y, wolf.D, 0, wolf.Turn);
            }
            var f = look.Enter(wolf, WolfBody.Wolf, pen.Base);
            f.Floor = wolf.Y;
            f.Aloft = wolf.Hunt == Hunt.Leaping;
            f.Eclipsed = springs ? 1 : 0;
            switch (wolf.Hunt)
            {
                case Hunt.Lurking:
                    f.Loop(WolfBody.Stalk, s.Time + wolf.Nerve * 9, 0.25);
                    break;
                case Hunt.Running:
                    f.Loop(WolfBody.Run, wolf.Since * Wolf.Gallop / WolfBody.Stride * WolfBody.Run.Length, 0.15);
                    break;
                case Hunt.Crouching:
                    f.Play(WolfBody.Jump, wolf.Since / Wolf.Crouch * WolfBody.Off, 0.15);
                    break;
                case Hunt.Leaping:
                    f.Play(WolfBody.Jump, Leapt(wolf.Since), 0.15);
                    break;
                case Hunt.Landed:
                    f.Play(WolfBody.Jump, Leapt(Wolf.Down + wolf.Since), 0.15);
                    break;
            }
        }

        // Where in the clip it is, so many seconds after it took off
        static double Leapt(double since) => WolfBody.Off + since / Wolf.Strike * (WolfBody.Bite - WolfBody.Off);
    }
}
