using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealmRun
{
    /// <summary>
    /// One character. Bends its skeleton to a <see cref="Figure"/> every frame: the hips go where the figure's are, the feet and hands
    /// reach for theirs, and cloth swings after. Every model in Resources/Models has the same bone names, so one of these fits all.
    /// </summary>
    public sealed class Puppet
    {
        static readonly int tint = Shader.PropertyToID("_Tint"), over = Shader.PropertyToID("_Over"), more = Shader.PropertyToID("_More"), floorAt = Shader.PropertyToID("_Floor");
        const float Hip = 0.8f; // where the figure's hips are

        struct Joint { public Transform Bone; public Vector3 At; public Quaternion Turn; } // At and Turn: at rest, at size 1
        sealed class Limb { public Joint A, B, C; public Vector3 End, Pole; public float Up, Low; }
        sealed class Cloth { public Joint[] Bones; public Vector3[] Rest, Now, Was; public float Step; public Vector3 Out; }

        public readonly Role Role; public bool Seen;
        readonly GameObject body; readonly Transform root; readonly SkinnedMeshRenderer skin; readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Joint hips, spine, chest, neck, head; readonly Limb armL, armR, legL, legR; readonly List<Cloth> cloths = new List<Cloth>(); readonly Quaternion facing; readonly Vector3 thighs;
        Vector3 lastHip, edgeL, edgeR, tipL, tipR; bool fresh = true; float size = 1;

        public Puppet(Role role, Material[] materials, Transform parent)
        {
            Role = role; body = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Models/" + role), parent); body.name = role.ToString(); root = body.transform; root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            skin = body.GetComponentInChildren<SkinnedMeshRenderer>(); skin.sharedMaterials = materials; skin.shadowCastingMode = ShadowCastingMode.Off; skin.receiveShadows = false; skin.lightProbeUsage = LightProbeUsage.Off; skin.reflectionProbeUsage = ReflectionProbeUsage.Off; skin.quality = SkinQuality.Bone4; skin.updateWhenOffscreen = true;
            var bones = new Dictionary<string, Transform>(); foreach (var t in body.GetComponentsInChildren<Transform>()) bones[t.name] = t;
            Joint J(string n) => bones.TryGetValue(n, out var t) ? new Joint { Bone = t, At = t.position, Turn = t.rotation } : default;
            hips = J("hips"); spine = J("spine"); chest = J("chest"); neck = J("neck"); head = J("head");
            Vector3 left = J("thighL").At - J("thighR").At; left.y = 0; var forward = Vector3.Cross(Vector3.up, left.normalized); facing = Quaternion.LookRotation(forward, Vector3.up); thighs = (J("thighL").At + J("thighR").At) / 2;
            Limb Make(string a, string b, string c, string end, Vector3 pole) { var l = new Limb { A = J(a), B = J(b), C = J(c), End = J(end).At, Pole = pole }; l.Up = Vector3.Distance(l.A.At, l.B.At); l.Low = Vector3.Distance(l.B.At, l.End); return l; }
            armL = Make("armL", "foreL", "handL", "gripL", -forward); armR = Make("armR", "foreR", "handR", "gripR", -forward); legL = Make("thighL", "shinL", "footL", "footL", forward); legR = Make("thighR", "shinR", "footR", "footR", forward);
            foreach (var name in new[] { "F", "B", "L", "R", "FL", "FR", "SL", "SR", "BL", "BR" })
            {
                if (!bones.ContainsKey("tail" + name + "0")) continue; var c = new Cloth { Bones = new[] { J($"tail{name}0"), J($"tail{name}1"), J($"tail{name}2") }, Now = new Vector3[4], Was = new Vector3[4] };
                c.Rest = new[] { c.Bones[0].At, c.Bones[1].At, c.Bones[2].At, c.Bones[2].At * 2 - c.Bones[1].At }; c.Step = Vector3.Distance(c.Rest[0], c.Rest[1]); c.Out = c.Rest[1] - hips.At; c.Out.y = 0; c.Out.Normalize(); cloths.Add(c);
            }
        }

        public void Show(bool on) { if (body.activeSelf != on) body.SetActive(on); if (!on) fresh = true; }

        static Vector3 V(Vec v) => new Vector3((float)v.X, (float)v.Y, -(float)v.Z);
        static Quaternion From(Vector3 dir, Vector3 pole) => Quaternion.LookRotation(dir, pole);

        public void Pose(Figure f, float dt, ModelDrawer models)
        {
            size = (float)f.Size; root.localScale = Vector3.one * size; var m = ShapeDrawer.Flip(f.Body);
            Vector3 up = ((Vector3)m.GetColumn(1)).normalized, ahead = ((Vector3)m.GetColumn(2)).normalized * (f.Away ? 1 : -1), hip = m.MultiplyPoint3x4(new Vector3(0, Hip, 0));
            var turn = Quaternion.LookRotation(ahead, up); var q = turn * Quaternion.Inverse(facing);

            // The trunk: hips where the figure's are, then a bow and a turn shared out over the back
            hips.Bone.SetPositionAndRotation(hip + q * (hips.At - thighs) * size, q * hips.Turn); // his hip joints sit where the legs start
            Vector3 across = turn * Vector3.right; float bow = (float)f.Bow * Mathf.Rad2Deg, twist = -(float)f.Twist * Mathf.Rad2Deg * (f.Away ? -1 : 1) * -1;
            var half = Quaternion.AngleAxis(twist * 0.4f, up) * Quaternion.AngleAxis(bow * 0.5f, across); var full = Quaternion.AngleAxis(twist, up) * Quaternion.AngleAxis(bow, across);
            spine.Bone.rotation = half * q * spine.Turn; chest.Bone.rotation = full * q * chest.Turn;
            Vector3 level = new Vector3(ahead.x, 0, ahead.z); if (level.sqrMagnitude < 0.05f || up.y < 0.3f) level = ahead; // he keeps looking where he goes, however he leans
            var gaze = Quaternion.LookRotation(Vector3.Slerp(level.normalized, ahead, 0.25f), Vector3.Slerp(up.y < 0.3f ? up : Vector3.up, up, 0.4f)) * Quaternion.Inverse(facing); var held = full * q;
            if (neck.Bone != null) neck.Bone.rotation = Quaternion.Slerp(held, gaze, 0.45f) * neck.Turn; head.Bone.rotation = Quaternion.Slerp(held, gaze, 0.9f) * head.Turn;

            // Legs. A lifted foot points its toes
            Vector3 face = V(f.Face).normalized; float ankle = legL.C.At.y * size; Leg(legL, V(f.FootLeft), face, up, ankle, (float)f.Floor); Leg(legR, V(f.FootRight), face, up, ankle, (float)f.Floor);

            // Arms, then what they hold
            Vector3 back = full * -ahead; Vector3 leftOf = full * -across;
            Arm(armL, V(f.HandLeft), V(f.AimLeft), (back + leftOf * 0.55f - up * 0.75f).normalized, up, f, f.Left, ref tipL, ref edgeL, models); Arm(armR, V(f.HandRight), V(f.AimRight), (back - leftOf * 0.55f - up * 0.75f).normalized, up, f, f.Right, ref tipR, ref edgeR, models);

            Swing(q, hip, dt); fresh = false; lastHip = hip;
            Color wash = ShapeDrawer.ToColor(f.Tint); wash.a = (float)f.Tinted; block.SetVector(tint, Vector4.one); block.SetVector(over, wash); block.SetVector(more, new Vector4(0.6f, 0, (float)f.Gone)); block.SetFloat(floorAt, f.Floor < -9 || f.Gone > 0.5 ? -99 : (float)f.Floor); skin.SetPropertyBlock(block);
        }

        // Bends a limb of two bones so its end gets to the spot, with the joint towards the pole. Gives back which way the lower half points
        Vector3 Reach(Limb l, Vector3 to, Vector3 pole)
        {
            Vector3 from = l.A.Bone.position, way = to - from; float a = l.Up * size, b = l.Low * size, n = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.998f); way.Normalize(); pole = Vector3.ProjectOnPlane(pole, way).normalized; if (pole == Vector3.zero) pole = Vector3.up;
            float along = (n * n + a * a - b * b) / (2 * n), off = Mathf.Sqrt(Mathf.Max(0, a * a - along * along)); Vector3 joint = from + way * along + pole * off, end = from + way * n;
            l.A.Bone.rotation = From(joint - from, pole) * Quaternion.Inverse(From(l.B.At - l.A.At, l.Pole)) * l.A.Turn; l.B.Bone.rotation = From(end - joint, pole) * Quaternion.Inverse(From(l.End - l.B.At, l.Pole)) * l.B.Turn; return (end - joint).normalized;
        }

        void Leg(Limb l, Vector3 sole, Vector3 face, Vector3 up, float ankle, float floor)
        {
            Vector3 upright = Vector3.Dot(up, Vector3.up) > 0.4f ? Vector3.up : up; var shin = Reach(l, sole + upright * ankle, face); // on a wall, down is the wall
            float lifted = floor < -9 ? 0.6f : Mathf.Clamp01((sole.y - floor) / 0.35f); Vector3 toes = Vector3.ProjectOnPlane(face, upright).normalized, loose = Vector3.ProjectOnPlane(face, shin).normalized; loose = (loose + shin * 0.35f).normalized;
            var way = Vector3.Slerp(toes, loose, lifted * 0.8f); l.C.Bone.rotation = From(way, -shin) * Quaternion.Inverse(From(l.Pole, Vector3.up)) * l.C.Turn;
        }

        void Arm(Limb l, Vector3 hand, Vector3 aim, Vector3 pole, Vector3 up, Figure f, Part part, ref Vector3 tip, ref Vector3 edge, ModelDrawer models)
        {
            var fore = Reach(l, hand, pole); var side = aim == Vector3.zero ? Vector3.zero : Vector3.ProjectOnPlane(aim, fore); var follow = l.B.Bone.rotation * Quaternion.Inverse(l.B.Turn);
            if (side.magnitude > 0.25f) { var set = From(fore, side) * Quaternion.Inverse(From(l.End - l.B.At, -l.Pole)); l.B.Bone.rotation = Quaternion.Slerp(follow, set, 0.45f) * l.B.Turn; l.C.Bone.rotation = set * l.C.Turn; } else l.C.Bone.rotation = follow * l.C.Turn; // the thumb goes to the blade's side of the fist
            if (part == Part.None || aim == Vector3.zero) return;
            Vector3 grip = l.B.Bone.position + fore * (l.Low * size), now = aim.normalized, moved = Vector3.ProjectOnPlane(now - tip, now); tip = now; if (edge == Vector3.zero || fresh) edge = Vector3.up; // a moving blade leads with its edge
            edge = moved.magnitude > 0.06f ? moved.normalized : Vector3.Slerp(edge, up, 0.12f); var hold = Vector3.ProjectOnPlane(edge, now); if (hold.sqrMagnitude < 0.01f) hold = Vector3.ProjectOnPlane(Vector3.right, now);
            Color wash = ShapeDrawer.ToColor(f.Tint); wash.a = (float)(f.Tinted * 0.7);
            models.Add(part, Matrix4x4.TRS(grip, Quaternion.LookRotation(-now, hold), new Vector3(size, size, size * (float)f.Long)), wash, 1, (float)f.Heat, (float)f.Gone);
        }

        // Cloth: three links to a strip, blown back by his own speed, kept off the legs
        void Swing(Quaternion q, Vector3 hip, float dt)
        {
            if (cloths.Count == 0) return; Vector3 moved = fresh ? Vector3.zero : hip - lastHip; if (moved.magnitude > 3) moved = Vector3.zero; float h = Mathf.Clamp(dt, 0, 0.034f); Vector3 wind = dt > 0 ? Vector3.ClampMagnitude(-moved / dt, 30) * 0.75f : Vector3.zero;
            foreach (var c in cloths)
            {
                Vector3 At(int i) => hips.Bone.position + q * (c.Rest[i] - hips.At) * size; Vector3 outward = q * c.Out; float step = c.Step * size;
                if (fresh) for (int i = 0; i < 4; i++) c.Now[i] = c.Was[i] = At(i);
                else if (dt > 0) for (int i = 1; i < 4; i++)
                {
                    var p = c.Now[i] + moved; var last = c.Was[i] + moved; float flutter = Mathf.Sin(Time.time * 17 + i * 1.7f + c.Out.x * 5) * wind.magnitude * 0.22f; var pull = Vector3.down * 13 + wind + outward * flutter;
                    c.Was[i] = p; c.Now[i] = p + Vector3.ClampMagnitude((p - last) * 0.90f, 0.3f) + pull * (h * h);
                }
                c.Now[0] = At(0);
                for (int turns = 0; turns < 2; turns++) for (int i = 1; i < 4; i++)
                {
                    var p = c.Now[i]; p = Vector3.Lerp(p, c.Now[i - 1] + (At(i) - At(i - 1)), i == 1 ? 0.30f : 0.10f); p = Clear(p, outward, legL); p = Clear(p, outward, legR);
                    c.Now[i] = c.Now[i - 1] + (p - c.Now[i - 1]).normalized * step;
                }
                for (int i = 0; i < 3; i++) { Vector3 rest = q * (c.Rest[i + 1] - c.Rest[i]), now = c.Now[i + 1] - c.Now[i]; var b = c.Bones[i]; b.Bone.rotation = Quaternion.FromToRotation(rest, now) * q * b.Turn; if (i > 0) b.Bone.position = c.Now[i]; }
            }
        }

        Vector3 Clear(Vector3 p, Vector3 outward, Limb leg)
        {
            float room = 0.13f * size; Vector3 a = leg.A.Bone.position, k = leg.B.Bone.position, f = leg.C.Bone.position;
            foreach (var (s, e) in new[] { (a, k), (k, f) }) { var d = e - s; var near = s + d * Mathf.Clamp01(Vector3.Dot(p - s, d) / d.sqrMagnitude); var gap = p - near; float along = Vector3.Dot(gap, outward); if (gap.magnitude < room || along < 0 && Vector3.ProjectOnPlane(gap, outward).magnitude < room) p += outward * (room - along); }
            return p;
        }
    }

    /// <summary>Hands out puppets to whoever is in sight, and takes them back.</summary>
    public sealed class Troupe : IDisposable
    {
        readonly Transform parent; readonly ModelDrawer models; readonly Dictionary<object, Puppet> on = new Dictionary<object, Puppet>(); readonly Dictionary<Role, Stack<Puppet>> resting = new Dictionary<Role, Stack<Puppet>>(); readonly Dictionary<Role, Material[]> dress = new Dictionary<Role, Material[]>(); readonly List<object> gone = new List<object>(); readonly Material shadow;

        public Troupe(Transform parent, ModelDrawer models)
        {
            this.parent = parent; this.models = models; shadow = new Material(Resources.Load<Shader>("Shadow")); shadow.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance));
            foreach (Role r in Enum.GetValues(typeof(Role))) { resting[r] = new Stack<Puppet>(); for (int i = 0; i < (r == Role.Grunt ? 8 : r == Role.Blade ? 4 : r == Role.Twin ? 3 : r == Role.Hero || r == Role.King ? 1 : 2); i++) Rest(Make(r)); } // ready before the run, so nothing stutters
        }

        Puppet Make(Role r)
        {
            if (!dress.TryGetValue(r, out var set))
            {
                var m = new Material(Resources.Load<Material>("Figure")) { mainTexture = Resources.Load<Texture2D>("Textures/" + r), enableInstancing = false }; m.SetColor("_Shade", new Color(0.96f, 0.98f, 1.08f)); m.SetFloat("_Fire", 0.45f); ModelDrawer.Air(m); dress[r] = set = new[] { m, shadow };
            }
            return new Puppet(r, set, parent);
        }
        void Rest(Puppet p) { p.Show(false); resting[p.Role].Push(p); }

        public void Draw(List<Figure> cast, float dt)
        {
            foreach (var p in on.Values) p.Seen = false;
            foreach (var f in cast)
            {
                if (on.TryGetValue(f.Who, out var p) && p.Role != f.Role) { Rest(p); on.Remove(f.Who); p = null; }
                if (p == null) { p = resting[f.Role].Count > 0 ? resting[f.Role].Pop() : Make(f.Role); on[f.Who] = p; p.Show(true); }
                p.Seen = true; p.Pose(f, dt, models);
            }
            gone.Clear(); foreach (var pair in on) if (!pair.Value.Seen) gone.Add(pair.Key); foreach (var who in gone) { Rest(on[who]); on.Remove(who); }
        }

        public void Dispose() { UnityEngine.Object.Destroy(shadow); foreach (var set in dress.Values) UnityEngine.Object.Destroy(set[0]); }
    }
}
