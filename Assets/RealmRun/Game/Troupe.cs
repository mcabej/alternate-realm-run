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
        readonly Dictionary<Role, Material[]> dress = new Dictionary<Role, Material[]>();
        readonly List<object> gone = new List<object>();
        readonly Material shadow;

        /// <summary>Who the hero looks like.</summary>
        public PersonRole Hero = Roles.Hero;

        Role Seen(Role r) => r == Roles.Hero ? Hero : r;

        public Troupe(Transform parent, ModelDrawer models)
        {
            this.parent = parent;
            this.models = models;
            shadow = Materials.Shadow();
            shadow.enableInstancing = false;
            Ready(new[] { Roles.Hero });
        }

        /// <summary>Makes as many of everybody as are often in sight at once.</summary>
        public void Ready(IEnumerable<Role> roles)
        {
            foreach (var role in roles)
                if (!resting.ContainsKey(role))
                    for (int i = 0; i < role.Many; i++)
                        Rest(Make(role));
        }

        Actor Make(Role role)
        {
            if (!dress.TryGetValue(role, out var set))
            {
                dress[role] = set = new[] { Materials.Of(role.Finish, role.Name), shadow };
                set[0].enableInstancing = false; // Unity draws every skin by itself
            }
            var doll = new Doll(role, set, parent);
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
                if (on.TryGetValue(f.Who, out var p) && p.Role != Seen(f.Role))
                {
                    Rest(p);
                    on.Remove(f.Who);
                    p = null;
                }
                if (p == null)
                {
                    var waiting = Waiting(Seen(f.Role));
                    p = waiting.Count > 0 ? waiting.Pop() : Make(Seen(f.Role));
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
            UnityEngine.Object.Destroy(shadow);
            foreach (var set in dress.Values)
                UnityEngine.Object.Destroy(set[0]);
        }
    }
}
