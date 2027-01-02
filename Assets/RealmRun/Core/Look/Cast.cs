using System.Collections.Generic;

namespace RealmRun
{
    /// <summary>Who is in sight this frame, the clip each of them plays, and how he stood until now.</summary>
    sealed class Cast
    {
        /// <summary>Everybody in sight this frame.</summary>
        public readonly List<Figure> Figures = new List<Figure>();
        readonly Figures<Person> people = new Figures<Person>();
        readonly Figures<Animal> beasts = new Figures<Animal>();
        readonly Dictionary<object, Stance> stances = new Dictionary<object, Stance>();

        public FrameTime Time { get; private set; }

        /// <summary>A new frame, with nobody in sight yet.</summary>
        public void Begin(FrameTime time)
        {
            Time = time;
            people.Free();
            beasts.Free();
            Figures.Clear();
        }

        /// <summary>Another run, and nobody in it has been seen before.</summary>
        public void Forget() => stances.Clear();

        /// <summary>What his look has to know of him from one frame to the next. It is new when he comes into sight.</summary>
        public T StanceOf<T>(object who)
            where T : Stance, new()
        {
            if (!stances.TryGetValue(who, out var stance))
                stances[who] = stance = new T();
            return (T)stance;
        }

        /// <summary>body: the spot he stands on.</summary>
        public Person Enter(object who, PersonRole role, Mat body, double size = 1)
        {
            var f = people.Next();
            f.Away = role == Roles.Hero;
            return Enter(f, who, role, body, size);
        }

        public Figure Enter(object who, Role role, Mat body, double size = 1) =>
            role is PersonRole person ? Enter(who, person, body, size) : Enter(beasts.Next(), who, role, body, size);

        /// <summary>With both feet on the floor.</summary>
        public Person Stand(object who, PersonRole role, Mat body, double floor)
        {
            var f = Enter(who, role, body);
            f.Floor = floor;
            f.Planted = true;
            return f;
        }

        T Enter<T>(T f, object who, Role role, Mat body, double size)
            where T : Figure
        {
            f.Who = who;
            f.Role = role;
            f.Body = body;
            f.Size = size;
            f.Beat = Time.Tick;
            Figures.Add(f);
            return f;
        }
    }
}
