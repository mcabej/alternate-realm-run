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
        readonly Dictionary<string, Stack<Puppet>> resting = new Dictionary<string, Stack<Puppet>>();
        readonly Dictionary<string, Material[]> dress = new Dictionary<string, Material[]>();
        readonly List<object> gone = new List<object>();
        readonly Material shadow;

        /// <summary>Whose model the hero wears, from Resources/Models.</summary>
        public string Hero = Roles.Hero.Name;

        string ModelOf(Role r) => r == Roles.Hero ? Hero : r.Name;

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
                if (!resting.ContainsKey(ModelOf(role)))
                    for (int i = 0; i < role.Many; i++)
                        Rest(Make(role));
        }

        Puppet Make(Role role)
        {
            string model = ModelOf(role);
            if (!dress.TryGetValue(model, out var set))
            {
                dress[model] = set = new[] { Materials.Of(role.Finish, model), shadow };
                set[0].enableInstancing = false; // Unity draws every skin by itself
            }
            return new Puppet(role, model, set, parent);
        }

        void Rest(Puppet p)
        {
            p.Show(false);
            Waiting(p.Model).Push(p);
        }

        Stack<Puppet> Waiting(string model)
        {
            if (!resting.TryGetValue(model, out var all))
                resting[model] = all = new Stack<Puppet>();
            return all;
        }

        public void Draw(List<Figure> cast, float dt)
        {
            foreach (var p in on.Values)
                p.Seen = false;
            foreach (var f in cast)
            {
                if (on.TryGetValue(f.Who, out var p) && p.Model != ModelOf(f.Role))
                {
                    Rest(p);
                    on.Remove(f.Who);
                    p = null;
                }
                if (p == null)
                {
                    var waiting = Waiting(ModelOf(f.Role));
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
            UnityEngine.Object.Destroy(shadow);
            foreach (var set in dress.Values)
                UnityEngine.Object.Destroy(set[0]);
        }
    }
}
