using System;

namespace RealmRun
{
    /// <summary>It, and the line it will leap down.</summary>
    sealed class WolfLook : ItemLook<Wolf>
    {
        protected override void Draw(Cast cast, Pen pen, Run s, Wolf wolf)
        {
            bool springs = wolf.Hunt == Hunt.Crouching || wolf.Hunt == Hunt.Leaping;
            pen.At(wolf.X, wolf.Y, wolf.D, 0, wolf.Turn);
            if (springs)
            {
                double len = Math.Max(0, wolf.D - s.You.D) / Math.Cos(wolf.Turn) + 1;
                pen.Put(Parts.Strip, 0, 0.05, len / 2, 1.5, len, 1, -Math.PI / 2, 0, 0, Palette.Red, 0.8);
            }
            var f = cast.Enter(wolf, WolfBody.Wolf, pen.Base);
            f.Floor = wolf.Y;
            f.Aloft = wolf.Hunt == Hunt.Leaping;
            f.Heat = springs ? 1 : 0;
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
