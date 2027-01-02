using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Who is in sight this frame, and the clip each of them plays.</summary>
    public sealed partial class Look
    {
        /// <summary>Everybody in sight this frame.</summary>
        public readonly List<Figure> Cast = new List<Figure>();
        readonly Figures<Person> people = new Figures<Person>();
        readonly Figures<Animal> beasts = new Figures<Animal>();

        internal Person Enter(object who, PersonRole role, Mat body, double size = 1)
        {
            var f = people.Next();
            f.Away = role == Roles.Hero;
            return Enter(f, who, role, body, size);
        }

        internal Figure Enter(object who, Role role, Mat body, double size = 1) =>
            role is PersonRole person ? Enter(who, person, body, size) : Enter(beasts.Next(), who, role, body, size);

        T Enter<T>(T f, object who, Role role, Mat body, double size)
            where T : Figure
        {
            f.Who = who;
            f.Role = role;
            f.Body = body;
            f.Size = size;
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
