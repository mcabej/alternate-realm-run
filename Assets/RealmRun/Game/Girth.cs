using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>How big somebody is round his middle, clothes and armour and all, and where that is now. An arm that came from a slimmer person's recording has to go round it. The import measures it (the girth bones).</summary>
    public sealed class Girth
    {
        public const int Rings = 4;

        /// <summary>How far up from the hips to the neck a ring lies, from 0 to 1.</summary>
        public static float HeightOf(int ring) => 0.15f + 0.2f * ring;

        readonly Transform hips,
            chest,
            neck;
        readonly Quaternion hipsRest,
            chestRest;
        readonly Vector2[] halves = new Vector2[Rings]; // from the spine to his side, and to his front

        public Girth(Dictionary<string, Transform> named, Quaternion facing)
        {
            hips = named["hips"];
            chest = named["chest"];
            neck = named["neck"];
            hipsRest = Quaternion.Inverse(hips.rotation) * facing;
            chestRest = Quaternion.Inverse(chest.rotation) * facing;
            for (int i = 0; i < Rings; i++)
            {
                var at = Vector3.Lerp(hips.position, neck.position, HeightOf(i));
                var corner = Quaternion.Inverse(facing) * (named["girth" + i].position - at);
                halves[i] = new Vector2(Mathf.Abs(corner.x), corner.z);
            }
        }

        /// <summary>The way out of his body for something that is this thick, or nothing if it is not in there. It leads forward rather than through his back.</summary>
        public Vector3 WayOut(Vector3 at, float thick, float size)
        {
            Vector3 from = hips.position,
                spine = neck.position - from;
            float up = Vector3.Dot(at - from, spine) / spine.sqrMagnitude,
                much = Mathf.Min(Mathf.Clamp01((up + 0.15f) / 0.15f), Mathf.Clamp01((1.05f - up) / 0.15f));
            if (much <= 0)
                return Vector3.zero;
            var turn = Quaternion.Slerp(hips.rotation * hipsRest, chest.rotation * chestRest, up);
            var p = Quaternion.Inverse(turn) * (at - from - spine * up) / size;
            float ring = Mathf.Clamp((up - HeightOf(0)) / (HeightOf(1) - HeightOf(0)), 0, Rings - 1.001f);
            var half = Vector2.Lerp(halves[(int)ring], halves[(int)ring + 1], ring - (int)ring) + Vector2.one * thick;
            float x = p.x / half.x,
                z = p.z / half.y,
                inside = 1 - Mathf.Sqrt(x * x + z * z);
            if (inside <= 0)
                return Vector3.zero;
            var way = new Vector3(x / half.x, 0, (z + 0.8f) / half.y).normalized;
            return turn * way * (inside * Mathf.Min(half.x, half.y) * much * size);
        }
    }
}
