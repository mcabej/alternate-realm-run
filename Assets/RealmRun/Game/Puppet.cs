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
    public sealed partial class Puppet : IDisposable
    {
        static readonly int tint = Shader.PropertyToID("_Tint"),
            over = Shader.PropertyToID("_Over"),
            more = Shader.PropertyToID("_More"),
            floorAt = Shader.PropertyToID("_Floor");

        // from Upper on: what his arms take along
        static readonly string[] joints =
        {
            "hips",
            "thighL",
            "shinL",
            "footL",
            "thighR",
            "shinR",
            "footR",
            "spine",
            "chest",
            "neck",
            "head",
            "clavL",
            "armL",
            "foreL",
            "handL",
            "clavR",
            "armR",
            "foreR",
            "handR",
        };
        static readonly int[] armBones = { 12, 13, 14, 16, 17, 18 };
        const int Hips = 0,
            Upper = 7;
        static Dictionary<string, AnimationClip> clips; // by name

        sealed class Limb
        {
            public Transform A,
                B,
                C;
            public float Up,
                Low;
            public Vector3 Out,
                Fore,
                Hinge;
        }

        public readonly Role Role;
        public readonly string Model;
        public bool Seen;
        readonly GameObject body;
        readonly Transform root,
            hips,
            spine,
            chest,
            neck,
            head;
        readonly SkinnedMeshRenderer skin;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Leg legL,
            legR;
        readonly Hand handL,
            handR;
        readonly Hand[] fists;
        readonly List<Cloth> cloths = new List<Cloth>();
        readonly List<(Cloth a, Cloth b)> panels = new List<(Cloth, Cloth)>(); /* the cloth between two strips that hang beside each other */
        readonly Quaternion facing,
            hipsTurn,
            hipsRest,
            chestRest,
            headTurn,
            chestTurn;
        readonly Vector3 hipsAt;
        readonly Girth girth;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        readonly Dictionary<Clip, int> inputs = new Dictionary<Clip, int>();
        int playing = -1;
        readonly Transform[] bones;
        readonly Quaternion[] pose,
            arms;
        readonly Settle[] settles;
        readonly Quaternion[] last,
            before;
        Vector3 hipsPose,
            hipsLast,
            hipsBefore;
        Settle hipsSettle;
        float lastStep;
        Clip move,
            upper;
        int cue;

        // aims: whether it is his left hand that meets a blade
        Vector3 lastHip;
        bool fresh = true,
            still;
        float size = 1,
            beat,
            aimed,
            gripped;
        Vector3 through;
        Quaternion held;
        bool aims;

        /// <summary>model: the file in Models and the picture in Textures. It is the same as the role for everybody but the hero, who can look like anyone.</summary>
        public Puppet(Role role, string model, Material[] materials, Transform parent)
        {
            Role = role;
            Model = model;
            body = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Models/" + model), parent);
            body.name = model;
            root = body.transform;
            root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterials = materials;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.lightProbeUsage = LightProbeUsage.Off;
            skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
            skin.quality = SkinQuality.Bone4;
            skin.updateWhenOffscreen = true;
            var named = new Dictionary<string, Transform>();
            foreach (var t in body.GetComponentsInChildren<Transform>())
                named[t.name] = t;
            Vector3 left = named["thighL"].position - named["thighR"].position;
            left.y = 0;
            var forward = Vector3.Cross(Vector3.up, left.normalized);
            facing = Quaternion.LookRotation(forward, Vector3.up);
            hips = named["hips"];
            spine = named["spine"];
            chest = named["chest"];
            neck = named["neck"];
            head = named["head"];
            hipsTurn = hips.rotation;
            chestTurn = chest.rotation;
            headTurn = head.rotation;
            hipsRest = Quaternion.Inverse(hipsTurn);
            chestRest = Quaternion.Inverse(chestTurn);
            hipsAt = hips.position;
            girth = new Girth(named, facing);

            Limb Bend(string a, string b, string c, Vector3 end)
            {
                Vector3 folds = a[0] == 't' ? forward : -forward;
                return new Limb
                {
                    A = named[a],
                    B = named[b],
                    C = named[c],
                    Up = Vector3.Distance(named[a].position, named[b].position),
                    Low = Vector3.Distance(named[b].position, end),
                    Out = Quaternion.Inverse(named[a].rotation) * folds,
                    Hinge = Quaternion.Inverse(named[a].rotation) * Vector3.Cross(named[b].position - named[a].position, folds).normalized,
                    Fore = Quaternion.Inverse(named[b].rotation) * forward,
                };
            } // Out: where the knee or the elbow points when it folds. They are hinges: a knee looks ahead and an elbow back
            Leg Step(string s)
            {
                var foot = named["foot" + s];
                float up = foot.position.y;
                var undo = Quaternion.Inverse(foot.rotation);
                return new Leg
                {
                    Limb = Bend("thigh" + s, "shin" + s, "foot" + s, foot.position),
                    Ball = undo * (forward * (up * 1.3f) + Vector3.down * up),
                    Heel = undo * (forward * (up * -0.5f) + Vector3.down * up),
                    Top = undo * Vector3.up,
                };
            }
            // grip: the end of his hand. hilt and tip: where a hilt lies in it, and a spot further up the blade, so a fist can hold it slanted the way a real one does
            Hand Fist(string s)
            {
                var h = named["hand" + s];
                Vector3 along = (named["grip" + s].position - h.position).normalized,
                    at = named["hilt" + s].position,
                    thumb = (named["tip" + s].position - at).normalized;
                var undo = Quaternion.Inverse(h.rotation);
                return new Hand
                {
                    Limb = Bend("arm" + s, "fore" + s, "hand" + s, h.position),
                    Grip = undo * (at - h.position),
                    Thumb = undo * thumb,
                    Knuckles = undo * Vector3.ProjectOnPlane(along, thumb).normalized,
                    End = undo * along,
                    RestA = Quaternion.Inverse(named["arm" + s].rotation),
                    RestB = Quaternion.Inverse(named["fore" + s].rotation),
                    RestC = undo,
                    Fore = (h.position - named["fore" + s].position).normalized,
                    Hangs = (named["fore" + s].position - named["arm" + s].position).normalized,
                };
            }
            legL = Step("L");
            legR = Step("R");
            handL = Fist("L");
            handR = Fist("R");
            fists = new[] { handL, handR };
            foreach (
                var name in new[]
                {
                    "tailF",
                    "tailB",
                    "tailL",
                    "tailR",
                    "tailFL",
                    "tailFR",
                    "tailSL",
                    "tailSR",
                    "tailBL",
                    "tailBR",
                    "gownFL",
                    "gownFR",
                    "gownOL",
                    "gownOR",
                    "gownSL",
                    "gownSR",
                    "gownBL",
                    "gownBR",
                    "capeL",
                    "capeB",
                    "capeR",
                    "scarfL",
                    "scarfR",
                    "hairB",
                    "hairL",
                    "hairR",
                }
            ) // tails and gowns hang from the hips, capes and scarves from the chest, hair from the head
            {
                if (!named.ContainsKey(name + "0"))
                    continue;
                var links = new[] { named[name + "0"], named[name + "1"], named[name + "2"] };
                var on =
                    name[0] == 't' || name[0] == 'g' ? hips
                    : name[0] == 'h' ? head
                    : chest;
                var c = new Cloth
                {
                    On = on,
                    OnTurn = on.rotation,
                    OnAt = on.position,
                    Body = on != hips,
                    Round = name[0] == 'g',
                    Sheet = on == hips && name.Length > 5,
                    Room =
                        name.Length > 5
                            ? 0.165f
                            : 0.13f /* between two tails beside each other the cloth goes straight, and so closer to the leg */
                    ,
                    Bones = links,
                    Turn = Array.ConvertAll(links, b => b.rotation),
                    Now = new Vector3[4],
                    Was = new Vector3[4],
                };
                c.Rest = new[] { links[0].position, links[1].position, links[2].position, links[2].position * 2 - links[1].position };
                c.Step = Vector3.Distance(c.Rest[0], c.Rest[1]);
                c.Out = c.Rest[1] - hips.position;
                c.Out.y = 0;
                c.Out.Normalize();
                if (c.Body)
                {
                    c.Out = -forward;
                    c.Room = 9;
                    for (int i = 1; i < 4; i++)
                        c.Room = Mathf.Min(c.Room, Off(c.Rest[i], hips.position, neck.position));
                    c.Room *= 0.92f;
                }
                cloths.Add(c);
            }
            var ring = cloths.FindAll(c => c.Sheet);
            float Round(Cloth c)
            {
                var o = Quaternion.Inverse(facing) * c.Out;
                return Mathf.Atan2(-o.x, -o.z);
            }
            ring.Sort((a, b) => Round(a).CompareTo(Round(b))); // from the front, by one side and the back, to the front again
            // a coat is open at the front
            for (int i = 0; i < ring.Count; i++)
                if (i + 1 < ring.Count || ring[i].Round)
                    panels.Add((ring[i], ring[(i + 1) % ring.Count]));

            // The clips play on a Humanoid made from this very skeleton. The game says at what moment, so nothing here has a clock of its own
            var animator = body.GetComponent<Animator>();
            if (animator == null)
                animator = body.AddComponent<Animator>();
            animator.avatar = Human.Of(model, body, named, facing);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Puppet");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 0);
            AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(mixer);
            graph.Play();
            bones = Array.ConvertAll(joints, n => named[n]);
            pose = new Quaternion[bones.Length];
            arms = new Quaternion[bones.Length];
            last = new Quaternion[bones.Length];
            before = new Quaternion[bones.Length];
            settles = new Settle[bones.Length];
        }

        public void Dispose()
        {
            if (graph.IsValid())
                graph.Destroy();
        }

        /// <summary>Where a fist is, which way a blade leaves it, which way its knuckles face, and how far the wrist is bent: toward the thumb, and toward the palm. Only for the tools that take a look at it.</summary>
        public (Vector3 at, Vector3 blade, Vector3 knuckles, float thumb, float palm) FistOf(bool left)
        {
            var h = left ? handL : handR;
            var (thumb, palm) = Wrist(h, out _, out _, out _, out _);
            return (GripOf(h), BladeOf(h), h.Limb.C.rotation * h.Knuckles, thumb, left ? palm : -palm);
        }

        /// <summary>How far a spot is inside his body. Only for the tools that measure.</summary>
        public float Within(Vector3 at) => girth.WayOut(at, 0, size).magnitude / size;

        /// <summary>How the weapon he is drawn with is turned, seen from him. Only for the tools that measure.</summary>
        public Quaternion Drawn => held;

        /// <summary>The ball and the heel of a foot, and whether it stands. Only for the tools that measure.</summary>
        public (Vector3 ball, Vector3 heel, bool stands) SoleOf(bool left)
        {
            var l = left ? legL : legR;
            var foot = l.Limb.C;
            return (foot.position + foot.rotation * l.Ball * size, foot.position + foot.rotation * l.Heel * size, l.On && l.Go <= 0);
        }

        public void Show(bool on)
        {
            if (body.activeSelf != on)
                body.SetActive(on);
            if (!on)
                fresh = true;
        }

        static Vector3 V(Vec v) => new Vector3((float)v.X, (float)v.Y, -(float)v.Z);

        // ---------- All of it, in order ----------
        public void Pose(Figure f, float dt, ModelDrawer models)
        {
            still = dt <= 0;
            beat = still ? 0 : (float)f.Beat;
            size = (float)f.Size;
            var m = ShapeDrawer.Flip(f.Body);
            Vector3 up = ((Vector3)m.GetColumn(1)).normalized,
                ahead = ((Vector3)m.GetColumn(2)).normalized * (f.Away ? 1 : -1),
                across = Vector3.Cross(up, ahead);
            root.localScale = Vector3.one * size;
            root.SetPositionAndRotation(m.GetColumn(3), Quaternion.LookRotation(ahead, up));
            float floor = (float)f.Floor;

            var now = (f.Move, f.At, f.Arms, f.ArmsAt, f.Grip, f.Right, f.Left);
            if (!still || fresh || !now.Equals(asked))
                Work(f, floor, up, ahead, across);
            asked = now; // paused he stays exactly as he is. What keeps his arms from jumping remembers the frame before, so working it all out again would creep
            var turn = hips.rotation * Quaternion.Inverse(hipsTurn);
            var hip = hips.position;
            Held(handR, f, f.Right, f.TrailRight, models, hip);
            Held(handL, f, f.Left, f.TrailLeft, models, hip);
            if (Night.Now != null && Role != Role.Hero && !f.Hidden && f.Gone <= 0 && f.Move != Clip.Fall && f.Move != Clip.Crumple)
                Eyes(f, models);
            Swing(turn, hip, dt, Mathf.InverseLerp(0.5f, 0.2f, (turn * Vector3.up).y), floor);
            fresh = false;
            lastHip = hip;
            Color wash = ShapeDrawer.ToColor(f.Tint);
            wash.a = (float)f.Tinted;
            block.SetVector(tint, Vector4.one);
            block.SetVector(over, wash);
            block.SetVector(more, new Vector4(0.6f, 0, (float)f.Gone));
            block.SetFloat(floorAt, floor < -9 || f.Gone > 0.5 ? -99 : floor);
            skin.SetPropertyBlock(block);
            if (skin.enabled == f.Hidden)
                skin.enabled = !f.Hidden;
        }

        (Clip, double, Clip, double, double, Part, Part) asked; // what the game last wanted of him

        // His body, from the clip to the last finger
        void Work(Figure f, float floor, Vector3 up, Vector3 ahead, Vector3 across)
        {
            Sample(f.Move, f.At, pose, out hipsPose);
            if (f.Arms != Clip.None) // his legs do one thing and the rest of him another. The back goes by how it stands in the room, not by how the hips swing under it
            {
                Sample(f.Arms, f.ArmsAt, arms, out _);
                var back = Quaternion.Inverse(pose[Hips]) * Quaternion.Slerp(pose[Hips] * pose[Upper], arms[Hips] * arms[Upper], 0.85f);
                float far = Quaternion.Angle(pose[Upper], back);
                pose[Upper] = Quaternion.Slerp(pose[Upper], back, Supple(far) / Mathf.Max(1, far)); /* but a back only turns and bends so far: a cut out of a slide is made lying back */
                for (int i = Upper + 1; i < pose.Length; i++)
                    pose[i] = arms[i];
            }
            Blend(f, beat);
            hips.localPosition = hipsPose;
            for (int i = 0; i < bones.Length; i++)
                bones[i].localRotation = pose[i];
            Hip(legL.Limb, -1);
            Hip(legR.Limb, 1);
            Joint(legL.Limb);
            Joint(legR.Limb);
            Ankle(legL);
            Ankle(legR);
            Joint(handL.Limb);
            Joint(handR.Limb);

            // What the moment adds: a jolt, a lean, and his eyes on where he is going
            // no lower than his legs can fold under him
            if (f.Sink != 0)
                hips.position -= Vector3.up * Mathf.Min((float)f.Sink * size, Mathf.Max(0, hips.position.y - floor - 0.56f * size));
            if (f.Bow != 0 || f.Twist != 0 || f.Side != 0)
            {
                var half =
                    Quaternion.AngleAxis((float)f.Twist * -28.6f, up)
                    * Quaternion.AngleAxis((float)f.Side * -28.6f, ahead)
                    * Quaternion.AngleAxis((float)f.Bow * 28.6f, across);
                spine.rotation = half * spine.rotation;
                chest.rotation = half * chest.rotation;
            }
            Back();
            if (f.Gaze > 0)
            {
                var level = Vector3.ProjectOnPlane(ahead, Vector3.up);
                if (level.sqrMagnitude > 0.05f)
                {
                    var to = Quaternion.LookRotation(level, Vector3.up) * Quaternion.Inverse(facing) * headTurn;
                    float g = (float)f.Gaze;
                    neck.rotation = Quaternion.Slerp(Quaternion.identity, to * Quaternion.Inverse(head.rotation), g * 0.4f) * neck.rotation;
                    head.rotation = Quaternion.Slerp(head.rotation, to, g * 0.7f);
                }
            }
            if (f.Nod != 0)
                head.rotation = Quaternion.AngleAxis((float)f.Nod * 57.3f, across) * head.rotation;
            Neck();

            if (!f.Aloft && floor > -9)
            {
                float low = Mathf.Max(Low(legL, floor), Low(legR, floor));
                if (low > 0)
                    hips.position += Vector3.up * Mathf.Min(low, 0.3f * size);
            }
            Stand(legL, legR, f, floor);
            Stand(legR, legL, f, floor);
            Strides();
            for (int i = 1; i < Upper; i++)
                seen[i] = bones[i].localRotation;
            Hands(f);
            Steadied(f);
        }

        void Eyes(Figure f, ModelDrawer models)
        {
            var q = head.rotation * Quaternion.Inverse(headTurn) * facing;
            Vector3 ahead = q * Vector3.forward,
                mid = head.position + q * new Vector3(0, 0.10f, 0.12f) * size,
                side = q * Vector3.right * (0.045f * size);
            models.Eyes(
                mid - side,
                mid + side,
                ahead,
                size,
                Color.Lerp(
                    Role == Role.King ? new Color(1, 0.30f, 0.16f) : new Color(0.66f, 0.55f, 1),
                    new Color(1, 0.16f, 0.08f),
                    (float)f.Heat * 2
                )
            ); // red when his blow is one you cannot parry
        }

        // Bends a limb of two bones so its end gets to a spot. The knee or elbow stays on the side it is on, as far as a knee or an elbow can be there. A limb that is nearly straight says nothing about
        // its side, and a clip that is on its way to another one may say something no joint can do. Then it goes by how the bone itself is turned
        void Reach(Limb l, Vector3 to, Vector3 elbow = default)
        {
            Vector3 from = l.A.position,
                joint = l.B.position,
                end = l.C.position,
                way = to - from;
            float a = l.Up * size,
                b = l.Low * size,
                n = Mathf.Clamp(
                    way.magnitude,
                    Mathf.Sqrt(
                        a * a + b * b - 1.72f * a * b
                    ) /* folded 150 degrees: calf on thigh */
                    ,
                    (a + b) * 0.998f
                );
            if (way == Vector3.zero)
                return;
            way.Normalize();
            Vector3 line = (end - from).normalized,
                juts = Vector3.ProjectOnPlane(joint - from, line),
                own = Vector3.Cross(l.A.rotation * l.Hinge, line);
            // with his heel up against his seat the line between them may point anywhere, and then the knee itself knows best
            float most = Mathf.Lerp(180, Aside, own.magnitude * 5 - 3.5f);
            own.Normalize();
            float aside = Mathf.Clamp(Vector3.SignedAngle(own, juts, line), -most, most) * Mathf.Clamp01(juts.magnitude / (0.15f * a));
            var pole = Quaternion.FromToRotation(line, way) * Quaternion.AngleAxis(aside, line) * own;
            pole = Vector3.ProjectOnPlane(pole, way);
            if (elbow != Vector3.zero)
                pole = pole.normalized * Mathf.Max(0, 1 - elbow.magnitude) + Vector3.ProjectOnPlane(elbow, way);
            if (pole.sqrMagnitude < 1e-6f)
                pole = Vector3.ProjectOnPlane(root.forward, way);
            pole.Normalize();
            float along = (n * n + a * a - b * b) / (2 * n),
                off = Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            Vector3 bend = from + way * along + pole * off;
            var keep = l.C.rotation;
            l.A.rotation = Quaternion.FromToRotation(joint - from, bend - from) * l.A.rotation;
            Vector3 bone = (bend - from).normalized,
                folds = Vector3.ProjectOnPlane(bend - (from + way * n), bone);
            float over = Vector3.SignedAngle(Vector3.ProjectOnPlane(l.A.rotation * l.Out, bone), folds, bone);
            over -= Mathf.Clamp(over, -Aside, Aside);
            // the thigh or the upper arm rolls along, or the joint would fold sideways
            if (over != 0)
                l.A.rotation = Quaternion.AngleAxis(over * Mathf.Clamp01(folds.magnitude / (0.15f * b)), bone) * l.A.rotation;
            l.B.rotation = Quaternion.FromToRotation(l.C.position - l.B.position, from + way * n - l.B.position) * l.B.rotation;
            l.C.rotation = keep;
        }

        // A blend goes the shortest way from one pose to the next, and that can lead through one no back and no hip can do
        void Back()
        {
            var q = Quaternion.Inverse(hips.rotation * hipsRest) * (chest.rotation * chestRest);
            float turn = Twist(q, Vector3.up),
                over = Over(turn, -48, 48);
            Quaternion swing = q * Quaternion.Inverse(Quaternion.AngleAxis(turn, Vector3.up));
            swing.ToAngleAxis(out float bend, out var axis);
            if (bend > 180)
            {
                bend = 360 - bend;
                axis = -axis;
            }
            Vector3 leans = swing * Vector3.up;
            leans.y = 0;
            float bent = Over(bend, 0, Mathf.Lerp(38, 70, Vector3.Dot(leans.normalized, facing * Vector3.forward))); // forward it bends nearly twice as far as to the side or backwards
            if (over == 0 && bent <= 0)
                return;
            var to = Quaternion.AngleAxis(bend - bent, axis) * Quaternion.AngleAxis(turn - over, Vector3.up);
            var fix = hips.rotation * hipsRest * to * Quaternion.Inverse(chest.rotation * chestRest);
            spine.rotation = fix * spine.rotation;
        }

        void Neck() // he looks where he goes, but not over his own shoulder
        {
            var q = Quaternion.Inverse(chest.rotation * chestRest) * (head.rotation * Quaternion.Inverse(headTurn));
            float over = Over(Twist(q, Vector3.up), -68, 68);
            Vector3 up = chest.rotation * chestRest * Vector3.up;
            if (over != 0)
                head.rotation = Quaternion.AngleAxis(-over, up) * head.rotation;
            Vector3 crown = head.rotation * Quaternion.Inverse(headTurn) * Vector3.up;
            over = Over(Vector3.Angle(up, crown), 0, 50);
            if (over != 0)
                head.rotation = Quaternion.AngleAxis(-over, Vector3.Cross(up, crown).normalized) * head.rotation;
        }

        void Hip(Limb l, float side)
        {
            var body = hips.rotation * hipsRest * facing;
            Vector3 way = Quaternion.Inverse(body) * (l.B.position - l.A.position);
            float raised = Mathf.Atan2(way.z, -way.y) * Mathf.Rad2Deg,
                over = Over(raised, -34, 124) * Mathf.Clamp01(new Vector2(way.y, way.z).magnitude / way.magnitude * 3 - 1); /* a leg that is out to the side is neither ahead nor behind */
            if (over != 0)
            {
                var keep = l.C.rotation;
                l.A.rotation = Quaternion.AngleAxis(over, body * Vector3.right) * l.A.rotation;
                l.C.rotation = keep;
            }
            way = l.B.position - l.A.position;
            Vector3 outward = body * Vector3.right * side;
            over = Over(Mathf.Asin(Mathf.Clamp(Vector3.Dot(way.normalized, outward), -1, 1)) * Mathf.Rad2Deg, -26, 54);
            // and it does not cross far over the other one
            if (over != 0)
            {
                var keep = l.C.rotation;
                l.A.rotation = Quaternion.AngleAxis(-over, Vector3.Cross(way, outward).normalized) * l.A.rotation;
                l.C.rotation = keep;
            }
        }

        void Ankle(Leg l)
        {
            var foot = l.Limb.C;
            Vector3 shin = (l.Limb.B.position - foot.position).normalized,
                toes = foot.rotation * (l.Ball - l.Heel).normalized;
            float over = Over(90 - Vector3.Angle(toes, shin), -62, 32);
            if (over != 0)
            {
                foot.rotation = Quaternion.AngleAxis(-over, Vector3.Cross(toes, shin).normalized) * foot.rotation;
                toes = foot.rotation * (l.Ball - l.Heel).normalized;
            }
            Vector3 ahead = Vector3.ProjectOnPlane(l.Limb.B.rotation * l.Limb.Fore, shin);
            over =
                Over(Vector3.SignedAngle(ahead, Vector3.ProjectOnPlane(toes, shin), shin), -35, 35)
                * Mathf.Clamp01(Vector3.ProjectOnPlane(toes, shin).magnitude * 2);
            if (over != 0)
                foot.rotation = Quaternion.AngleAxis(-over, shin) * foot.rotation;
            // nor does it roll far onto its side: in a wide stance the edge of it comes off the floor
            toes = foot.rotation * (l.Ball - l.Heel).normalized;
            Vector3 upright = Vector3.ProjectOnPlane(shin, toes);
            over = Over(Vector3.SignedAngle(upright, foot.rotation * l.Top, toes), -28, 28) * Mathf.Clamp01(upright.magnitude * 2);
            if (over != 0)
                foot.rotation = Quaternion.AngleAxis(-over, toes) * foot.rotation;
        }

        const float Aside = 30;

        void Joint(Limb l) => Reach(l, l.C.position); // the same pose, with the joint where a joint can be

        // ---------- 3. Feet ----------
        // The ball of a foot that is down stays where it is while he turns, leans, is pushed or lifts his heel. When it has fallen too far behind he takes
        // a step, one foot at a time
        // How much higher his hips have to be for this leg to fit under them without folding the knee past what it can
        float Low(Leg l, float floor)
        {
            Vector3 hip = l.Limb.A.position,
                ankle = l.Limb.C.position;
            float a = l.Limb.Up * size,
                b = l.Limb.Low * size,
                least = a * a + b * b - 1.45f * a * b,
                flat = new Vector2(hip.x - ankle.x, hip.z - ankle.z).sqrMagnitude,
                sole = Mathf.Min((l.Limb.C.rotation * l.Ball).y, (l.Limb.C.rotation * l.Heel).y) * size;
            return Mathf.Max(ankle.y, floor - sole) + Mathf.Sqrt(Mathf.Max(0, least - flat)) - hip.y;
        }
    }
}
