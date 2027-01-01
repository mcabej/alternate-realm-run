using System.Collections.Generic;
using static RealmRun.Maths;

namespace RealmRun
{
    /// <summary>Who is in sight this frame, and the clip each of them plays.</summary>
    public sealed partial class Look
    {
        /// <summary>Everybody in sight this frame.</summary>
        public readonly List<Figure> Cast = new List<Figure>();
        readonly List<Figure> spare = new List<Figure>();
        int used;

        internal Figure Enter(object who, Role role, Mat body, double size = 1)
        {
            if (used == spare.Count)
                spare.Add(new Figure());
            var f = spare[used++];
            f.Who = who;
            f.Role = role;
            f.Body = body;
            f.Size = size;
            f.Away = role == Role.Hero;
            f.AimLeft = f.AimRight = default;
            f.Left = f.Right = Part.None;
            f.Move = f.Arms = Clip.None;
            f.At = f.ArmsAt = 0;
            f.Cue = 0;
            f.Ease = 0.15;
            f.ArmsEase =
                f.Twist =
                f.Bow =
                f.Tinted =
                f.Heat =
                f.Gone =
                f.Grip =
                f.Side =
                f.Nod =
                f.Gaze =
                f.Sink =
                f.Rise =
                f.Aimed =
                f.Raised =
                f.HoldLeft =
                f.HoldRight =
                    0;
            f.EdgeRight = default;
            f.Near = f.Stuck = false;
            f.Planted = f.Aloft = f.Hidden = f.Other = f.TrailLeft = f.TrailRight = false;
            f.Trail = Palette.Steel;
            f.Beat = tick;
            f.Floor = -99;
            f.Long = 1;
            Cast.Add(f);
            return f;
        }

        static void Play(Figure f, Clip clip, double at, double ease)
        {
            f.Move = clip;
            f.At = Clamp(at, 0, Clips.LengthOf(clip));
            f.Ease = ease;
        }

        internal static void Loop(Figure f, Clip clip, double time, double ease) => Play(f, clip, time % Clips.LengthOf(clip), ease);

        static Vec Turned(Mat m, Vec v)
        {
            var o = m.Apply(0, 0, 0);
            return (m.Apply(v.X, v.Y, v.Z) - o).Normal;
        }
    }
}
