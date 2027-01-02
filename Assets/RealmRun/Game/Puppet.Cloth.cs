using UnityEngine;

namespace RealmRun
{
    /// <summary>Step 5: cloth.</summary>
    sealed partial class Puppet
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
            public int Pushed; // in which turn of Drape it was last pushed
        }

        // ---------- 5. Cloth ----------
        // Three links to a strip, blown back by his own speed, kept off the legs and off the floor. When he lies down it settles around him as it was made, or it would never come to rest
        void Swing(Quaternion q, Vector3 hip, float dt, float lying, float floor)
        {
            if (cloths.Count == 0)
                return;
            for (int i = 0; i < 2; i++)
            {
                var l = (i == 0 ? legL : legR).Limb;
                places[i * 3] = l.A.position;
                places[i * 3 + 1] = l.B.position;
                places[i * 3 + 2] = l.C.position;
            }
            for (int i = 0; i < 2; i++)
            {
                var foot = (i == 0 ? legL : legR);
                Limit(i * 2, places[i * 3], places[i * 3 + 1], 0.125f * Doll.Thighs);
                Limit(i * 2 + 1, places[i * 3 + 1], places[i * 3 + 2], 0.15f); // with a calf and the top of a boot
                Limit(4 + i, places[i * 3 + 2], places[i * 3 + 2] + foot.Limb.C.rotation * foot.Ball * (1.5f * size), 0.12f);
                var arm = fists[i].Limb;
                Limit(
                    Arms + i,
                    Vector3.Lerp(arm.B.position, arm.C.position, 0.4f),
                    GripOf(fists[i]) + arm.C.rotation * fists[i].End * (0.05f * size),
                    0.07f
                );
            }
            void Limit(int i, Vector3 a, Vector3 b, float room)
            {
                var goes = b - a;
                limbs[i] = (a, goes, 1 / Mathf.Max(1e-6f, goes.sqrMagnitude), room * size);
            }
            Vector3 waist = hips.position,
                nape = neck.position;
            Vector3 moved = Fresh ? Vector3.zero : hip - lastHip;
            if (moved.magnitude > 3)
                moved = Vector3.zero;
            float h = Mathf.Clamp(dt, 0, 0.034f),
                beats = h * 60; // all below is tuned at 60 frames a second and has to swing the same on a screen that is faster or slower
            float keeps = Mathf.Pow(0.90f, beats) * h / swung,
                upper = 1 - Mathf.Pow(1 - 0.30f, beats),
                lower = 1 - Mathf.Pow(1 - 0.10f, beats);
            if (dt > 0)
                swung = Mathf.Max(h, 0.002f);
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
                if (Fresh)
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
                        c.Now[i] = p + Vector3.ClampMagnitude((p - last) * keeps, 0.3f * beats) + pull * (h * h);
                    }
                c.Now[0] = At(0);
                c.Frame = was;
                c.Way = outward;
                if (dt > 0 || Fresh)
                    for (int turns = 0; turns < 2; turns++)
                    for (int i = 1; i < 4; i++)
                    {
                        var p = c.Now[i];
                        p = Vector3.Lerp(p, c.Now[i - 1] + (At(i) - At(i - 1)), i == 1 ? upper : lower);
                        if (c.Body)
                            p = Off(p, outward, waist, nape, c.Room * size);
                        if (!c.Body)
                            p -= outward * Above(p, outward);
                        p = Clear(p, outward, 0, c);
                        p = Clear(p, outward, 3, c);
                        p = Vector3.Lerp(p, At(i), lying);
                        if (floor > -9)
                            p.y = Mathf.Max(p.y, floor + 0.03f);
                        c.Now[i] = c.Now[i - 1] + (p - c.Now[i - 1]).normalized * step;
                    }
            }
            if (dt > 0 || Fresh)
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

        float swung = 1 / 60f; // how long the frame was in which the cloth last swung

        /// <summary>A knee that points between two strips would come through the cloth there, although no strip is near it. So spots all over the cloth are kept off the legs as well, and the strips around such a spot go along with it.</summary>
        void Drape(float much)
        {
            foreach (var c in cloths)
                c.Pushed = -1;
            for (int turns = 0; turns < 3; turns++)
            {
                foreach (var (a, b) in panels)
                {
                    if (a.Pushed < turns - 1 && b.Pushed < turns - 1)
                        continue; // it lies as it did when it was last looked at
                    for (int over = 0; over <= 4; over++)
                        ways[over] = Vector3.Lerp(a.Way, b.Way, over * 0.25f).normalized;
                    for (int i = 0; i < 3; i++)
                    {
                        int near = Near(a.Now[i], a.Now[i + 1], b.Now[i], b.Now[i + 1]);
                        if (near == 0)
                            continue;
                        for (int down = 1; down <= 2; down++)
                        for (int over = 0; over <= 4; over++)
                        {
                            float v = down * 0.5f,
                                u = over * 0.25f;
                            var p = Between(Between(a.Now[i], a.Now[i + 1], v), Between(b.Now[i], b.Now[i + 1], v), u);
                            ref var way = ref ways[over];
                            float push = 0;
                            for (int limb = 0; limb < Arms; limb++)
                                if ((near & 1 << limb) != 0)
                                    push = Mathf.Max(push, Beneath(p, way, limb));
                            if (push <= 0 && near >> Arms != 0)
                                push = -Above(p, way); /* a leg goes before a hand */
                            push *= much;
                            if (push == 0)
                                continue;
                            a.Pushed = b.Pushed = turns;
                            var by = way * push;
                            if (i > 0)
                            {
                                a.Now[i] += by * ((1 - v) * (1 - u));
                                b.Now[i] += by * ((1 - v) * u);
                            }
                            a.Now[i + 1] += by * (v * (1 - u));
                            b.Now[i + 1] += by * (v * u);
                        }
                    }
                }
                foreach (var c in cloths)
                    if (c.Sheet && c.Pushed == turns)
                        for (int i = 1; i < 4; i++)
                            c.Now[i] = c.Now[i - 1] + (c.Now[i] - c.Now[i - 1]).normalized * (c.Step * size);
            }
        }

        static Vector3 Between(in Vector3 a, in Vector3 b, float at) =>
            new Vector3(a.x + (b.x - a.x) * at, a.y + (b.y - a.y) * at, a.z + (b.z - a.z) * at);

        /// <summary>The limbs a piece of cloth can touch, one bit to each. The others lie wholly above or below all four of its corners, with room for how far it may be pushed while it is looked at.</summary>
        int Near(in Vector3 a, in Vector3 b, in Vector3 c, in Vector3 d)
        {
            int near = 0;
            for (int i = 0; i < limbs.Length; i++)
            {
                ref var limb = ref limbs[i];
                float ta = Vector3.Dot(a - limb.from, limb.goes) * limb.over,
                    tb = Vector3.Dot(b - limb.from, limb.goes) * limb.over,
                    tc = Vector3.Dot(c - limb.from, limb.goes) * limb.over,
                    td = Vector3.Dot(d - limb.from, limb.goes) * limb.over,
                    room = 0.15f * size * Mathf.Sqrt(limb.over);
                bool above = ta < -room && tb < -room && tc < -room && td < -room,
                    below = ta > 1 + room && tb > 1 + room && tc > 1 + room && td > 1 + room;
                if (!above && !below)
                    near |= 1 << i;
            }
            return near;
        }

        readonly Vector3[] ways = new Vector3[5]; // which way is out, from the one strip to the other

        /// <summary>How far a spot on the cloth has to go out to lie on a leg. Nothing at the edge of the leg and more toward its middle, so the cloth never jumps.</summary>
        float Beneath(in Vector3 p, in Vector3 way, int bone)
        {
            ref var b = ref limbs[bone];
            float x = p.x - b.from.x,
                y = p.y - b.from.y,
                z = p.z - b.from.z,
                t = (x * b.goes.x + y * b.goes.y + z * b.goes.z) * b.over;
            // written out, since a coat asks this over a thousand times a frame
            if (t < 0 || t > 1)
                return 0;
            x -= b.goes.x * t;
            y -= b.goes.y * t;
            z -= b.goes.z * t;
            float along = x * way.x + y * way.y + z * way.z,
                room = b.room,
                left = room * room - (x * x + y * y + z * z - along * along);
            if (left <= 0 || along > 0 && along * along >= left)
                return 0;
            return Mathf.Sqrt(left) - along;
        }

        /// <summary>How far a spot on the cloth has to come in to lie under his hands and not go through them. Cloth that is much further in than that hangs on the other side of him and has nothing to do with this hand.</summary>
        float Above(in Vector3 p, in Vector3 way)
        {
            float by = Mathf.Max(Beneath(p, -way, Arms), Beneath(p, -way, Arms + 1));
            return Mathf.Max(0, Mathf.Min(by, 0.24f * size - by));
        }

        const int Arms = 6;
        readonly (Vector3 from, Vector3 goes, float over, float room)[] limbs = new (Vector3, Vector3, float, float)[Arms + 2]; // thigh and shin of either leg, both feet and then both hands with half a forearm. over: one over the square of how long it is

        readonly Vector3[] places = new Vector3[6]; // hip, knee and ankle, left and then right. Asked for once a frame: the cloth wants them thousands of times

        Vector3 Clear(Vector3 p, Vector3 outward, int leg, Cloth c)
        {
            Vector3 a = places[leg],
                k = places[leg + 1],
                f = places[leg + 2];
            float room = (c.Body ? 0.13f : c.Room) * size;
            // a skirt that is closed lies over a thigh that comes up; an open coat falls to either side of it
            if (c.Round)
            {
                var thigh = (k - a).normalized;
                var across = (places[0] - places[3]).normalized;
                if (Mathf.Abs(Vector3.Dot(outward, across)) < 0.95f)
                    outward = Vector3.ProjectOnPlane(outward, across); /* or the front slides off to the outside of the leg */
                var over = Vector3.ProjectOnPlane(outward, thigh);
                if (over.sqrMagnitude > 0.01f)
                    outward = over.normalized;
                room *= 0.85f;
            }
            return Off(Off(p, outward, a, k, room * Doll.Thighs), outward, k, f, room);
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
