using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Hands out puppets to whoever is in sight, and takes them back.</summary>
    public sealed class Troupe : IDisposable
    {
        readonly Transform parent;
        readonly ModelDrawer models;
        readonly Dictionary<object, Puppet> on = new Dictionary<object, Puppet>();
        readonly Dictionary<Role, Stack<Puppet>> resting = new Dictionary<Role, Stack<Puppet>>();
        readonly Dictionary<Role, Material[]> dress = new Dictionary<Role, Material[]>();
        readonly List<object> gone = new List<object>();
        readonly Material shadow;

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

        Puppet Make(Role role)
        {
            if (!dress.TryGetValue(role, out var set))
            {
                dress[role] = set = new[] { Materials.Of(role.Finish, role.Name), shadow };
                set[0].enableInstancing = false; // Unity draws every skin by itself
            }
            return new Puppet(role, set, parent);
        }

        void Rest(Puppet p)
        {
            p.Show(false);
            Waiting(p.Role).Push(p);
        }

        Stack<Puppet> Waiting(Role role)
        {
            if (!resting.TryGetValue(role, out var all))
                resting[role] = all = new Stack<Puppet>();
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
                    p = Waiting(f.Role).Count > 0 ? Waiting(f.Role).Pop() : Make(f.Role);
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
