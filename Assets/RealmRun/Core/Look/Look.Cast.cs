using System.Collections.Generic;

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
            f.Away = role == Roles.Hero;
            f.Clear();
            f.Beat = tick;
            Cast.Add(f);
            return f;
        }

        static Vec Turned(Mat m, Vec v)
        {
            var o = m.Apply(0, 0, 0);
            return (m.Apply(v.X, v.Y, v.Z) - o).Normal;
        }
    }
}
