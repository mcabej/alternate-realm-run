using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace RealmRun
{
    /// <summary>
    /// One character. Every frame it plays the clip its <see cref="Figure"/> asks for and then sees to what a clip cannot know: going from one
    /// clip to the next without a jump, feet that stay where they stand, both hands on a hilt, blades that meet, and cloth. The order of
    /// that, and why, is in docs/ANIMATION.md.
    /// </summary>
    public sealed class Puppet : IDisposable
    {
        static readonly int tint = Shader.PropertyToID("_Tint"), over = Shader.PropertyToID("_Over"), more = Shader.PropertyToID("_More"), floorAt = Shader.PropertyToID("_Floor");
        static readonly string[] joints = { "hips", "thighL", "shinL", "footL", "thighR", "shinR", "footR", "spine", "chest", "neck", "head", "clavL", "armL", "foreL", "handL", "clavR", "armR", "foreR", "handR" }; const int Hips = 0, Upper = 7; // from Upper on: what his arms take along
        static Dictionary<string, AnimationClip> clips; // by name

        sealed class Limb { public Transform A, B, C; public float Up, Low; }
        sealed class Leg { public Limb Limb; public Vector3 Ball, Heel, Was, Held, Off; public bool On, Down; public float Go, Late; } // Ball and Heel: from his ankle, in the foot's own space. Held: the spot he stands on. Off: how far from the clip his foot still is while it steps, Go: how much of that step is left, and Late: how long he has stood on a spot that is not quite right
        sealed class Hand { public Limb Limb; public Vector3 Grip, Thumb, Knuckles, Tip; public Trail Trail = new Trail(); public Vector3 At, Aim, Edge, FromAt, FromAim, FromEdge; public float Hold, Left, Roll, Over; public int Kind; public Quaternion Was; public bool Known; } // in the hand's own space: where the grip is, which way a blade leaves the fist, and which way its edge faces. At, Aim, Edge and Hold: where the game last wanted it, in his space, and how much of that is left. From and Left: the hold before this one, and how much is left of that. Roll and Over: how far his forearm turned along, and what is left of a turn the other way round. Was: how it was turned a frame ago
        sealed class Cloth { public Transform On; public Quaternion OnTurn; public Vector3 OnAt; public bool Body, Round; public float Room; public Transform[] Bones; public Quaternion[] Turn; public Vector3[] Rest, Now, Was; public float Step; public Vector3 Out; }

        public readonly Role Role; public readonly string Model; public bool Seen;
        readonly GameObject body; readonly Transform root, hips, spine, chest, neck, head; readonly SkinnedMeshRenderer skin; readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Leg legL, legR; readonly Hand handL, handR; readonly List<Cloth> cloths = new List<Cloth>(); readonly Quaternion facing, hipsTurn, headTurn, chestTurn; readonly Vector3 hipsAt;
        PlayableGraph graph; AnimationMixerPlayable mixer; readonly Dictionary<Clip, int> inputs = new Dictionary<Clip, int>(); int playing = -1;
        readonly Transform[] bones; readonly Quaternion[] pose, arms; readonly Settle[] settles; readonly Quaternion[] last, before; Vector3 hipsPose, hipsLast, hipsBefore; Settle hipsSettle; float lastStep; Clip move, upper; int cue;
        Vector3 lastHip; bool fresh = true, still; float size = 1, beat, aimed, gripped, pass; Vector3 through, passAt; Quaternion passTurn, held; Vector3 heldAt; bool aims, leads; // aims, leads: whether it is his left hand that meets a blade, and that leads on the hilt. pass: how much is left of handing it from one to the other, from passAt

        /// <summary>model: the file in Models and the picture in Textures. It is the same as the role for everybody but the hero, who can look like anyone.</summary>
        public Puppet(Role role, string model, Material[] materials, Transform parent)
        {
            Role = role; Model = model; body = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Models/" + model), parent); body.name = model; root = body.transform; root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            skin = body.GetComponentInChildren<SkinnedMeshRenderer>(); skin.sharedMaterials = materials; skin.shadowCastingMode = ShadowCastingMode.Off; skin.receiveShadows = false; skin.lightProbeUsage = LightProbeUsage.Off; skin.reflectionProbeUsage = ReflectionProbeUsage.Off; skin.quality = SkinQuality.Bone4; skin.updateWhenOffscreen = true;
            var named = new Dictionary<string, Transform>(); foreach (var t in body.GetComponentsInChildren<Transform>()) named[t.name] = t; Vector3 left = named["thighL"].position - named["thighR"].position; left.y = 0; var forward = Vector3.Cross(Vector3.up, left.normalized); facing = Quaternion.LookRotation(forward, Vector3.up);
            hips = named["hips"]; spine = named["spine"]; chest = named["chest"]; neck = named["neck"]; head = named["head"]; hipsTurn = hips.rotation; chestTurn = chest.rotation; headTurn = head.rotation; hipsAt = hips.position;

            Limb Bend(string a, string b, string c, Vector3 end) => new Limb { A = named[a], B = named[b], C = named[c], Up = Vector3.Distance(named[a].position, named[b].position), Low = Vector3.Distance(named[b].position, end) };
            Leg Step(string s) { var foot = named["foot" + s]; float up = foot.position.y; var undo = Quaternion.Inverse(foot.rotation); return new Leg { Limb = Bend("thigh" + s, "shin" + s, "foot" + s, foot.position), Ball = undo * (forward * (up * 1.3f) + Vector3.down * up), Heel = undo * (forward * (up * -0.5f) + Vector3.down * up) }; }
            Hand Fist(string s) { var h = named["hand" + s]; Vector3 grip = named["grip" + s].position - h.position, along = grip.normalized, thumb = Vector3.ProjectOnPlane(forward, along).normalized; var undo = Quaternion.Inverse(h.rotation); return new Hand { Limb = Bend("arm" + s, "fore" + s, "hand" + s, h.position), Grip = undo * grip, Thumb = undo * thumb, Knuckles = undo * along }; }
            legL = Step("L"); legR = Step("R"); handL = Fist("L"); handR = Fist("R");
            foreach (var name in new[] { "tailF", "tailB", "tailL", "tailR", "tailFL", "tailFR", "tailSL", "tailSR", "tailBL", "tailBR", "gownFL", "gownFR", "gownOL", "gownOR", "gownSL", "gownSR", "gownBL", "gownBR", "capeL", "capeB", "capeR", "scarfL", "scarfR", "hairB", "hairL", "hairR" }) // tails and gowns hang from the hips, capes and scarves from the chest, hair from the head
            {
                if (!named.ContainsKey(name + "0")) continue; var links = new[] { named[name + "0"], named[name + "1"], named[name + "2"] }; var on = name[0] == 't' || name[0] == 'g' ? hips : name[0] == 'h' ? head : chest; var c = new Cloth { On = on, OnTurn = on.rotation, OnAt = on.position, Body = on != hips, Round = name[0] == 'g', Room = name.Length > 5 ? 0.165f : 0.13f /* between two tails beside each other the cloth goes straight, and so closer to the leg */, Bones = links, Turn = Array.ConvertAll(links, b => b.rotation), Now = new Vector3[4], Was = new Vector3[4] };
                c.Rest = new[] { links[0].position, links[1].position, links[2].position, links[2].position * 2 - links[1].position }; c.Step = Vector3.Distance(c.Rest[0], c.Rest[1]); c.Out = c.Rest[1] - hips.position; c.Out.y = 0; c.Out.Normalize(); if (c.Body) { c.Out = -forward; c.Room = 9; for (int i = 1; i < 4; i++) c.Room = Mathf.Min(c.Room, Off(c.Rest[i], hips.position, neck.position)); c.Room *= 0.92f; } cloths.Add(c);
            }

            // The clips play on a Humanoid made from this very skeleton. The game says at what moment, so nothing here has a clock of its own
            var animator = body.GetComponent<Animator>(); if (animator == null) animator = body.AddComponent<Animator>(); animator.avatar = Human.Of(model, body, named, facing); animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Puppet"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual); mixer = AnimationMixerPlayable.Create(graph, 0); AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(mixer); graph.Play();
            bones = Array.ConvertAll(joints, n => named[n]); pose = new Quaternion[bones.Length]; arms = new Quaternion[bones.Length]; last = new Quaternion[bones.Length]; before = new Quaternion[bones.Length]; settles = new Settle[bones.Length];
        }

        public void Dispose() { if (graph.IsValid()) graph.Destroy(); }
        public void Show(bool on) { if (body.activeSelf != on) body.SetActive(on); if (!on) fresh = true; }

        static Vector3 V(Vec v) => new Vector3((float)v.X, (float)v.Y, -(float)v.Z);

        // ---------- 1. The clip ----------
        void Sample(Clip clip, double at, Quaternion[] into, out Vector3 middle)
        {
            if (!inputs.TryGetValue(clip, out int n))
            {
                if (clips == null || clips.Count == 0) { clips = new Dictionary<string, AnimationClip>(); foreach (var c in Resources.LoadAll<AnimationClip>("Moves")) clips[c.name] = c; }
                var made = AnimationClipPlayable.Create(graph, clips[Clips.FileOf(clip)]); made.SetApplyFootIK(false); made.SetApplyPlayableIK(false); n = inputs[clip] = mixer.AddInput(made, 0);
            }
            if (playing != n) { if (playing >= 0) mixer.SetInputWeight(playing, 0); mixer.SetInputWeight(n, 1); playing = n; }
            var p = mixer.GetInput(n); p.SetTime(at); p.SetTime(at); graph.Evaluate(0); for (int i = 0; i < bones.Length; i++) into[i] = bones[i].localRotation; middle = hips.localPosition;
        }

        // ---------- 2. From one clip to the next ----------
        // The new clip takes over at once. What is left of the old one is how far off he still is and how fast that was changing, and it dies out along
        // one smooth curve. Jerk-free, and it only ever costs one clip. This is David Bollo's inertialization, from Gears of War 4
        struct Settle
        {
            public Vector3 Way; float a, b, c, half, speed, off, time, t;
            public static Settle Begin(Vector3 way, float off, float earlier, float dt, float time)
            {
                float v = dt > 0 ? (off - earlier) / dt : 0; if (v * off > 0) v = 0; if (off != 0 && v != 0) time = Mathf.Min(time, -5 * off / v); if (time < 0.001f) return default;
                float now = Mathf.Max(0, (-8 * v * time - 20 * off) / (time * time)), t2 = time * time, t3 = t2 * time;
                return new Settle { Way = way, off = off, speed = v, half = now / 2, time = time, a = -(now * t2 + 6 * v * time + 12 * off) / (2 * t3 * t2), b = (3 * now * t2 + 16 * v * time + 30 * off) / (2 * t2 * t2), c = -(3 * now * t2 + 12 * v * time + 20 * off) / (2 * t3) };
            }
            public float Next(float dt) { t += dt; if (t >= time) return 0; return ((((a * t + b) * t + c) * t + half) * t + speed) * t + off; }
        }

        void Blend(Figure f, float dt)
        {
            bool turned = f.Move != move || f.Arms != upper || f.Cue != cue; move = f.Move; upper = f.Arms; cue = f.Cue;
            if (fresh) { Array.Clear(settles, 0, settles.Length); hipsSettle = default; }
            else if (turned)
            {
                for (int i = 0; i < bones.Length; i++)
                {
                    var undo = Quaternion.Inverse(pose[i]); Spin(last[i] * undo, out var axis, out float angle); var was = before[i] * undo; float earlier = 2 * Mathf.Atan2(Vector3.Dot(new Vector3(was.x, was.y, was.z), axis), was.w); earlier = Mathf.Repeat(earlier + Mathf.PI, 2 * Mathf.PI) - Mathf.PI; settles[i] = Settle.Begin(axis, angle, earlier, lastStep, (float)f.Ease);
                }
                Vector3 gap = hipsLast - hipsPose, way = gap.normalized; hipsSettle = Settle.Begin(way, gap.magnitude, Vector3.Dot(hipsBefore - hipsPose, way), lastStep, (float)f.Ease);
            }
            for (int i = 0; i < bones.Length; i++) { float left = settles[i].Next(dt); if (left != 0) pose[i] = Quaternion.AngleAxis(left * Mathf.Rad2Deg, settles[i].Way) * pose[i]; }
            hipsPose += hipsSettle.Way * hipsSettle.Next(dt); if (dt <= 0 && !fresh) return;
            if (fresh) { Array.Copy(pose, before, pose.Length); hipsBefore = hipsPose; } else { Array.Copy(last, before, last.Length); hipsBefore = hipsLast; }
            Array.Copy(pose, last, pose.Length); hipsLast = hipsPose; lastStep = dt;
        }
        static void Spin(Quaternion q, out Vector3 axis, out float angle) { if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); var v = new Vector3(q.x, q.y, q.z); float n = v.magnitude; angle = 2 * Mathf.Atan2(n, q.w); axis = n > 1e-6f ? v / n : Vector3.up; }

        // ---------- All of it, in order ----------
        public void Pose(Figure f, float dt, ModelDrawer models)
        {
            still = dt <= 0; beat = still ? 0 : (float)f.Beat; size = (float)f.Size; var m = ShapeDrawer.Flip(f.Body); Vector3 up = ((Vector3)m.GetColumn(1)).normalized, ahead = ((Vector3)m.GetColumn(2)).normalized * (f.Away ? 1 : -1), across = Vector3.Cross(up, ahead);
            root.localScale = Vector3.one * size; root.SetPositionAndRotation(m.GetColumn(3), Quaternion.LookRotation(ahead, up)); float floor = (float)f.Floor;

            Sample(f.Move, f.At, pose, out hipsPose);
            if (f.Arms != Clip.None) // his legs do one thing and the rest of him another. The back goes by how it stands in the room, not by how the hips swing under it
            {
                Sample(f.Arms, f.ArmsAt, arms, out _); pose[Upper] = Quaternion.Inverse(pose[Hips]) * Quaternion.Slerp(pose[Hips] * pose[Upper], arms[Hips] * arms[Upper], 0.85f); for (int i = Upper + 1; i < pose.Length; i++) pose[i] = arms[i];
            }
            Blend(f, beat); hips.localPosition = hipsPose; for (int i = 0; i < bones.Length; i++) bones[i].localRotation = pose[i];

            // What the moment adds: a jolt, a lean, and his eyes on where he is going
            if (f.Sink != 0) hips.position -= Vector3.up * ((float)f.Sink * size);
            if (f.Bow != 0 || f.Twist != 0 || f.Side != 0) { var half = Quaternion.AngleAxis((float)f.Twist * -28.6f, up) * Quaternion.AngleAxis((float)f.Side * -28.6f, ahead) * Quaternion.AngleAxis((float)f.Bow * 28.6f, across); spine.rotation = half * spine.rotation; chest.rotation = half * chest.rotation; }
            if (f.Gaze > 0) { var level = Vector3.ProjectOnPlane(ahead, Vector3.up); if (level.sqrMagnitude > 0.05f) { var to = Quaternion.LookRotation(level, Vector3.up) * Quaternion.Inverse(facing) * headTurn; float g = (float)f.Gaze; neck.rotation = Quaternion.Slerp(Quaternion.identity, to * Quaternion.Inverse(head.rotation), g * 0.4f) * neck.rotation; head.rotation = Quaternion.Slerp(head.rotation, to, g * 0.7f); } }
            if (f.Nod != 0) head.rotation = Quaternion.AngleAxis((float)f.Nod * 57.3f, across) * head.rotation;

            Stand(legL, legR, f, floor); Stand(legR, legL, f, floor); Hands(f);
            var turn = hips.rotation * Quaternion.Inverse(hipsTurn); var hip = hips.position;
            Held(handR, f, f.Right, f.TrailRight, models, hip); Held(handL, f, f.Left == Part.None && f.Lefty ? Part.None : f.Left, f.TrailLeft, models, hip);
            if (Night.Now != null && Role != Role.Hero && !f.Hidden && f.Gone <= 0 && f.Move != Clip.Fall && f.Move != Clip.Crumple) Eyes(f, models);
            Swing(turn, hip, dt, Mathf.InverseLerp(0.5f, 0.2f, (turn * Vector3.up).y), floor); fresh = false; lastHip = hip;
            Color wash = ShapeDrawer.ToColor(f.Tint); wash.a = (float)f.Tinted; block.SetVector(tint, Vector4.one); block.SetVector(over, wash); block.SetVector(more, new Vector4(0.6f, 0, (float)f.Gone)); block.SetFloat(floorAt, floor < -9 || f.Gone > 0.5 ? -99 : floor); skin.SetPropertyBlock(block); if (skin.enabled == f.Hidden) skin.enabled = !f.Hidden;
        }

        void Eyes(Figure f, ModelDrawer models)
        {
            var q = head.rotation * Quaternion.Inverse(headTurn) * facing; Vector3 ahead = q * Vector3.forward, mid = head.position + q * new Vector3(0, 0.10f, 0.12f) * size, side = q * Vector3.right * (0.045f * size);
            models.Eyes(mid - side, mid + side, ahead, size, Color.Lerp(Role == Role.King ? new Color(1, 0.30f, 0.16f) : new Color(0.66f, 0.55f, 1), new Color(1, 0.16f, 0.08f), (float)f.Heat * 2)); // red when his blow is one you cannot parry
        }

        // Bends a limb of two bones so its end gets to a spot, and leaves the knee or elbow on the side it is already on
        void Reach(Limb l, Vector3 to)
        {
            Vector3 from = l.A.position, joint = l.B.position, end = l.C.position, way = to - from; float a = l.Up * size, b = l.Low * size, n = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.998f); if (way == Vector3.zero) return; way.Normalize();
            var pole = Vector3.ProjectOnPlane(joint - from, (end - from).normalized); pole = Quaternion.FromToRotation(end - from, way) * pole; pole = Vector3.ProjectOnPlane(pole, way); if (pole.sqrMagnitude < 1e-6f) pole = Vector3.ProjectOnPlane(root.forward, way); pole.Normalize();
            float along = (n * n + a * a - b * b) / (2 * n), off = Mathf.Sqrt(Mathf.Max(0, a * a - along * along)); Vector3 bend = from + way * along + pole * off; var keep = l.C.rotation;
            l.A.rotation = Quaternion.FromToRotation(joint - from, bend - from) * l.A.rotation; l.B.rotation = Quaternion.FromToRotation(l.C.position - l.B.position, from + way * n - l.B.position) * l.B.rotation; l.C.rotation = keep;
        }

        // ---------- 3. Feet ----------
        // The ball of a foot that is down stays where it is while he turns, leans, is pushed or lifts his heel. When it has fallen too far behind he takes
        // a step, one foot at a time
        void Stand(Leg l, Leg other, Figure f, float floor)
        {
            bool runs = f.Move == Clip.Run; Vector3 ankle = l.Limb.C.position, ball = l.Limb.C.rotation * l.Ball * size, foot = ankle + ball; float limit = (runs ? 0.4f : 0.2f) * size, low = Mathf.Min(ball.y, (l.Limb.C.rotation * l.Heel).y * size); floor += (float)f.Rise * (foot.z - root.position.z); if (f.Aloft || floor < -9) { l.On = l.Down = false; l.Go = 0; l.Was = foot - root.position; return; }
            if (!f.Planted && !runs) { l.On = false; l.Go = 0; }
            else
            {
                var own = foot - root.position; float speed = beat > 0 ? Vector3.ProjectOnPlane(own - l.Was, Vector3.up).magnitude / beat : 0; if (beat > 0 || fresh) { l.Down = ankle.y + (float)f.Sink * size + low < floor + (runs ? 0.03f : 0.05f) * size && (runs || speed < 1.6f * size); l.Was = own; } bool down = l.Down;
                if (fresh) { l.On = down; l.Held = foot; l.Go = 0; }
                float far = Vector3.ProjectOnPlane(l.Held - foot, Vector3.up).magnitude;
                l.Late = l.On && !runs && far > 0.05f * size ? l.Late + beat : 0;
                if (l.On && (!down || (far > limit || l.Late > 0.22f) && (other.Go < 0.3f || far > limit * 2.4f))) { l.On = false; l.Off = l.Held - foot; l.Off.y = 0; l.Go = l.Off.magnitude > 1.5f ? 0 : 1; l.Late = 0; }
                if (l.On) { foot.x = l.Held.x; foot.z = l.Held.z; }
                else if (l.Go > 0) { l.Go = Mathf.Max(0, l.Go - beat / 0.15f); float k = l.Go * l.Go * (3 - 2 * l.Go); foot += l.Off * k; if (down && !runs) foot.y += Mathf.Sin(l.Go * Mathf.PI) * Mathf.Min(0.13f * size, l.Off.magnitude * 0.45f); }
                if (!l.On && (l.Go <= 0 || runs) && down) { l.On = true; l.Held = foot; }
            }
            var to = foot - ball; to.y = Mathf.Max(to.y, floor - low); if ((to - ankle).sqrMagnitude > 1e-6f) Reach(l.Limb, to);
        }

        // ---------- 4. Hands ----------
        float apart = 0.17f; // between his hands on a hilt
        Vector3 GripOf(Hand h) => h.Limb.C.position + h.Limb.C.rotation * h.Grip * size;
        Vector3 BladeOf(Hand h) => h.Limb.C.rotation * h.Thumb;

        // Brings a fist to a spot with its blade pointing some way. weight: 0 leaves the clip as it is
        void Put(Hand h, Vector3 to, Vector3 aim, float weight, Vector3 edge = default, bool kept = false)
        {
            if (weight <= 0) return; var hand = h.Limb.C; var from = BladeOf(h); var turn = aim == Vector3.zero ? hand.rotation : Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, aim), weight) * hand.rotation; if (edge != Vector3.zero && aim != Vector3.zero) turn = Quaternion.Slerp(hand.rotation, Quaternion.LookRotation(aim, edge) * Quaternion.Inverse(Quaternion.LookRotation(h.Thumb, h.Knuckles)), weight); if (kept) turn = Steady(h, turn, edge == Vector3.zero ? weight : 0); to = Vector3.Lerp(GripOf(h), to, weight);
            Reach(h.Limb, to - turn * h.Grip * size); var fore = h.Limb.B; Vector3 along = (hand.position - fore.position).normalized; var twist = turn * Quaternion.Inverse(hand.rotation); float roll = 2 * Mathf.Atan2(Vector3.Dot(new Vector3(twist.x, twist.y, twist.z), along), twist.w) * Mathf.Rad2Deg; roll = Mathf.DeltaAngle(0, roll);
            if (kept) { float was = h.Roll; h.Roll = roll; if (h.Hold <= 0 || fresh || still) { if (!still) h.Over = 0; } else { if (Mathf.Abs(roll - was) > 180) h.Over += roll > was ? -360 : 360; h.Over = Mathf.MoveTowards(h.Over, 0, beat * 2400); } roll += h.Over; } // past half a turn it is shorter the other way round, but he gets there in a few frames and not in one
            fore.rotation = Quaternion.AngleAxis(roll * 0.5f, along) * fore.rotation; hand.rotation = turn; // half of what the wrist turns, the forearm does
        }

        // Where a blade points says nothing about how it is rolled, and not everybody says which way the edge faces. Taken afresh every frame, that flips over whenever the clip's own hand points nearly the
        // other way, so it may not roll faster than a wrist does
        Quaternion Steady(Hand h, Quaternion turn, float weight)
        {
            var home = Quaternion.Inverse(root.rotation); var now = home * turn; if (fresh || !h.Known) h.Was = home * h.Limb.C.rotation; Vector3 way = now * h.Thumb;
            (now * Quaternion.Inverse(Quaternion.FromToRotation(h.Was * h.Thumb, way) * h.Was)).ToAngleAxis(out float roll, out var axis); roll = Mathf.DeltaAngle(0, roll) * Mathf.Sign(Vector3.Dot(axis, way)); float most = 540 * beat;
            now = Quaternion.AngleAxis((Mathf.Clamp(roll, -most, most) - roll) * Mathf.Clamp01(weight * 1.2f), way) * now; h.Was = now; h.Known = true; return root.rotation * now;
        }

        void Hands(Figure f)
        {
            apart = f.Right == Part.Hammer ? 0.28f : 0.17f; float let = Mathf.Clamp((float)f.Ease, 0.05f, 0.13f); // a cut takes its hand back as fast as it takes the rest of him
            if (f.Rest > 0) { var (at, aim) = OnShoulder(); Keep(handR, f.Rest, at, aim, Vector3.up, let, 1); } else Keep(handR, f.HoldRight, V(f.HandRight) + (f.Near ? chest.position - root.position : Vector3.zero), V(f.AimRight), V(f.EdgeRight), let, f.Near ? 2 : f.Stuck ? 3 : 0);
            Keep(handL, f.HoldLeft, V(f.HandLeft), V(f.AimLeft), Vector3.zero, let); aimed = fresh ? 0 : f.Aimed > 0 ? Mathf.Min((float)f.Aimed, aimed + beat / 0.03f) : Mathf.MoveTowards(aimed, 0, beat / 0.1f); if (f.Aimed > 0) { through = root.InverseTransformPoint(V(f.Through)); aims = f.Lefty || f.Other; }
            if (fresh) { pass = 0; leads = f.Lefty; } else if (leads != f.Lefty) { leads = f.Lefty; pass = 1; gripped = 0; passAt = heldAt; passTurn = held; } else pass = Mathf.MoveTowards(pass, 0, beat / 0.14f);
            gripped = fresh ? (float)f.Grip : Mathf.MoveTowards(gripped, (float)f.Grip, beat / 0.1f);
            Hand main = f.Lefty || f.Other ? handL : handR, off = main == handR ? handL : handR; Hand meets = aimed <= 0 ? null : aims ? handL : handR; Vector3 spot = root.TransformPoint(through);
            if (meets != null) // his blade has to cross this spot, with a hand's room at either end
            {
                Vector3 grip = GripOf(meets), way = (spot - grip).normalized; float far = Vector3.Distance(spot, grip), good = Mathf.Clamp(far, 0.45f * size, 0.85f * size); Vector3 shoulder = meets.Limb.A.position, to = spot - way * good; to = shoulder + Vector3.ClampMagnitude(to - shoulder, (meets.Limb.Up + meets.Limb.Low) * size * 0.97f); Put(meets, to, (spot - to).normalized, aimed);
            }
            if (gripped > 0) // the hilt goes where both his arms can get to it, and the blade still crosses that spot
            {
                Vector3 aim = BladeOf(main), at = GripOf(main), was = at; Vector3 mainWrist = main.Limb.C.position - at, offWrist = -(Quaternion.FromToRotation(BladeOf(off), aim) * off.Limb.C.rotation * off.Grip) * size;
                for (int i = 0; i < 6; i++) { at = Near(off, at - aim * (apart * size) + offWrist) - offWrist + aim * (apart * size); at = Near(main, at + mainWrist) - mainWrist; if (meets == main) aim = Vector3.Slerp(aim, (spot - at).normalized, aimed); }
                if (at != was) { Put(main, at, aim, gripped); aim = BladeOf(main); at = GripOf(main); } Put(off, at - aim * (apart * size), aim, gripped);
            }
        }
        Vector3 Near(Hand h, Vector3 wrist) { var shoulder = h.Limb.A.position; return shoulder + Vector3.ClampMagnitude(wrist - shoulder, (h.Limb.Up + h.Limb.Low) * size * 0.985f); }

        // Where his fist goes for the shaft to lie on his shoulder. It goes by the shoulder itself, so it stays there however he leans
        (Vector3, Vector3) OnShoulder()
        {
            var aim = (root.right * 0.14f + Vector3.up * 0.42f - root.forward * 0.90f).normalized; var top = Vector3.Lerp(handR.Limb.A.position, neck.position, -0.04f) + Vector3.up * (0.10f * size); return (top - aim * (0.40f * size), aim);
        }

        // The game wants a hand somewhere, or lets go of it again. Either way it eases there
        void Keep(Hand h, double hold, Vector3 at, Vector3 aim, Vector3 edge, float let, int kind = 0)
        {
            if (hold > 0)
            {
                at = root.InverseTransformPoint(at); aim = root.InverseTransformDirection(aim).normalized; edge = root.InverseTransformDirection(edge);
                if (fresh || h.Hold <= 0) h.Left = 0; else if (kind != h.Kind || kind == 0 && (Vector3.Distance(at, h.At) > 0.12f || Vector3.Angle(aim, h.Aim) > 20)) { float was = Eased(h.Left); h.FromAt = Vector3.Lerp(h.At, h.FromAt, was); h.FromAim = Vector3.Slerp(h.Aim, h.FromAim, was); h.FromEdge = Vector3.Slerp(h.Edge, h.FromEdge, was); h.Left = 1; } // another hold: from the one before it in one move
                h.At = at; h.Aim = aim; h.Edge = edge; h.Kind = kind;
            }
            h.Left = Mathf.MoveTowards(h.Left, 0, beat / 0.24f); h.Hold = fresh ? (float)hold : Mathf.MoveTowards(h.Hold, (float)hold, beat / (hold > 0 ? 0.13f : let));
            if (h.Hold <= 0) { h.Known = false; return; } float k = Eased(h.Left);
            Put(h, root.TransformPoint(Vector3.Lerp(h.At, h.FromAt, k)), root.TransformDirection(Vector3.Slerp(h.Aim, h.FromAim, k)).normalized, Eased(h.Hold), root.TransformDirection(Vector3.Slerp(h.Edge, h.FromEdge, k)), true);
        }
        static float Eased(float k) => k * k * (3 - 2 * k);

        void Held(Hand h, Figure f, Part part, bool cuts, ModelDrawer models, Vector3 home)
        {
            if (h == handL && f.Lefty) part = f.Right; else if (h == handR && f.Lefty) part = Part.None; if (part == Part.None) { h.Trail.Clear(); return; }
            Vector3 grip = GripOf(h); var way = Quaternion.LookRotation(-BladeOf(h), h.Limb.C.rotation * h.Knuckles);
            if (part == f.Right && (h == handL) == f.Lefty) // handing it from one hand to the other, it goes over in one smooth move
            {
                if (pass > 0) { float k = pass * pass * (3 - 2 * pass); grip = Vector3.Lerp(grip, root.TransformPoint(passAt), k); way = Quaternion.Slerp(way, root.rotation * passTurn, k); }
                heldAt = root.InverseTransformPoint(grip); held = Quaternion.Inverse(root.rotation) * way;
            }
            Vector3 aim = way * Vector3.back; float far = size * (float)f.Long; Color wash = ShapeDrawer.ToColor(f.Tint); wash.a = (float)(f.Tinted * 0.7);
            if (!f.Hidden) models.Add(part, Matrix4x4.TRS(grip, way, new Vector3(size, size, far)), wash, 1, (float)f.Heat, (float)f.Gone);
            if (fresh) h.Trail.Clear(); if (cuts && !still) h.Trail.Add(grip - home, grip + aim * (models.LengthOf(part) * far) - home); h.Trail.Draw(home, ShapeDrawer.ToColor(f.Trail), beat, f.Hidden ? null : models);
            if (Night.Now == null || f.Hidden) return; var point = grip + aim * (models.LengthOf(part) * far * 0.8f); // a blade that cuts, or glows with heat, lights what is round it
            if (f.Heat > 0) Night.Lamp(point, 3.6f * size, new Color(1, 0.17f, 0.07f), 1.4f * (float)f.Heat); else if (h.Trail.Fresh > 0) Night.Lamp(point, 4.2f * size, ShapeDrawer.ToColor(f.Trail), 0.9f * h.Trail.Fresh);
        }

        // ---------- 5. Cloth ----------
        // Three links to a strip, blown back by his own speed, kept off the legs and off the floor. When he lies down it settles around him as it was made, or it would never come to rest
        void Swing(Quaternion q, Vector3 hip, float dt, float lying, float floor)
        {
            if (cloths.Count == 0) return; Vector3 moved = fresh ? Vector3.zero : hip - lastHip; if (moved.magnitude > 3) moved = Vector3.zero; float h = Mathf.Clamp(dt, 0, 0.034f); Vector3 wind = dt > 0 ? Vector3.ClampMagnitude(-moved / dt, 30) * 0.75f : Vector3.zero;
            foreach (var c in cloths)
            {
                // Tails go by the hips as the clip left them. What hangs higher up goes by the head or the chest it hangs from
                var was = c.Body ? c.On.rotation * Quaternion.Inverse(c.OnTurn) : q; Vector3 from = c.Body ? c.On.position : hip, at = c.Body ? c.OnAt : hipsAt; Vector3 At(int i) => from + was * (c.Rest[i] - at) * size; Vector3 outward = (c.Body ? chest.rotation * Quaternion.Inverse(chestTurn) : q) * c.Out; float step = c.Step * size;
                if (fresh) for (int i = 0; i < 4; i++) c.Now[i] = c.Was[i] = At(i);
                else if (dt > 0) for (int i = 1; i < 4; i++)
                {
                    var p = c.Now[i] + moved; var last = c.Was[i] + moved; float flutter = Mathf.Sin(Time.time * 17 + i * 1.7f + c.Out.x * 5) * wind.magnitude * 0.22f; var pull = Vector3.down * (13 * (1 - lying)) + wind + outward * flutter;
                    c.Was[i] = p; c.Now[i] = p + Vector3.ClampMagnitude((p - last) * 0.90f, 0.3f) + pull * (h * h);
                }
                c.Now[0] = At(0);
                if (dt > 0 || fresh) for (int turns = 0; turns < 2; turns++) for (int i = 1; i < 4; i++)
                {
                    var p = c.Now[i]; p = Vector3.Lerp(p, c.Now[i - 1] + (At(i) - At(i - 1)), i == 1 ? 0.30f : 0.10f); if (c.Body) p = Off(p, outward, hips.position, neck.position, c.Room * size); p = Clear(p, outward, legL.Limb, c); p = Clear(p, outward, legR.Limb, c); p = Vector3.Lerp(p, At(i), lying); if (floor > -9) p.y = Mathf.Max(p.y, floor + 0.03f);
                    c.Now[i] = c.Now[i - 1] + (p - c.Now[i - 1]).normalized * step;
                }
                for (int i = 0; i < 3; i++) { Vector3 rest = was * (c.Rest[i + 1] - c.Rest[i]), now = c.Now[i + 1] - c.Now[i]; var b = c.Bones[i]; b.rotation = Quaternion.FromToRotation(rest, now) * was * c.Turn[i]; if (i > 0) b.position = c.Now[i]; }
            }
        }

        Vector3 Clear(Vector3 p, Vector3 outward, Limb leg, Cloth c)
        {
            Vector3 a = leg.A.position, k = leg.B.position, f = leg.C.position; float room = (c.Body ? 0.13f : c.Room) * size; if (c.Round) { var thigh = (k - a).normalized; var across = (legL.Limb.A.position - legR.Limb.A.position).normalized; if (Mathf.Abs(Vector3.Dot(outward, across)) < 0.95f) outward = Vector3.ProjectOnPlane(outward, across); /* or the front slides off to the outside of the leg */ var over = Vector3.ProjectOnPlane(outward, thigh); if (over.sqrMagnitude > 0.01f) outward = over.normalized; room *= 0.85f; } // a skirt that is closed lies over a thigh that comes up; an open coat falls to either side of it
            return Off(Off(p, outward, a, k, room), outward, k, f, room);
        }
        static float Off(Vector3 p, Vector3 s, Vector3 e) { var d = e - s; return (p - (s + d * Mathf.Clamp01(Vector3.Dot(p - s, d) / d.sqrMagnitude))).magnitude; } // how far it is from a line
        Vector3 Off(Vector3 p, Vector3 outward, Vector3 s, Vector3 e, float room) { var d = e - s; var gap = p - (s + d * Mathf.Clamp01(Vector3.Dot(p - s, d) / d.sqrMagnitude)); float along = Vector3.Dot(gap, outward); return gap.magnitude < room || along < 0 && Vector3.ProjectOnPlane(gap, outward).magnitude < room ? p + outward * (room - along) : p; }
    }

    /// <summary>The streak a blade leaves in the air. It is kept from the body it belongs to, so it moves along with him.</summary>
    sealed class Trail
    {
        struct Mark { public Vector3 In, Out; public float Age; }
        const float Lasts = 0.13f; const int Fine = 4; // steps between two marks, so the curve is round
        readonly List<Mark> marks = new List<Mark>(); readonly List<Vector3> points = new List<Vector3>(); readonly List<Vector2> uvs = new List<Vector2>(); readonly List<int> triangles = new List<int>(); Mesh mesh;

        public void Clear() => marks.Clear();
        public float Fresh => marks.Count == 0 ? 0 : 1 - marks[marks.Count - 1].Age / Lasts; // 1 while it cuts, and then it dies down
        public void Add(Vector3 grip, Vector3 tip) => marks.Add(new Mark { In = grip, Out = tip });

        public void Draw(Vector3 home, Color color, float dt, ModelDrawer models)
        {
            if (marks.Count == 0) return; for (int i = 0; i < marks.Count; i++) { var m = marks[i]; m.Age += dt; marks[i] = m; } marks.RemoveAll(m => m.Age > Lasts); if (marks.Count < 2 || models == null) return;
            points.Clear(); uvs.Clear(); triangles.Clear(); Mark At(int i) => marks[Mathf.Clamp(i, 0, marks.Count - 1)];
            for (int i = 0; i < marks.Count - 1; i++) for (int n = 0; n < (i == marks.Count - 2 ? Fine + 1 : Fine); n++)
            {
                float t = n / (float)Fine, old = Mathf.Clamp01(1 - Mathf.Lerp(At(i).Age, At(i + 1).Age, t) / Lasts); Vector3 grip = Curve(At(i - 1).In, At(i).In, At(i + 1).In, At(i + 2).In, t), tip = Curve(At(i - 1).Out, At(i).Out, At(i + 1).Out, At(i + 2).Out, t);
                int k = points.Count; points.Add(home + Vector3.Lerp(grip, tip, 0.3f)); points.Add(home + tip); uvs.Add(new Vector2(0, old)); uvs.Add(new Vector2(1, old)); if (k > 0) { triangles.Add(k - 2); triangles.Add(k - 1); triangles.Add(k); triangles.Add(k); triangles.Add(k - 1); triangles.Add(k + 1); }
            }
            if (mesh == null) { mesh = new Mesh { name = "Trail" }; mesh.MarkDynamic(); models.Keep(mesh); }
            mesh.Clear(); mesh.SetVertices(points); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0); models.Streak(mesh, color);
        }

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => (b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * (t * t) + (b * 3 - a - c * 3 + d) * (t * t * t)) * 0.5f;
    }

    /// <summary>Hands out puppets to whoever is in sight, and takes them back.</summary>
    public sealed class Troupe : IDisposable
    {
        readonly Transform parent; readonly ModelDrawer models; readonly Dictionary<object, Puppet> on = new Dictionary<object, Puppet>(); readonly Dictionary<string, Stack<Puppet>> resting = new Dictionary<string, Stack<Puppet>>(); readonly Dictionary<string, Material[]> dress = new Dictionary<string, Material[]>(); readonly List<object> gone = new List<object>(); readonly Material shadow;

        /// <summary>Whose model the hero wears, from Resources/Models.</summary>
        public string Hero = nameof(Role.Hero);
        string ModelOf(Role r) => r == Role.Hero ? Hero : r.ToString();

        public Troupe(Transform parent, ModelDrawer models)
        {
            this.parent = parent; this.models = models; shadow = new Material(Resources.Load<Shader>("Shadow")); shadow.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance));
            foreach (Role r in Enum.GetValues(typeof(Role))) { for (int i = 0; i < (r == Role.Grunt ? 8 : r == Role.Blade ? 4 : r == Role.Twin ? 3 : r == Role.Hero || r == Role.King ? 1 : 2); i++) Rest(Make(r)); } // ready before the run, so nothing stutters
        }

        Puppet Make(Role r)
        {
            string model = ModelOf(r); if (!dress.TryGetValue(model, out var set))
            {
                var m = new Material(Resources.Load<Material>("Figure")) { mainTexture = Resources.Load<Texture2D>("Textures/" + model), enableInstancing = false }; m.SetColor("_Shade", new Color(0.96f, 0.98f, 1.08f)); m.SetFloat("_Fire", 0.45f); m.SetColor("_Edge", r == Role.Hero ? new Color(0.30f, 0.78f, 1.05f) : new Color(1.45f, 1.15f, 0.95f)); m.SetFloat("_Lift", r == Role.Hero ? 1.3f : 2.4f); /* by night he is edged in ice and everybody else in bone */ ModelDrawer.Air(m); dress[model] = set = new[] { m, shadow };
            }
            return new Puppet(r, model, set, parent);
        }
        void Rest(Puppet p) { p.Show(false); if (!resting.TryGetValue(p.Model, out var pile)) resting[p.Model] = pile = new Stack<Puppet>(); pile.Push(p); }

        public void Draw(List<Figure> cast, float dt)
        {
            foreach (var p in on.Values) p.Seen = false;
            foreach (var f in cast)
            {
                if (on.TryGetValue(f.Who, out var p) && p.Model != ModelOf(f.Role)) { Rest(p); on.Remove(f.Who); p = null; }
                if (p == null) { p = resting.TryGetValue(ModelOf(f.Role), out var pile) && pile.Count > 0 ? pile.Pop() : Make(f.Role); on[f.Who] = p; p.Show(true); }
                p.Seen = true; p.Pose(f, dt, models);
            }
            gone.Clear(); foreach (var pair in on) if (!pair.Value.Seen) gone.Add(pair.Key); foreach (var who in gone) { Rest(on[who]); on.Remove(who); }
        }

        public void Dispose() { foreach (var p in on.Values) p.Dispose(); foreach (var pile in resting.Values) foreach (var p in pile) p.Dispose(); UnityEngine.Object.Destroy(shadow); foreach (var set in dress.Values) UnityEngine.Object.Destroy(set[0]); }
    }
}
