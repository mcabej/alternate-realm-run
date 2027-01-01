using UnityEngine;

namespace RealmRun
{
    /// <summary>Step 5: cloth.</summary>
    public sealed partial class Puppet
    {
        sealed class Cloth
        {
            public Transform On;
            public Quaternion OnTurn;
            public Vector3 OnAt;
            public bool Body,
                Round,
                Sheet;
            public Quaternion Frame;
            public Vector3 Way;
            public float Room;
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
                // Tails go by the hips as the clip left them. What hangs higher up goes by the head or the chest it hangs from
                var was = c.Body ? c.On.rotation * Quaternion.Inverse(c.OnTurn) : q;
                Vector3 from = c.Body ? c.On.position : hip,
                    at = c.Body ? c.OnAt : hipsAt;
                Vector3 At(int i) => from + was * (c.Rest[i] - at) * size;
                Vector3 outward = (c.Body ? chest.rotation * Quaternion.Inverse(chestTurn) : q) * c.Out;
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
                c.Frame = was;
                c.Way = outward;
                if (dt > 0 || fresh)
                    for (int turns = 0; turns < 2; turns++)
                    for (int i = 1; i < 4; i++)
                    {
                        var p = c.Now[i];
                        p = Vector3.Lerp(p, c.Now[i - 1] + (At(i) - At(i - 1)), i == 1 ? 0.30f : 0.10f);
                        if (c.Body)
                            p = Off(p, outward, hips.position, neck.position, c.Room * size);
                        p = Clear(p, outward, legL.Limb, c);
                        p = Clear(p, outward, legR.Limb, c);
                        p = Vector3.Lerp(p, At(i), lying);
                        if (floor > -9)
                            p.y = Mathf.Max(p.y, floor + 0.03f);
                        c.Now[i] = c.Now[i - 1] + (p - c.Now[i - 1]).normalized * step;
                    }
            }
            if (dt > 0 || fresh)
                Drape(1 - lying);
            foreach (var c in cloths)
                for (int i = 0; i < 3; i++)
                {
                    var was = c.Frame;
                    Vector3 rest = was * (c.Rest[i + 1] - c.Rest[i]),
                        now = c.Now[i + 1] - c.Now[i];
                    var b = c.Bones[i];
                    b.rotation = Quaternion.FromToRotation(rest, now) * was * c.Turn[i];
                    if (i > 0)
                        b.position = c.Now[i];
                }
        }

        /// <summary>A knee that points between two strips would come through the cloth there, although no strip is near it. So spots all over the cloth are kept off the legs as well, and the strips around such a spot go along with it.</summary>
        void Drape(float much)
        {
            for (int turns = 0; turns < 3; turns++)
            {
                foreach (var (a, b) in panels)
                    for (int i = 0; i < 3; i++)
                    for (int down = 1; down <= 2; down++)
                    for (int over = 0; over <= 4; over++)
                    {
                        float v = down * 0.5f,
                            u = over * 0.25f;
                        var p = Vector3.Lerp(Vector3.Lerp(a.Now[i], a.Now[i + 1], v), Vector3.Lerp(b.Now[i], b.Now[i + 1], v), u);
                        var way = Vector3.Lerp(a.Way, b.Way, u).normalized;
                        float push =
                            Mathf.Max(
                                Mathf.Max(
                                    Beneath(p, way, legL.Limb.A.position, legL.Limb.B.position),
                                    Beneath(p, way, legL.Limb.B.position, legL.Limb.C.position)
                                ),
                                Mathf.Max(
                                    Beneath(p, way, legR.Limb.A.position, legR.Limb.B.position),
                                    Beneath(p, way, legR.Limb.B.position, legR.Limb.C.position)
                                )
                            ) * much;
                        if (push <= 0)
                            continue;
                        var by = way * push;
                        if (i > 0)
                        {
                            a.Now[i] += by * ((1 - v) * (1 - u));
                            b.Now[i] += by * ((1 - v) * u);
                        }
                        a.Now[i + 1] += by * (v * (1 - u));
                        b.Now[i + 1] += by * (v * u);
                    }
                foreach (var c in cloths)
                    if (c.Sheet)
                        for (int i = 1; i < 4; i++)
                            c.Now[i] = c.Now[i - 1] + (c.Now[i] - c.Now[i - 1]).normalized * (c.Step * size);
            }
        }

        /// <summary>How far a spot on the cloth has to go out to lie on a leg. Nothing at the edge of the leg and more toward its middle, so the cloth never jumps.</summary>
        float Beneath(Vector3 p, Vector3 way, Vector3 s, Vector3 e)
        {
            float room = 0.125f * size;
            var d = e - s;
            float t = Vector3.Dot(p - s, d) / d.sqrMagnitude;
            if (t < 0 || t > 1)
                return 0;
            var gap = p - (s + d * t);
            float along = Vector3.Dot(gap, way),
                beside = (gap - way * along).magnitude;
            return beside >= room ? 0 : Mathf.Max(0, Mathf.Sqrt(room * room - beside * beside) - along);
        }

        Vector3 Clear(Vector3 p, Vector3 outward, Limb leg, Cloth c)
        {
            Vector3 a = leg.A.position,
                k = leg.B.position,
                f = leg.C.position;
            float room = (c.Body ? 0.13f : c.Room) * size;
            // a skirt that is closed lies over a thigh that comes up; an open coat falls to either side of it
            if (c.Round)
            {
                var thigh = (k - a).normalized;
                var across = (legL.Limb.A.position - legR.Limb.A.position).normalized;
                if (Mathf.Abs(Vector3.Dot(outward, across)) < 0.95f)
                    outward = Vector3.ProjectOnPlane(outward, across); /* or the front slides off to the outside of the leg */
                var over = Vector3.ProjectOnPlane(outward, thigh);
                if (over.sqrMagnitude > 0.01f)
                    outward = over.normalized;
                room *= 0.85f;
            }
            return Off(Off(p, outward, a, k, room), outward, k, f, room);
        }

        // how far it is from a line
        static float Off(Vector3 p, Vector3 s, Vector3 e)
        {
            var d = e - s;
            return (p - (s + d * Mathf.Clamp01(Vector3.Dot(p - s, d) / d.sqrMagnitude))).magnitude;
        }

        Vector3 Off(Vector3 p, Vector3 outward, Vector3 s, Vector3 e, float room)
        {
            var d = e - s;
            var gap = p - (s + d * Mathf.Clamp01(Vector3.Dot(p - s, d) / d.sqrMagnitude));
            float along = Vector3.Dot(gap, outward);
            return gap.magnitude < room || along < 0 && Vector3.ProjectOnPlane(gap, outward).magnitude < room
                ? p + outward * (room - along)
                : p;
        }
    }
}
