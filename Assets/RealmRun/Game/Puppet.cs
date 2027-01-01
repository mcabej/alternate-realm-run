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
        static readonly string[] joints = { "hips", "thighL", "shinL", "footL", "thighR", "shinR", "footR", "spine", "chest", "neck", "head", "clavL", "armL", "foreL", "handL", "clavR", "armR", "foreR", "handR" }; static readonly int[] armBones = { 12, 13, 14, 16, 17, 18 }; const int Hips = 0, Upper = 7; // from Upper on: what his arms take along
        static Dictionary<string, AnimationClip> clips; // by name

        sealed class Limb { public Transform A, B, C; public float Up, Low; public Vector3 Out, Fore, Hinge; }
        sealed class Leg { public Limb Limb; public Vector3 Ball, Heel, Was, Held, Off; public bool On, Down; public float Go, Late; } // Ball and Heel: from his ankle, in the foot's own space. Held: the spot he stands on. Off: how far from the clip his foot still is while it steps, Go: how much of that step is left, and Late: how long he has stood on a spot that is not quite right
        sealed class Hand { public Limb Limb; public Vector3 Grip, Thumb, Knuckles, End, Fore; public Quaternion RestA, RestB, RestC; public float Sits, Sat, Turned; public Trail Trail = new Trail(); public Vector3 At, Aim, Edge, FromAt, FromAim, FromEdge; public float Hold, Left, Roll, Over; public int Kind; public Quaternion Was; public bool Known; } // in the hand's own space: where the grip is, which way a blade leaves the fist, and which way its edge faces. At, Aim, Edge and Hold: where the game last wanted it, in his space, and how much of that is left. From and Left: the hold before this one, and how much is left of that. Roll and Over: how far his forearm turned along, and what is left of a turn the other way round. Was: how it was turned a frame ago
        sealed class Cloth { public Transform On; public Quaternion OnTurn; public Vector3 OnAt; public bool Body, Round, Sheet; public Quaternion Frame; public Vector3 Way; public float Room; public Transform[] Bones; public Quaternion[] Turn; public Vector3[] Rest, Now, Was; public float Step; public Vector3 Out; }

        public readonly Role Role; public readonly string Model; public bool Seen;
        readonly GameObject body; readonly Transform root, hips, spine, chest, neck, head; readonly SkinnedMeshRenderer skin; readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Leg legL, legR; readonly Hand handL, handR; readonly List<Cloth> cloths = new List<Cloth>(); readonly List<(Cloth a, Cloth b)> panels = new List<(Cloth, Cloth)>(); /* the cloth between two strips that hang beside each other */ readonly Quaternion facing, hipsTurn, hipsRest, chestRest, headTurn, chestTurn; readonly Vector3 hipsAt;
        PlayableGraph graph; AnimationMixerPlayable mixer; readonly Dictionary<Clip, int> inputs = new Dictionary<Clip, int>(); int playing = -1;
        readonly Transform[] bones; readonly Quaternion[] pose, arms; readonly Settle[] settles; readonly Quaternion[] last, before; Vector3 hipsPose, hipsLast, hipsBefore; Settle hipsSettle; float lastStep; Clip move, upper; int cue;
        Vector3 lastHip; bool fresh = true, still; float size = 1, beat, aimed, gripped; Vector3 through; Quaternion held; bool aims; // aims: whether it is his left hand that meets a blade

        /// <summary>model: the file in Models and the picture in Textures. It is the same as the role for everybody but the hero, who can look like anyone.</summary>
        public Puppet(Role role, string model, Material[] materials, Transform parent)
        {
            Role = role; Model = model; body = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Models/" + model), parent); body.name = model; root = body.transform; root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            skin = body.GetComponentInChildren<SkinnedMeshRenderer>(); skin.sharedMaterials = materials; skin.shadowCastingMode = ShadowCastingMode.Off; skin.receiveShadows = false; skin.lightProbeUsage = LightProbeUsage.Off; skin.reflectionProbeUsage = ReflectionProbeUsage.Off; skin.quality = SkinQuality.Bone4; skin.updateWhenOffscreen = true;
            var named = new Dictionary<string, Transform>(); foreach (var t in body.GetComponentsInChildren<Transform>()) named[t.name] = t; Vector3 left = named["thighL"].position - named["thighR"].position; left.y = 0; var forward = Vector3.Cross(Vector3.up, left.normalized); facing = Quaternion.LookRotation(forward, Vector3.up);
            hips = named["hips"]; spine = named["spine"]; chest = named["chest"]; neck = named["neck"]; head = named["head"]; hipsTurn = hips.rotation; chestTurn = chest.rotation; headTurn = head.rotation; hipsRest = Quaternion.Inverse(hipsTurn); chestRest = Quaternion.Inverse(chestTurn); hipsAt = hips.position;

            Limb Bend(string a, string b, string c, Vector3 end) { Vector3 folds = a[0] == 't' ? forward : -forward; return new Limb { A = named[a], B = named[b], C = named[c], Up = Vector3.Distance(named[a].position, named[b].position), Low = Vector3.Distance(named[b].position, end), Out = Quaternion.Inverse(named[a].rotation) * folds, Hinge = Quaternion.Inverse(named[a].rotation) * Vector3.Cross(named[b].position - named[a].position, folds).normalized, Fore = Quaternion.Inverse(named[b].rotation) * forward }; } // Out: where the knee or the elbow points when it folds. They are hinges: a knee looks ahead and an elbow back
            Leg Step(string s) { var foot = named["foot" + s]; float up = foot.position.y; var undo = Quaternion.Inverse(foot.rotation); return new Leg { Limb = Bend("thigh" + s, "shin" + s, "foot" + s, foot.position), Ball = undo * (forward * (up * 1.3f) + Vector3.down * up), Heel = undo * (forward * (up * -0.5f) + Vector3.down * up) }; }
            // grip: the end of his hand. hilt and tip: where a hilt lies in it, and a spot further up the blade, so a fist can hold it slanted the way a real one does
            Hand Fist(string s) { var h = named["hand" + s]; Vector3 along = (named["grip" + s].position - h.position).normalized, at = named["hilt" + s].position, thumb = (named["tip" + s].position - at).normalized; var undo = Quaternion.Inverse(h.rotation); return new Hand { Limb = Bend("arm" + s, "fore" + s, "hand" + s, h.position), Grip = undo * (at - h.position), Thumb = undo * thumb, Knuckles = undo * Vector3.ProjectOnPlane(along, thumb).normalized, End = undo * along, RestA = Quaternion.Inverse(named["arm" + s].rotation), RestB = Quaternion.Inverse(named["fore" + s].rotation), RestC = undo, Fore = (h.position - named["fore" + s].position).normalized }; }
            legL = Step("L"); legR = Step("R"); handL = Fist("L"); handR = Fist("R");
            foreach (var name in new[] { "tailF", "tailB", "tailL", "tailR", "tailFL", "tailFR", "tailSL", "tailSR", "tailBL", "tailBR", "gownFL", "gownFR", "gownOL", "gownOR", "gownSL", "gownSR", "gownBL", "gownBR", "capeL", "capeB", "capeR", "scarfL", "scarfR", "hairB", "hairL", "hairR" }) // tails and gowns hang from the hips, capes and scarves from the chest, hair from the head
            {
                if (!named.ContainsKey(name + "0")) continue; var links = new[] { named[name + "0"], named[name + "1"], named[name + "2"] }; var on = name[0] == 't' || name[0] == 'g' ? hips : name[0] == 'h' ? head : chest; var c = new Cloth { On = on, OnTurn = on.rotation, OnAt = on.position, Body = on != hips, Round = name[0] == 'g', Sheet = on == hips && name.Length > 5, Room = name.Length > 5 ? 0.165f : 0.13f /* between two tails beside each other the cloth goes straight, and so closer to the leg */, Bones = links, Turn = Array.ConvertAll(links, b => b.rotation), Now = new Vector3[4], Was = new Vector3[4] };
                c.Rest = new[] { links[0].position, links[1].position, links[2].position, links[2].position * 2 - links[1].position }; c.Step = Vector3.Distance(c.Rest[0], c.Rest[1]); c.Out = c.Rest[1] - hips.position; c.Out.y = 0; c.Out.Normalize(); if (c.Body) { c.Out = -forward; c.Room = 9; for (int i = 1; i < 4; i++) c.Room = Mathf.Min(c.Room, Off(c.Rest[i], hips.position, neck.position)); c.Room *= 0.92f; } cloths.Add(c);
            }
            var ring = cloths.FindAll(c => c.Sheet); float Round(Cloth c) { var o = Quaternion.Inverse(facing) * c.Out; return Mathf.Atan2(-o.x, -o.z); } ring.Sort((a, b) => Round(a).CompareTo(Round(b))); // from the front, by one side and the back, to the front again
            for (int i = 0; i < ring.Count; i++) if (i + 1 < ring.Count || ring[i].Round) panels.Add((ring[i], ring[(i + 1) % ring.Count])); // a coat is open at the front

            // The clips play on a Humanoid made from this very skeleton. The game says at what moment, so nothing here has a clock of its own
            var animator = body.GetComponent<Animator>(); if (animator == null) animator = body.AddComponent<Animator>(); animator.avatar = Human.Of(model, body, named, facing); animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Puppet"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual); mixer = AnimationMixerPlayable.Create(graph, 0); AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(mixer); graph.Play();
            bones = Array.ConvertAll(joints, n => named[n]); pose = new Quaternion[bones.Length]; arms = new Quaternion[bones.Length]; last = new Quaternion[bones.Length]; before = new Quaternion[bones.Length]; settles = new Settle[bones.Length];
        }

        public void Dispose() { if (graph.IsValid()) graph.Destroy(); }
        /// <summary>Where a fist is, which way a blade leaves it, which way its knuckles face, and how far the wrist is bent: toward the thumb, and toward the palm. Only for the tools that take a look at it.</summary>
        public (Vector3 at, Vector3 blade, Vector3 knuckles, float thumb, float palm) FistOf(bool left)
        {
            var h = left ? handL : handR; var (thumb, palm) = Wrist(h, out _, out _, out _, out _); return (GripOf(h), BladeOf(h), h.Limb.C.rotation * h.Knuckles, thumb, left ? palm : -palm);
        }
        /// <summary>How the weapon he is drawn with is turned, seen from him. Only for the tools that measure.</summary>
        public Quaternion Drawn => held;
        /// <summary>The ball and the heel of a foot, and whether it stands. Only for the tools that measure.</summary>
        public (Vector3 ball, Vector3 heel, bool stands) SoleOf(bool left) { var l = left ? legL : legR; var foot = l.Limb.C; return (foot.position + foot.rotation * l.Ball * size, foot.position + foot.rotation * l.Heel * size, l.On && l.Go <= 0); }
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
            public bool Left => t < time;
            public float Next(float dt) { t += dt; if (t >= time) return 0; return ((((a * t + b) * t + c) * t + half) * t + speed) * t + off; }
        }

        void Blend(Figure f, float dt)
        {
            bool turned = f.Move != move || f.Arms != upper || f.Cue != cue; move = f.Move; upper = f.Arms; cue = f.Cue;
            if (fresh) { Array.Clear(settles, 0, settles.Length); hipsSettle = default; }
            else if (turned)
            {
                if (!f.Planted && f.Move != Clip.Run) for (int i = 1; i < Upper; i++) before[i] = last[i] = seen[i]; // off the floor, his legs go on from how they were seen. They stood on a spot, and the clip under them did not
                for (int i = 0; i < bones.Length; i++)
                {
                    var undo = Quaternion.Inverse(pose[i]); Spin(last[i] * undo, out var axis, out float angle); var was = before[i] * undo; float earlier = 2 * Mathf.Atan2(Vector3.Dot(new Vector3(was.x, was.y, was.z), axis), was.w); earlier = Mathf.Repeat(earlier + Mathf.PI, 2 * Mathf.PI) - Mathf.PI; settles[i] = Settle.Begin(axis, angle, earlier, lastStep, (float)(i >= Upper && f.ArmsEase > 0 ? f.ArmsEase : f.Ease));
                }
                Vector3 gap = hipsLast - hipsPose, way = gap.normalized; hipsSettle = Settle.Begin(way, gap.magnitude, Vector3.Dot(hipsBefore - hipsPose, way), lastStep, (float)f.Ease);
            }
            for (int i = 0; i < bones.Length; i++) { float left = settles[i].Next(dt); if (left != 0) pose[i] = Quaternion.AngleAxis(left * Mathf.Rad2Deg, settles[i].Way) * pose[i]; }
            hipsPose += hipsSettle.Way * hipsSettle.Next(dt); if (dt <= 0 && !fresh) return;
            if (fresh) { Array.Copy(pose, before, pose.Length); hipsBefore = hipsPose; } else { Array.Copy(last, before, last.Length); hipsBefore = hipsLast; }
            Array.Copy(pose, last, pose.Length); hipsLast = hipsPose; lastStep = dt;
        }
        static float Supple(float angle) => angle < 25 ? angle : 25 + 25 * (1 - Mathf.Exp((25 - angle) / 25)); // never past 50 degrees, and it does not stop dead there
        static void Spin(Quaternion q, out Vector3 axis, out float angle) { if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); var v = new Vector3(q.x, q.y, q.z); float n = v.magnitude; angle = 2 * Mathf.Atan2(n, q.w); axis = n > 1e-6f ? v / n : Vector3.up; }

        // ---------- All of it, in order ----------
        public void Pose(Figure f, float dt, ModelDrawer models)
        {
            still = dt <= 0; beat = still ? 0 : (float)f.Beat; size = (float)f.Size; var m = ShapeDrawer.Flip(f.Body); Vector3 up = ((Vector3)m.GetColumn(1)).normalized, ahead = ((Vector3)m.GetColumn(2)).normalized * (f.Away ? 1 : -1), across = Vector3.Cross(up, ahead);
            root.localScale = Vector3.one * size; root.SetPositionAndRotation(m.GetColumn(3), Quaternion.LookRotation(ahead, up)); float floor = (float)f.Floor;

            Sample(f.Move, f.At, pose, out hipsPose);
            if (f.Arms != Clip.None) // his legs do one thing and the rest of him another. The back goes by how it stands in the room, not by how the hips swing under it
            {
                Sample(f.Arms, f.ArmsAt, arms, out _); var back = Quaternion.Inverse(pose[Hips]) * Quaternion.Slerp(pose[Hips] * pose[Upper], arms[Hips] * arms[Upper], 0.85f); float far = Quaternion.Angle(pose[Upper], back); pose[Upper] = Quaternion.Slerp(pose[Upper], back, Supple(far) / Mathf.Max(1, far)); /* but a back only turns and bends so far: a cut out of a slide is made lying back */ for (int i = Upper + 1; i < pose.Length; i++) pose[i] = arms[i];
            }
            Blend(f, beat); hips.localPosition = hipsPose; for (int i = 0; i < bones.Length; i++) bones[i].localRotation = pose[i];
            Back(); Hip(legL.Limb, -1); Hip(legR.Limb, 1); Joint(legL.Limb); Joint(legR.Limb); Ankle(legL); Ankle(legR); Joint(handL.Limb); Joint(handR.Limb);

            // What the moment adds: a jolt, a lean, and his eyes on where he is going
            if (f.Sink != 0) hips.position -= Vector3.up * Mathf.Min((float)f.Sink * size, Mathf.Max(0, hips.position.y - floor - 0.56f * size)); // no lower than his legs can fold under him
            if (f.Bow != 0 || f.Twist != 0 || f.Side != 0) { var half = Quaternion.AngleAxis((float)f.Twist * -28.6f, up) * Quaternion.AngleAxis((float)f.Side * -28.6f, ahead) * Quaternion.AngleAxis((float)f.Bow * 28.6f, across); spine.rotation = half * spine.rotation; chest.rotation = half * chest.rotation; }
            if (f.Gaze > 0) { var level = Vector3.ProjectOnPlane(ahead, Vector3.up); if (level.sqrMagnitude > 0.05f) { var to = Quaternion.LookRotation(level, Vector3.up) * Quaternion.Inverse(facing) * headTurn; float g = (float)f.Gaze; neck.rotation = Quaternion.Slerp(Quaternion.identity, to * Quaternion.Inverse(head.rotation), g * 0.4f) * neck.rotation; head.rotation = Quaternion.Slerp(head.rotation, to, g * 0.7f); } }
            Neck(); if (f.Nod != 0) head.rotation = Quaternion.AngleAxis((float)f.Nod * 57.3f, across) * head.rotation;

            if (!f.Aloft && floor > -9) { float low = Mathf.Max(Low(legL, floor), Low(legR, floor)); if (low > 0) hips.position += Vector3.up * Mathf.Min(low, 0.3f * size); }
            Stand(legL, legR, f, floor); Stand(legR, legL, f, floor); for (int i = 1; i < Upper; i++) seen[i] = bones[i].localRotation; Hands(f);
            Steadied(); var turn = hips.rotation * Quaternion.Inverse(hipsTurn); var hip = hips.position;
            Held(handR, f, f.Right, f.TrailRight, models, hip); Held(handL, f, f.Left, f.TrailLeft, models, hip);
            if (Night.Now != null && Role != Role.Hero && !f.Hidden && f.Gone <= 0 && f.Move != Clip.Fall && f.Move != Clip.Crumple) Eyes(f, models);
            Swing(turn, hip, dt, Mathf.InverseLerp(0.5f, 0.2f, (turn * Vector3.up).y), floor); fresh = false; lastHip = hip;
            Color wash = ShapeDrawer.ToColor(f.Tint); wash.a = (float)f.Tinted; block.SetVector(tint, Vector4.one); block.SetVector(over, wash); block.SetVector(more, new Vector4(0.6f, 0, (float)f.Gone)); block.SetFloat(floorAt, floor < -9 || f.Gone > 0.5 ? -99 : floor); skin.SetPropertyBlock(block); if (skin.enabled == f.Hidden) skin.enabled = !f.Hidden;
        }

        void Eyes(Figure f, ModelDrawer models)
        {
            var q = head.rotation * Quaternion.Inverse(headTurn) * facing; Vector3 ahead = q * Vector3.forward, mid = head.position + q * new Vector3(0, 0.10f, 0.12f) * size, side = q * Vector3.right * (0.045f * size);
            models.Eyes(mid - side, mid + side, ahead, size, Color.Lerp(Role == Role.King ? new Color(1, 0.30f, 0.16f) : new Color(0.66f, 0.55f, 1), new Color(1, 0.16f, 0.08f), (float)f.Heat * 2)); // red when his blow is one you cannot parry
        }

        // Bends a limb of two bones so its end gets to a spot. The knee or elbow stays on the side it is on, as far as a knee or an elbow can be there. A limb that is nearly straight says nothing about
        // its side, and a clip that is on its way to another one may say something no joint can do. Then it goes by how the bone itself is turned
        void Reach(Limb l, Vector3 to, Vector3 elbow = default)
        {
            Vector3 from = l.A.position, joint = l.B.position, end = l.C.position, way = to - from; float a = l.Up * size, b = l.Low * size, n = Mathf.Clamp(way.magnitude, Mathf.Sqrt(a * a + b * b - 1.72f * a * b) /* folded 150 degrees: calf on thigh */, (a + b) * 0.998f); if (way == Vector3.zero) return; way.Normalize();
            Vector3 line = (end - from).normalized, juts = Vector3.ProjectOnPlane(joint - from, line), own = Vector3.Cross(l.A.rotation * l.Hinge, line).normalized; float aside = Mathf.Clamp(Vector3.SignedAngle(own, juts, line), -Aside, Aside) * Mathf.Clamp01(juts.magnitude / (0.15f * a));
            var pole = Quaternion.FromToRotation(line, way) * Quaternion.AngleAxis(aside, line) * own; pole = Vector3.ProjectOnPlane(pole, way); if (elbow != Vector3.zero) pole = pole.normalized * Mathf.Max(0, 1 - elbow.magnitude) + Vector3.ProjectOnPlane(elbow, way); if (pole.sqrMagnitude < 1e-6f) pole = Vector3.ProjectOnPlane(root.forward, way); pole.Normalize();
            float along = (n * n + a * a - b * b) / (2 * n), off = Mathf.Sqrt(Mathf.Max(0, a * a - along * along)); Vector3 bend = from + way * along + pole * off; var keep = l.C.rotation;
            l.A.rotation = Quaternion.FromToRotation(joint - from, bend - from) * l.A.rotation;
            Vector3 bone = (bend - from).normalized, folds = Vector3.ProjectOnPlane(bend - (from + way * n), bone); float over = Vector3.SignedAngle(Vector3.ProjectOnPlane(l.A.rotation * l.Out, bone), folds, bone); over -= Mathf.Clamp(over, -Aside, Aside); if (over != 0) l.A.rotation = Quaternion.AngleAxis(over * Mathf.Clamp01(folds.magnitude / (0.15f * b)), bone) * l.A.rotation; // the thigh or the upper arm rolls along, or the joint would fold sideways
            l.B.rotation = Quaternion.FromToRotation(l.C.position - l.B.position, from + way * n - l.B.position) * l.B.rotation; l.C.rotation = keep;
        }

        // A blend goes the shortest way from one pose to the next, and that can lead through one no back and no hip can do
        void Back()
        {
            var q = Quaternion.Inverse(hips.rotation * hipsRest) * (chest.rotation * chestRest); float turn = Twist(q, Vector3.up), over = Over(turn, -48, 48); Quaternion swing = q * Quaternion.Inverse(Quaternion.AngleAxis(turn, Vector3.up)); swing.ToAngleAxis(out float bend, out var axis); if (bend > 180) { bend = 360 - bend; axis = -axis; } float bent = Over(bend, 0, 70); if (over == 0 && bent <= 0) return;
            var to = Quaternion.AngleAxis(bend - bent, axis) * Quaternion.AngleAxis(turn - over, Vector3.up); var fix = hips.rotation * hipsRest * to * Quaternion.Inverse(chest.rotation * chestRest); spine.rotation = fix * spine.rotation;
        }
        void Neck() // he looks where he goes, but not over his own shoulder
        {
            var q = Quaternion.Inverse(chest.rotation * chestRest) * (head.rotation * Quaternion.Inverse(headTurn)); float over = Over(Twist(q, Vector3.up), -68, 68); if (over != 0) head.rotation = Quaternion.AngleAxis(-over, chest.rotation * chestRest * Vector3.up) * head.rotation;
        }
        void Hip(Limb l, float side)
        {
            var body = hips.rotation * hipsRest * facing; Vector3 way = Quaternion.Inverse(body) * (l.B.position - l.A.position); float raised = Mathf.Atan2(way.z, -way.y) * Mathf.Rad2Deg, over = Over(raised, -38, 128) * Mathf.Clamp01(new Vector2(way.y, way.z).magnitude / way.magnitude * 3 - 1); /* a leg that is out to the side is neither ahead nor behind */ if (over != 0) { var keep = l.C.rotation; l.A.rotation = Quaternion.AngleAxis(over, body * Vector3.right) * l.A.rotation; l.C.rotation = keep; }
        }

        void Ankle(Leg l)
        {
            var foot = l.Limb.C; Vector3 shin = (l.Limb.B.position - foot.position).normalized, toes = foot.rotation * (l.Ball - l.Heel).normalized; float over = Over(90 - Vector3.Angle(toes, shin), -62, 32); if (over != 0) { foot.rotation = Quaternion.AngleAxis(-over, Vector3.Cross(toes, shin).normalized) * foot.rotation; toes = foot.rotation * (l.Ball - l.Heel).normalized; }
            Vector3 ahead = Vector3.ProjectOnPlane(l.Limb.B.rotation * l.Limb.Fore, shin); over = Over(Vector3.SignedAngle(ahead, Vector3.ProjectOnPlane(toes, shin), shin), -35, 35) * Mathf.Clamp01(Vector3.ProjectOnPlane(toes, shin).magnitude * 2); if (over != 0) foot.rotation = Quaternion.AngleAxis(-over, shin) * foot.rotation;
        }

        const float Aside = 30;
        void Joint(Limb l) => Reach(l, l.C.position); // the same pose, with the joint where a joint can be

        // ---------- 3. Feet ----------
        // The ball of a foot that is down stays where it is while he turns, leans, is pushed or lifts his heel. When it has fallen too far behind he takes
        // a step, one foot at a time
        // How much higher his hips have to be for this leg to fit under them without folding the knee past what it can
        float Low(Leg l, float floor)
        {
            Vector3 hip = l.Limb.A.position, ankle = l.Limb.C.position; float a = l.Limb.Up * size, b = l.Limb.Low * size, least = a * a + b * b - 1.45f * a * b, flat = new Vector2(hip.x - ankle.x, hip.z - ankle.z).sqrMagnitude, sole = Mathf.Min((l.Limb.C.rotation * l.Ball).y, (l.Limb.C.rotation * l.Heel).y) * size; return Mathf.Max(ankle.y, floor - sole) + Mathf.Sqrt(Mathf.Max(0, least - flat)) - hip.y;
        }
        void Stand(Leg l, Leg other, Figure f, float floor)
        {
            bool runs = f.Move == Clip.Run; Vector3 ankle = l.Limb.C.position, ball = l.Limb.C.rotation * l.Ball * size, foot = ankle + ball; float limit = (runs ? 0.4f : 0.2f) * size, low = Mathf.Min(ball.y, (l.Limb.C.rotation * l.Heel).y * size); floor += (float)f.Rise * (foot.z - root.position.z); if (f.Aloft || floor < -9) { l.On = l.Down = false; l.Go = 0; l.Was = foot - root.position; return; }
            if (!f.Planted && !runs) // off the floor, into a jump or a slide: from where his foot was, not straight to where the clip has it
            {
                l.On = false; l.Go = 0;
            }
            else
            {
                var own = foot - root.position; float speed = beat > 0 ? Vector3.ProjectOnPlane(own - l.Was, Vector3.up).magnitude / beat : 0; if (beat > 0 || fresh) { l.Down = ankle.y + (float)f.Sink * size + low < floor + (runs ? 0.03f : 0.05f) * size && (runs ? Clips.RunsOn(l == legL, f.At) : speed < 1.6f * size); l.Was = own; } bool down = l.Down;
                if (fresh) { l.On = down; l.Held = foot; l.Go = 0; }
                float far = Vector3.ProjectOnPlane(l.Held - foot, Vector3.up).magnitude;
                l.Late = l.On && !runs && far > 0.05f * size ? l.Late + beat : 0;
                bool behind = runs && Vector3.Dot(l.Held - l.Limb.A.position, root.forward) < -0.62f * size; // on the run a foot that is this far back has left the floor, whatever a blend out of a jump makes of it
                if (l.On && (behind || !down || (far > limit || l.Late > 0.22f) && (other.Go < 0.3f || far > limit * 2.4f))) { l.On = false; l.Off = l.Held - foot; l.Off.y = 0; l.Go = l.Off.magnitude > 1.5f ? 0 : 1; l.Late = 0; }
                if (l.On) { foot.x = l.Held.x; foot.z = l.Held.z; }
                else if (l.Go > 0) { l.Go = Mathf.Max(0, l.Go - beat / 0.15f); float k = l.Go * l.Go * (3 - 2 * l.Go); foot += l.Off * k; if (down && !runs) foot.y += Mathf.Sin(l.Go * Mathf.PI) * Mathf.Min(0.13f * size, l.Off.magnitude * 0.45f); }
                if (!l.On && (l.Go <= 0 || runs) && down && !(runs && Vector3.Dot(foot - l.Limb.A.position, root.forward) < -0.3f * size)) { l.On = true; l.Held = foot; }
            }
            var to = foot - ball; to.y = Mathf.Max(to.y, floor - low); if ((to - ankle).sqrMagnitude > 1e-6f) Reach(l.Limb, to);
            for (int i = 0; i < 2; i++) // a shin leans only so far over a foot. After that the heel comes up, and he stands on the ball of it
            {
                var sole = l.Limb.C; Vector3 toes = sole.rotation * (l.Ball - l.Heel).normalized, shin = (l.Limb.B.position - sole.position).normalized; float over = 90 - Vector3.Angle(toes, shin) - 35; if (over <= 0) break;
                Vector3 stays = sole.position + sole.rotation * l.Ball * size; sole.rotation = Quaternion.AngleAxis(-over, Vector3.Cross(toes, shin).normalized) * sole.rotation; Reach(l.Limb, stays - sole.rotation * l.Ball * size);
            }
            if (!l.On) Ankle(l);
        }

        // ---------- 4. Hands ----------
        float apart = 0.17f; // between his hands on a hilt
        public const float Under = 0.05f; // a sword's hilt is for two hands: the right one goes right under the guard, which is this far from the middle, and the left one at the end
        Vector3 GripOf(Hand h) => h.Limb.C.position + h.Limb.C.rotation * h.Grip * size;
        Vector3 BladeOf(Hand h) => h.Limb.C.rotation * h.Thumb;

        // Brings a fist to a spot with its blade pointing some way. weight: 0 leaves the clip as it is
        void Put(Hand h, Vector3 to, Vector3 aim, float weight, Vector3 edge = default, bool kept = false, Vector3 elbow = default, Hand lead = null)
        {
            if (weight <= 0) return; var hand = h.Limb.C; var from = BladeOf(h); var turn = aim == Vector3.zero ? hand.rotation : Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, aim), weight) * hand.rotation; if (edge != Vector3.zero && aim != Vector3.zero) turn = Quaternion.Slerp(hand.rotation, Quaternion.LookRotation(aim, edge) * Quaternion.Inverse(Quaternion.LookRotation(h.Thumb, h.Knuckles)), weight); if (kept) turn = Steady(h, turn, edge == Vector3.zero ? weight : 0); to = Vector3.Lerp(GripOf(h), to, weight);
            Reach(h.Limb, to - turn * h.Grip * size, elbow); var fore = h.Limb.B;
            for (int i = 0; lead != null && i < 2; i++) // a hand that only helps may sit on the shaft any way round, so it turns to where its wrist is straight. It slides round there, next to the other hand, and never jumps
            {
                Vector3 shaft = turn * h.Thumb, arm = Vector3.ProjectOnPlane((hand.position - fore.position).normalized, shaft), other = Vector3.ProjectOnPlane(lead.Limb.C.rotation * lead.End, shaft); float sits = Vector3.SignedAngle(other, Vector3.ProjectOnPlane(turn * h.End, shaft), shaft), to0 = sits + Over(Vector3.SignedAngle(Vector3.ProjectOnPlane(turn * h.End, shaft), arm, shaft), -20, 20) * Mathf.Clamp01(arm.magnitude * 2) * weight;
                if (gripped > 0 && !fresh && h.Sat > -999) { float most = 900 * beat; to0 = h.Sat + Mathf.Clamp(Mathf.DeltaAngle(h.Sat, to0), -most, most); } h.Sits = to0; turn = Quaternion.AngleAxis(Mathf.DeltaAngle(sits, to0), shaft) * turn; Reach(h.Limb, to - turn * h.Grip * size, elbow);
            }
            for (int i = 0; elbow == Vector3.zero && i < 2; i++) // a forearm turns a quarter either way. For more than that the elbow swings out or in, round the line from his shoulder to his hand
            {
                Vector3 line = (hand.position - h.Limb.A.position).normalized; float over = Over(Turns(h, turn), -75, 75) * weight, share = Vector3.Dot(line, (hand.position - fore.position).normalized); if (Mathf.Abs(over) < 0.5f || share < 0.3f) break;
                var stays = hand.rotation; h.Limb.A.rotation = Quaternion.AngleAxis(Mathf.Clamp(over / share, -50, 50), line) * h.Limb.A.rotation; hand.rotation = stays;
            }
            if (aim == Vector3.zero) { float past = Over(Turns(h, turn), -85, 85); if (past != 0) turn = Quaternion.AngleAxis(-past, (hand.position - fore.position).normalized) * turn; } // a clip's own hand gives up what is still left over
            Vector3 along = (hand.position - fore.position).normalized; float roll = Turns(h, turn) - Turns(h, hand.rotation); // the way round that a forearm can go, which need not be the shortest
            if (kept) { float was = h.Roll; h.Roll = roll; if (h.Hold <= 0 || fresh || still) { if (!still) h.Over = 0; } else { if (Mathf.Abs(roll - was) > 180) h.Over += roll > was ? -360 : 360; h.Over = Mathf.MoveTowards(h.Over, 0, beat * 2400); } roll += h.Over; } // past half a turn it is shorter the other way round, but he gets there in a few frames and not in one
            fore.rotation = Quaternion.AngleAxis(roll * 0.5f, along) * fore.rotation; hand.rotation = turn; // half of what the wrist turns, the forearm does
        }

        // How far his forearm is turned with the hand like this: 0 with the thumb up when he bends his elbow, and about 85 degrees either way is all there is. Past half a turn it keeps counting the way it went, so that it does not go from one end to the other in a frame. Seen along the forearm, from the hinge in his elbow
        float Turns(Hand h, Quaternion hand)
        {
            var bend = Quaternion.Inverse(h.Limb.A.rotation * h.RestA) * (h.Limb.B.rotation * h.RestB); float near = fresh ? 0 : h.Turned * 0.6f; return near + Mathf.DeltaAngle(near, Twist(Quaternion.Inverse(Quaternion.FromToRotation(h.Fore, bend * h.Fore)) * bend, h.Fore) + Twist(Quaternion.Inverse(h.Limb.B.rotation * h.RestB) * (hand * h.RestC), h.Fore));
        }
        static float Twist(Quaternion q, Vector3 axis) => Mathf.DeltaAngle(0, 2 * Mathf.Atan2(q.x * axis.x + q.y * axis.y + q.z * axis.z, q.w) * Mathf.Rad2Deg);

        // Where a blade points says nothing about how it is rolled, and not everybody says which way the edge faces. Taken afresh every frame, that flips over whenever the clip's own hand points nearly the
        // other way, so it may not roll faster than a wrist does
        Quaternion Steady(Hand h, Quaternion turn, float weight)
        {
            var home = Quaternion.Inverse(root.rotation); var now = home * turn; if (fresh || !h.Known) h.Was = home * h.Limb.C.rotation; Vector3 way = now * h.Thumb;
            (now * Quaternion.Inverse(Quaternion.FromToRotation(h.Was * h.Thumb, way) * h.Was)).ToAngleAxis(out float roll, out var axis); roll = Mathf.DeltaAngle(0, roll) * Mathf.Sign(Vector3.Dot(axis, way)); float most = 540 * beat;
            now = Quaternion.AngleAxis((Mathf.Clamp(roll, -most, most) - roll) * Mathf.Clamp01(weight * 1.2f), way) * now; h.Was = now; h.Known = true; return root.rotation * now;
        }

        // A wrist goes only so far: about 20 degrees to the thumb, 40 the other way and 60 to either side. What a clip or the game asks for past that, the blade gives up instead, softly, so that it never sticks at the limit
        static float Over(float a, float low, float high) { float e = a > high ? a - high : a < low ? a - low : 0; return e * Mathf.Abs(e) / (Mathf.Abs(e) + 10); }
        void Bounds(Hand h, float room = 0)
        {
            var (thumb, palm) = Wrist(h, out var fore, out var straight, out var up, out var side); float less = Over(thumb, -36 - room, 18 + room), flat = Over(palm, -48 - room, 48 + room); if (less == 0 && flat == 0) return;
            Vector3 swing = Vector3.Cross(fore, up) * (thumb - less) + Vector3.Cross(fore, side) * (palm - flat); h.Limb.C.rotation = Quaternion.AngleAxis(swing.magnitude, swing.normalized) * straight;
        }

        // How far a hand is bent from its forearm, in degrees toward the thumb and toward the palm's side. straight: the same hand with no bend in the wrist, and there up and side are where the thumb and the palm are
        (float thumb, float palm) Wrist(Hand h, out Vector3 fore, out Quaternion straight, out Vector3 up, out Vector3 side)
        {
            var turn = h.Limb.C.rotation; fore = (h.Limb.C.position - h.Limb.B.position).normalized; Vector3 end = turn * h.End, axis = Vector3.Cross(fore, end).normalized; float bent = Vector3.Angle(fore, end);
            straight = Quaternion.AngleAxis(-bent, axis) * turn; up = Vector3.ProjectOnPlane(straight * h.Thumb, fore).normalized; side = Vector3.Cross(fore, up); return (Vector3.Dot(axis, Vector3.Cross(fore, up)) * bent, Vector3.Dot(axis, Vector3.Cross(fore, side)) * bent);
        }

        void Hands(Figure f)
        {
            foreach (var h in new[] { handL, handR }) { h.Sat = gripped > 0 ? h.Sits : -9999; if (gripped <= 0) h.Sits = -9999; }
            apart = f.Right == Part.Hammer ? 0.22f : f.Right == Part.Sword ? 0.14f : 0.17f; float let = Mathf.Clamp((float)f.Ease, 0.05f, 0.13f); // a cut takes its hand back as fast as it takes the rest of him
            Keep(handR, f.HoldRight, V(f.HandRight) + (f.Near ? chest.position - root.position : Vector3.zero), V(f.AimRight), V(f.EdgeRight), let, f.Near ? 2 : f.Stuck ? 3 : 0);
            Keep(handL, f.HoldLeft, V(f.HandLeft), V(f.AimLeft), Vector3.zero, let); aimed = fresh ? 0 : f.Aimed > 0 ? Mathf.Min((float)f.Aimed, aimed + beat / 0.03f) : Mathf.MoveTowards(aimed, 0, beat / 0.1f); if (f.Aimed > 0) { through = root.InverseTransformPoint(V(f.Through)); aims = f.Other; }
            if (f.Grip <= 0) { if (f.HoldRight <= 0) Put(handR, GripOf(handR), Vector3.zero, 1); if (f.HoldLeft <= 0) Put(handL, GripOf(handL), Vector3.zero, 1); } // as the clip has them, but with the elbow where such a forearm can have it
            if (f.Right != Part.None && (f.Right != Part.Lance || f.HoldRight <= 0) && !f.Stuck) Bounds(handR); if (f.Left != Part.Shield) Bounds(handL); if (f.Right == Part.None) Bounds(handR);
            gripped = fresh ? (float)f.Grip : Mathf.MoveTowards(gripped, (float)f.Grip, beat / 0.1f);
            Hand main = f.Other ? handL : handR, off = main == handR ? handL : handR; Hand meets = aimed <= 0 ? null : aims ? handL : handR; Vector3 spot = root.TransformPoint(through);
            if (meets != null) // his blade has to cross this spot, with a hand's room at either end
            {
                Vector3 grip = GripOf(meets), way = (spot - grip).normalized; float far = Mathf.Clamp(Vector3.Distance(spot, grip), 0.45f * size, 0.85f * size); var other = gripped > 0.5f && meets == main ? off : null; if (fresh || !met) { met = true; Start(); for (float step = 32; step > 2; step /= 2) for (int i = 0; i < 2; i++) Search(step); } else if (f.Aimed > 0 && beat > 0) Search(4);
                Cross(round, aimed); void Cross(Vector3 by, float weight) { Vector3 to = spot - Quaternion.AngleAxis(by.x, root.up) * Quaternion.AngleAxis(by.y, root.right) * way * (far * (1 + by.z / 100)), shoulder = meets.Limb.A.position; to = shoulder + Vector3.ClampMagnitude(to - shoulder, (meets.Limb.Up + meets.Limb.Low) * size * 0.97f); Put(meets, to, (spot - to).normalized, weight); }
                // There are many ways to hold a blade across a spot. From the clip's own, step by step to one where his wrists, his forearms and his shoulders are all within what they can do
                void Search(float step)
                {
                    Keep(0); float best = Try(round); for (int axis = 0; axis < 3; axis++) foreach (int sign in signs) { var by = round; by[axis] = Mathf.Clamp(by[axis] + sign * step, axis < 2 ? -70 : -40, axis < 2 ? 70 : 40); float pain = Try(by); if (pain < best - 0.01f) { best = pain; round = by; } } Keep(1);
                }
                void Start() // the spot to search from: the best of a few all round, or it may end in the nearest dip and not the deepest
                {
                    round = default; Keep(0); float best = float.MaxValue; var from = Vector3.zero; for (int across = -1; across <= 1; across++) for (int high = -1; high <= 1; high++) { var by = new Vector3(high * 45, across * 45, 0); float pain = Try(by); if (pain < best) { best = pain; from = by; } } Keep(1); round = from;
                }
                void Keep(int back) { for (int i = 0; i < armBones.Length; i++) if (back == 0) kept[i] = bones[armBones[i]].localRotation; else bones[armBones[i]].localRotation = kept[i]; }
                float Try(Vector3 by) { Keep(1); Cross(by, 1); float pain = Pain(meets) + by.sqrMagnitude * 0.02f; if (other != null) { Vector3 aim = BladeOf(meets), to = GripOf(meets) - aim * (apart * size); Put(other, to, aim, 1, lead: meets); pain += Pain(other) + (GripOf(other) - to).sqrMagnitude / (size * size) * 40000; } return pain; }
            }
            else met = false;
            if (meets != null && (f.Aimed > 0 || gripped <= 0)) Bounds(meets, f.Aimed > 0 ? 15 : 0);
            if (gripped > 0) // the hilt goes where both his arms can get to it, and the blade still crosses that spot
            {
                Vector3 aim = BladeOf(main), at = GripOf(main); Vector3 mainWrist = main.Limb.C.position - at, offWrist = -(Quaternion.FromToRotation(BladeOf(off), aim) * off.Limb.C.rotation * off.Grip) * size;
                for (int i = 0; i < 6; i++) { at = Near(off, at - aim * (apart * size) + offWrist) - offWrist + aim * (apart * size); at = Near(main, at + mainWrist) - mainWrist; if (meets == main) aim = Vector3.Slerp(aim, (spot - at).normalized, aimed); }
                Put(main, at, aim, gripped); aim = BladeOf(main); at = GripOf(main); Put(off, at - aim * (apart * size), aim, gripped, lead: main);
                for (int i = 0; i < 5; i++) // where that opens either wrist too far, the hilt swings round the first hand to meet it
                {
                    Vector3 swing = (Strain(off, aim) + Strain(main, aim)) * (0.6f * gripped * (1 - aimed)); if (swing.magnitude < 0.5f) break; // both wrists have a say, or what helps the one breaks the other
                    aim = Quaternion.AngleAxis(swing.magnitude, swing.normalized) * aim; Put(main, at, aim, gripped); aim = BladeOf(main); at = GripOf(main); Put(off, at - aim * (apart * size), aim, gripped, lead: main);
                }
                if (f.Aimed <= 0) { Bounds(main); if (gripped >= 1) { aim = BladeOf(main); Put(off, GripOf(main) - aim * (apart * size), aim, 1, lead: main); } } if (gripped < 1) Bounds(off); else if (f.Aimed <= 0) for (int i = 0; i < 2; i++) { Bounds(off); Reach(off.Limb, GripOf(main) - BladeOf(main) * (apart * size) - off.Limb.C.rotation * off.Grip * size); } // and where that is not enough his wrist has the last word. A hand that is letting go is free again
                if (f.Aimed > 0 && gripped >= 1) for (int i = 0; i < 2; i++) { Bounds(main, 8); Bounds(off, 8); Reach(off.Limb, GripOf(main) - BladeOf(main) * (apart * size) - off.Limb.C.rotation * off.Grip * size); } // also when he meets a blade, where he may go a bit further
            }
        }
        // How far a joint of this arm is past where it is comfortable
        float Pain(Hand h)
        {
            var (thumb, palm) = Wrist(h, out _, out _, out _, out _); Vector3 arm = Quaternion.Inverse(chest.rotation * chestRest * facing) * (h.Limb.B.position - h.Limb.A.position).normalized; float Past(float v, float low, float high) { float e = v > high ? v - high : v < low ? low - v : 0; return e * e; }
            return Past(thumb, -30, 15) + Past(palm, -40, 40) + Past(Turns(h, h.Limb.C.rotation), -70, 70) + Past(Mathf.Asin(Mathf.Clamp(arm.x * (h == handL ? 1 : -1), -1, 1)) * Mathf.Rad2Deg, -90, 30);
        }
        readonly Quaternion[] kept = new Quaternion[6]; static readonly int[] signs = { -1, 1 }; Vector3 round; bool met; // round: how far the blade is turned from the clip's about the spot where two of them meet, across and up, and how much further out his fist is

        // The turn, in degrees round an axis, that would take a hilt back to where this wrist can follow
        static Vector3 Strain(Hand h, Vector3 aim)
        {
            Vector3 arm = (h.Limb.C.position - h.Limb.B.position).normalized, end = h.Limb.C.rotation * h.End; float over = Over(-Mathf.Asin(Mathf.Clamp(Vector3.Dot(arm, Vector3.ProjectOnPlane(aim, end).normalized), -1, 1)) * Mathf.Rad2Deg, -38, 26); return Vector3.Cross(arm, aim).normalized * -over;
        }
        Vector3 Near(Hand h, Vector3 wrist) { var shoulder = h.Limb.A.position; return shoulder + Vector3.ClampMagnitude(wrist - shoulder, (h.Limb.Up + h.Limb.Low) * size * 0.985f); }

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
        // His arms are worked out afresh every frame, and now and then another answer is suddenly the better one. No arm is somewhere else from one frame to the next, so it goes over from where it was
        void Steadied()
        {
            bool jumps = false; float most = Mathf.Max(45, 2700 * beat); if (fresh) Array.Clear(offs, 0, offs.Length);
            for (int i = 0; i < armBones.Length; i++) { var q = bones[armBones[i]].localRotation; float left = offs[i].Next(beat); solved[i] = q; if (left != 0) q = Quaternion.AngleAxis(left * Mathf.Rad2Deg, offs[i].Way) * q; jumps |= !fresh && beat > 0 && Quaternion.Angle(shown[i], q) > most; bones[armBones[i]].localRotation = q; }
            for (int i = 0; i < armBones.Length; i++)
            {
                if (jumps) { Spin(shown[i] * Quaternion.Inverse(solved[i]), out var axis, out float angle); offs[i] = Settle.Begin(axis, angle, angle, beat, aimed > 0 ? 0.05f : 0.11f); bones[armBones[i]].localRotation = Quaternion.AngleAxis(offs[i].Next(beat) * Mathf.Rad2Deg, axis) * solved[i]; }
            }
            if (jumps || offs[0].Left || offs[3].Left) { Joint(handL.Limb); Joint(handR.Limb); Bounds(handL); Bounds(handR); } // on the way there an elbow is still a hinge, and a wrist has its limits too
            for (int i = 0; i < armBones.Length; i++) shown[i] = bones[armBones[i]].localRotation;
            foreach (var h in new[] { handL, handR }) h.Turned = Turns(h, h.Limb.C.rotation);
        }
        readonly Quaternion[] seen = new Quaternion[Upper]; // his legs, as they were drawn
        readonly Settle[] offs = new Settle[6]; readonly Quaternion[] shown = new Quaternion[6], solved = new Quaternion[6];
        static float Eased(float k) => k * k * (3 - 2 * k);

        void Held(Hand h, Figure f, Part part, bool cuts, ModelDrawer models, Vector3 home)
        {
            if (part == Part.None) { h.Trail.Clear(); return; }
            Vector3 grip = GripOf(h); var way = Quaternion.LookRotation(-BladeOf(h), h.Limb.C.rotation * h.Knuckles);
            if (h == handR) held = Quaternion.Inverse(root.rotation) * way;
            Vector3 aim = way * Vector3.back; if (part == Part.Sword) grip -= aim * (Under * size); float far = size * (float)f.Long; Color wash = ShapeDrawer.ToColor(f.Tint); wash.a = (float)(f.Tinted * 0.7);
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
                c.Now[0] = At(0); c.Frame = was; c.Way = outward;
                if (dt > 0 || fresh) for (int turns = 0; turns < 2; turns++) for (int i = 1; i < 4; i++)
                {
                    var p = c.Now[i]; p = Vector3.Lerp(p, c.Now[i - 1] + (At(i) - At(i - 1)), i == 1 ? 0.30f : 0.10f); if (c.Body) p = Off(p, outward, hips.position, neck.position, c.Room * size); p = Clear(p, outward, legL.Limb, c); p = Clear(p, outward, legR.Limb, c); p = Vector3.Lerp(p, At(i), lying); if (floor > -9) p.y = Mathf.Max(p.y, floor + 0.03f);
                    c.Now[i] = c.Now[i - 1] + (p - c.Now[i - 1]).normalized * step;
                }
            }
            if (dt > 0 || fresh) Drape(1 - lying);
            foreach (var c in cloths)
                for (int i = 0; i < 3; i++) { var was = c.Frame; Vector3 rest = was * (c.Rest[i + 1] - c.Rest[i]), now = c.Now[i + 1] - c.Now[i]; var b = c.Bones[i]; b.rotation = Quaternion.FromToRotation(rest, now) * was * c.Turn[i]; if (i > 0) b.position = c.Now[i]; }
        }

        /// <summary>A knee that points between two strips would come through the cloth there, although no strip is near it. So spots all over the cloth are kept off the legs as well, and the strips around such a spot go along with it.</summary>
        void Drape(float much)
        {
            for (int turns = 0; turns < 3; turns++)
            {
                foreach (var (a, b) in panels) for (int i = 0; i < 3; i++) for (int down = 1; down <= 2; down++) for (int over = 0; over <= 4; over++)
                {
                    float v = down * 0.5f, u = over * 0.25f; var p = Vector3.Lerp(Vector3.Lerp(a.Now[i], a.Now[i + 1], v), Vector3.Lerp(b.Now[i], b.Now[i + 1], v), u); var way = Vector3.Lerp(a.Way, b.Way, u).normalized;
                    float push = Mathf.Max(Mathf.Max(Beneath(p, way, legL.Limb.A.position, legL.Limb.B.position), Beneath(p, way, legL.Limb.B.position, legL.Limb.C.position)), Mathf.Max(Beneath(p, way, legR.Limb.A.position, legR.Limb.B.position), Beneath(p, way, legR.Limb.B.position, legR.Limb.C.position))) * much; if (push <= 0) continue;
                    var by = way * push; if (i > 0) { a.Now[i] += by * ((1 - v) * (1 - u)); b.Now[i] += by * ((1 - v) * u); } a.Now[i + 1] += by * (v * (1 - u)); b.Now[i + 1] += by * (v * u);
                }
                foreach (var c in cloths) if (c.Sheet) for (int i = 1; i < 4; i++) c.Now[i] = c.Now[i - 1] + (c.Now[i] - c.Now[i - 1]).normalized * (c.Step * size);
            }
        }
        /// <summary>How far a spot on the cloth has to go out to lie on a leg. Nothing at the edge of the leg and more toward its middle, so the cloth never jumps.</summary>
        float Beneath(Vector3 p, Vector3 way, Vector3 s, Vector3 e)
        {
            float room = 0.125f * size; var d = e - s; float t = Vector3.Dot(p - s, d) / d.sqrMagnitude; if (t < 0 || t > 1) return 0; var gap = p - (s + d * t); float along = Vector3.Dot(gap, way), beside = (gap - way * along).magnitude; return beside >= room ? 0 : Mathf.Max(0, Mathf.Sqrt(room * room - beside * beside) - along);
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
