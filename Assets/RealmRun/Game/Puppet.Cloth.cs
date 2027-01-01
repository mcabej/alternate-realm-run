using UnityEngine;

namespace RealmRun
{
    /// <summary>Step 5: cloth.</summary>
    public sealed partial class Puppet
    {
        sealed class Cloth
        {
            public Transform[] Bones;
            public Quaternion[] Turn;
            public Vector3[] Rest,
                Now,
                Was;
            public float Step;
            public Vector3 Out;
        }

        // ---------- 5. Cloth ----------
        // Three links to a strip, blown back by his own speed, kept off the legs and off the floor. When he lies down it settles around him as it was made, or it would never come to rest
        void Swing(Quaternion q, Vector3 hip, float dt, float lying, float floor)
        {
            if (cloths.Count == 0)
                return;
            Vector3 moved = fresh ? Vector3.zero : hip - lastHip;
            if (moved.magnitude > 3)
                moved = Vector3.zero;
            float h = Mathf.Clamp(dt, 0, 0.034f);
            Vector3 wind = dt > 0 ? Vector3.ClampMagnitude(-moved / dt, 30) * 0.75f : Vector3.zero;
            foreach (var c in cloths)
            {
                Vector3 At(int i) => hip + q * (c.Rest[i] - hipsAt) * size;
                Vector3 outward = q * c.Out;
                float step = c.Step * size;
                if (fresh)
                    for (int i = 0; i < 4; i++)
                        c.Now[i] = c.Was[i] = At(i);
                else if (dt > 0)
                    for (int i = 1; i < 4; i++)
                    {
                        var p = c.Now[i] + moved;
                        var last = c.Was[i] + moved;
                        float flutter = Mathf.Sin(Time.time * 17 + i * 1.7f + c.Out.x * 5) * wind.magnitude * 0.22f;
                        var pull = Vector3.down * (13 * (1 - lying)) + wind + outward * flutter;
                        c.Was[i] = p;
                        c.Now[i] = p + Vector3.ClampMagnitude((p - last) * 0.90f, 0.3f) + pull * (h * h);
                    }
                c.Now[0] = At(0);
                if (dt > 0 || fresh)
                    for (int turns = 0; turns < 2; turns++)
                    for (int i = 1; i < 4; i++)
                    {
                        var p = c.Now[i];
                        p = Vector3.Lerp(p, c.Now[i - 1] + (At(i) - At(i - 1)), i == 1 ? 0.30f : 0.10f);
                        p = Clear(p, outward, legL.Limb);
                        p = Clear(p, outward, legR.Limb);
                        p = Vector3.Lerp(p, At(i), lying);
                        if (floor > -9)
                            p.y = Mathf.Max(p.y, floor + 0.03f);
                        c.Now[i] = c.Now[i - 1] + (p - c.Now[i - 1]).normalized * step;
                    }
                for (int i = 0; i < 3; i++)
                {
                    Vector3 rest = q * (c.Rest[i + 1] - c.Rest[i]),
                        now = c.Now[i + 1] - c.Now[i];
                    var b = c.Bones[i];
                    b.rotation = Quaternion.FromToRotation(rest, now) * q * c.Turn[i];
                    if (i > 0)
                        b.position = c.Now[i];
                }
            }
        }

        Vector3 Clear(Vector3 p, Vector3 outward, Limb leg)
        {
            Vector3 a = leg.A.position,
                k = leg.B.position,
                f = leg.C.position;
            return Off(Off(p, outward, a, k), outward, k, f);
        }

        Vector3 Off(Vector3 p, Vector3 outward, Vector3 s, Vector3 e)
        {
            float room = 0.13f * size;
            var d = e - s;
            var gap = p - (s + d * Mathf.Clamp01(Vector3.Dot(p - s, d) / d.sqrMagnitude));
            float along = Vector3.Dot(gap, outward);
            return gap.magnitude < room || along < 0 && Vector3.ProjectOnPlane(gap, outward).magnitude < room
                ? p + outward * (room - along)
                : p;
        }
    }
}
