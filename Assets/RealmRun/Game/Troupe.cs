using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Hands out bodies to whoever is in sight, and takes them back.</summary>
    sealed class Troupe : IDisposable
    {
        readonly Transform parent;
        readonly ModelDrawer models;
        readonly Dictionary<object, Actor> on = new Dictionary<object, Actor>();
        readonly Dictionary<Role, Stack<Actor>> resting = new Dictionary<Role, Stack<Actor>>();
        readonly Dictionary<string, Material> dress = new Dictionary<string, Material>();
        readonly List<object> gone = new List<object>();
        readonly Material shadow;
        readonly Rack rack = new Rack();
        Suit suit; // what the hero wears
        int worn = -1;
        float made,
            took; // when that was put together, and how many seconds it took

        public Troupe(Transform parent, ModelDrawer models)
        {
            this.parent = parent;
            this.models = models;
            shadow = Materials.Shadow();
            shadow.enableInstancing = false;
        }

        /// <summary>Makes as many of everybody as are often in sight at once.</summary>
        public void Ready(IEnumerable<Role> roles)
        {
            foreach (var role in roles)
                if (!resting.ContainsKey(role))
                    for (int i = 0; i < role.Many; i++)
                        Rest(Make(role));
        }

        /// <summary>What the hero looks like from now on. version: another number whenever that is different from before.</summary>
        public void Wear(Looks looks, int version)
        {
            if (worn == version)
                return;
            if (suit != null && suit.Alter(looks))
            {
                worn = version;
                return;
            }
            float now = Time.realtimeSinceStartup;
            if (now < made + took * 3) // a finger on a slider asks for another body in every frame, and a slow phone cannot give him that
                return;
            worn = version;
            gone.Clear();
            foreach (var p in Waiting(Roles.Hero))
                p.Dispose();
            resting.Remove(Roles.Hero);
            foreach (var pair in on)
                if (pair.Value.Role == Roles.Hero)
                    gone.Add(pair.Key);
            foreach (var who in gone)
            {
                on[who].Dispose();
                on.Remove(who);
            }
            gone.Clear();
            string before = suit?.Pictures[1];
            suit?.Dispose();
            suit = new Suit(looks, rack, parent);
            if (before != null && before != suit.Pictures[1])
                Undress(before);
            Ready(new[] { Roles.Hero });
            made = Time.realtimeSinceStartup;
            took = made - now;
        }

        /// <summary>From the floor to the middle of the hero's head, in metres.</summary>
        public float HeadHeight => suit.Head.y;

        /// <summary>The hero sits for his picture.</summary>
        public void Sit(Portrait portrait) => portrait.Take(suit, worn);

        Material Cloth(Role role, string picture)
        {
            if (!dress.TryGetValue(picture, out var m))
            {
                dress[picture] = m = Materials.Of(role.Finish, picture);
                m.enableInstancing = false; // Unity draws every skin by itself
            }
            return m;
        }

        // The picture of an outfit is big, and nobody else wears it
        void Undress(string picture)
        {
            if (!dress.Remove(picture, out var m))
                return;
            Resources.UnloadAsset(m.mainTexture);
            UnityEngine.Object.Destroy(m);
        }

        Actor Make(Role role)
        {
            var doll =
                role == Roles.Hero
                    ? new Doll(suit, new[] { Cloth(role, suit.Pictures[0]), Cloth(role, suit.Pictures[1]), shadow }, parent)
                    : new Doll(role, new[] { Cloth(role, role.Name), shadow }, parent);
            return role switch
            {
                PersonRole person => new Puppet(person, doll),
                BeastRole beast => new Beast(beast, doll),
                _ => throw new NotSupportedException($"Nobody knows how to move a {role.GetType().Name}"),
            };
        }

        void Rest(Actor p)
        {
            p.Show(false);
            Waiting(p.Role).Push(p);
        }

        Stack<Actor> Waiting(Role role)
        {
            if (!resting.TryGetValue(role, out var all))
                resting[role] = all = new Stack<Actor>();
            return all;
        }

        public void Draw(List<Figure> cast, float dt)
        {
            foreach (var p in on.Values)
                p.Seen = false;
            foreach (var f in cast)
            {
                if (on.TryGetValue(f.Who, out var p) && p.Role != f.Role)
                {
                    Rest(p);
                    on.Remove(f.Who);
                    p = null;
                }
                if (p == null)
                {
                    var waiting = Waiting(f.Role);
                    p = waiting.Count > 0 ? waiting.Pop() : Make(f.Role);
                    on[f.Who] = p;
                    p.Show(true);
                }
                p.Seen = true;
                p.Pose(f, dt, models);
            }
            gone.Clear();
            foreach (var pair in on)
                if (!pair.Value.Seen)
                    gone.Add(pair.Key);
            foreach (var who in gone)
            {
                Rest(on[who]);
                on.Remove(who);
            }
        }

        public void Dispose()
        {
            foreach (var p in on.Values)
                p.Dispose();
            foreach (var pile in resting.Values)
            foreach (var p in pile)
                p.Dispose();
            suit?.Dispose();
            UnityEngine.Object.Destroy(shadow);
            foreach (var m in dress.Values)
                UnityEngine.Object.Destroy(m);
        }
    }
}
