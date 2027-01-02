using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Measures somebody round his middle, clothes and armour and all, and leaves what it finds on his skeleton for <see cref="Girth"/>: each ring is one spot that lies as far to the side as he is wide there and as far ahead as he is deep.</summary>
    public static class Tape
    {
        /// <summary>The bones of his trunk. Only what follows one of them is his middle.</summary>
        public static readonly string[] Trunk = { "hips", "spine", "chest" };

        /// <summary>named: his bones, as he was modelled. points: of whatever follows his trunk.</summary>
        public static void Measure(Dictionary<string, Transform> named, List<Vector3> points)
        {
            Vector3 left = named["thighL"].position - named["thighR"].position,
                low = named["hips"].position,
                high = named["neck"].position;
            left.y = 0;
            left.Normalize();
            var forward = Vector3.Cross(Vector3.up, left);
            var spots = points.ConvertAll(point => // to the side, up from hips to neck, ahead
            {
                var p = point - low;
                float up = p.y / (high.y - low.y);
                p -= (high - low) * up;
                return new Vector3(Mathf.Abs(Vector3.Dot(p, left)), up, Vector3.Dot(p, forward));
            });
            for (int i = 0; i < Girth.Rings; i++)
            {
                List<float> wide = new List<float>(),
                    deep = new List<float>();
                foreach (var p in spots)
                    if (Mathf.Abs(p.y - Girth.HeightOf(i)) < 0.12f)
                    {
                        if (Mathf.Abs(p.z) < 0.08f)
                            wide.Add(p.x);
                        if (p.x < 0.07f)
                            deep.Add(p.z);
                    }
                float Most(List<float> of, float none)
                {
                    of.Sort();
                    return of.Count < 4 ? none : Mathf.Max(0.05f, of[of.Count * 95 / 100]); // the odd buckle does not count
                }
                if (!named.TryGetValue("girth" + i, out var ring))
                {
                    named["girth" + i] = ring = new GameObject("girth" + i).transform;
                    ring.SetParent(named["chest"], false);
                }
                ring.position = Vector3.Lerp(low, high, Girth.HeightOf(i)) + left * Most(wide, 0.14f) + forward * Most(deep, 0.11f);
            }
        }
    }
}
