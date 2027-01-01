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
            shadow = new Material(Resources.Load<Shader>("Shadow"));
            shadow.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance));
            // ready before the run, so nothing stutters
            foreach (Role r in Enum.GetValues(typeof(Role)))
            {
                resting[r] = new Stack<Puppet>();
                for (
                    int i = 0;
                    i
                        < (
                            r == Role.Grunt ? 8
                            : r == Role.Blade ? 4
                            : r == Role.Twin ? 3
                            : r == Role.Hero || r == Role.King ? 1
                            : 2
                        );
                    i++
                )
                    Rest(Make(r));
            }
        }

        Puppet Make(Role r)
        {
            if (!dress.TryGetValue(r, out var set))
            {
                var m = new Material(Resources.Load<Material>("Figure"))
                {
                    mainTexture = Resources.Load<Texture2D>("Textures/" + r),
                    enableInstancing = false,
                };
                m.SetColor("_Shade", new Color(0.96f, 0.98f, 1.08f));
                m.SetFloat("_Fire", 0.45f);
                m.SetColor("_Edge", r == Role.Hero ? new Color(0.30f, 0.78f, 1.05f) : new Color(1.45f, 1.15f, 0.95f));
                m.SetFloat("_Lift", r == Role.Hero ? 1.3f : 2.4f); /* by night he is edged in ice and everybody else in bone */
                ModelDrawer.Air(m);
                dress[r] = set = new[] { m, shadow };
            }
            return new Puppet(r, set, parent);
        }

        void Rest(Puppet p)
        {
            p.Show(false);
            resting[p.Role].Push(p);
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
                    p = resting[f.Role].Count > 0 ? resting[f.Role].Pop() : Make(f.Role);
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
