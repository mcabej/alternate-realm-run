using System;

namespace RealmRun
{
    /// <summary>One body of somebody you can see. It is lent to whoever is in sight, and every frame it takes on the pose of their Figure.</summary>
    abstract class Actor : IDisposable
    {
        public readonly Role Role;
        public bool Seen;

        protected readonly Doll Doll;

        /// <summary>Nobody had this body a frame ago, so there is nothing to go on from.</summary>
        protected bool Fresh { get; private set; } = true;

        protected Actor(Role role, Doll doll)
        {
            Role = role;
            Doll = doll;
        }

        public void Show(bool on)
        {
            Doll.Show(on);
            if (!on)
                Fresh = true;
        }

        /// <summary>dt: the seconds since the last frame, and 0 while nothing moves.</summary>
        public void Pose(Figure f, float dt, ModelDrawer models)
        {
            Bend(f, dt, models);
            Doll.Paint(f);
            Fresh = false;
        }

        /// <summary>Puts him where f is, with his bones the way f has them, and draws what he holds.</summary>
        protected abstract void Bend(Figure f, float dt, ModelDrawer models);

        public virtual void Dispose() => UnityEngine.Object.Destroy(Doll.Body);
    }
}
