using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// A person. Every frame it plays the clip its <see cref="Person"/> asks for and then sees to what a clip cannot know: going from one
    /// clip to the next without a jump, feet that stay where they stand, both hands on a hilt, blades that meet, and cloth. The order of
    /// that, and why, is in docs/ANIMATION.md.
    /// </summary>
    sealed partial class Puppet : Actor
    {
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
        const int Hips = 0,
            Upper = 7;

        sealed class Limb
        {
            public Transform A,
                B,
                C;
            public float Up,
                Low;
        }

        readonly Transform root,
            hips,
            spine,
            chest,
            neck,
            head;
        readonly Leg legL,
            legR;
        readonly Hand handL,
            handR;
        readonly List<Cloth> cloths = new List<Cloth>();
        readonly Quaternion facing,
            hipsTurn,
            headTurn,
            chestTurn;
        readonly Vector3 hipsAt;
        readonly ClipPlayer player;
        readonly Transition transition;
        readonly Transform[] bones;
        readonly Quaternion[] pose,
            arms;
        Vector3 hipsPose;
        Clip move,
            upper;
        int cue;

        // aims, leads: whether it is his left hand that meets a blade, and that leads on the hilt. pass: how much is left of handing it from one to the other, from passAt
        Vector3 lastHip;
        bool still;
        float size = 1,
            beat,
            aimed,
            gripped,
            pass;
        Vector3 through,
            passAt;
        Quaternion passTurn,
            held;
        Vector3 heldAt;
        bool aims,
            leads;

        public Puppet(PersonRole role, Doll doll)
            : base(role, doll)
        {
            root = doll.Root;
            var named = doll.Bones;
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
            hipsAt = hips.position;

            Limb Bend(string a, string b, string c, Vector3 end) =>
                new Limb
                {
                    A = named[a],
                    B = named[b],
                    C = named[c],
                    Up = Vector3.Distance(named[a].position, named[b].position),
                    Low = Vector3.Distance(named[b].position, end),
                };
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
                };
            }
            Hand Fist(string s)
            {
                var h = named["hand" + s];
                Vector3 grip = named["grip" + s].position - h.position,
                    along = grip.normalized,
                    thumb = Vector3.ProjectOnPlane(forward, along).normalized;
                var undo = Quaternion.Inverse(h.rotation);
                return new Hand
                {
                    Limb = Bend("arm" + s, "fore" + s, "hand" + s, h.position),
                    Grip = undo * grip,
                    Thumb = undo * thumb,
                    Knuckles = undo * along,
                };
            }
            legL = Step("L");
            legR = Step("R");
            handL = Fist("L");
            handR = Fist("R");
            foreach (var name in new[] { "F", "B", "L", "R", "FL", "FR", "SL", "SR", "BL", "BR" })
            {
                if (!named.ContainsKey("tail" + name + "0"))
                    continue;
                var links = new[] { named[$"tail{name}0"], named[$"tail{name}1"], named[$"tail{name}2"] };
                var c = new Cloth
                {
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
                cloths.Add(c);
            }

            // The clips play on a Humanoid made from this very skeleton. The game says at what moment, so nothing here has a clock of its own
            doll.Animator.avatar = Human.Of(role, doll.Body, named, facing);
            player = new ClipPlayer(doll.Animator, "Moves");
            bones = Array.ConvertAll(joints, n => named[n]);
            pose = new Quaternion[bones.Length];
            arms = new Quaternion[bones.Length];
            transition = new Transition(bones.Length);
        }

        public override void Dispose() => player.Dispose();

        static Vector3 V(Vec v) => new Vector3((float)v.X, (float)v.Y, -(float)v.Z);

        // ---------- All of it, in order ----------
        protected override void Bend(Figure figure, float dt, ModelDrawer models)
        {
            var f = (Person)figure;
            still = dt <= 0;
            beat = still ? 0 : (float)f.Beat;
            size = (float)f.Size;
            Doll.Place(f, out var up, out var ahead, out var across);
            float floor = (float)f.Floor;

            Sample(f.Move, f.At, pose, out hipsPose);
            if (f.Arms != null) // his legs do one thing and the rest of him another. The back goes by how it stands in the room, not by how the hips swing under it
            {
                Sample(f.Arms, f.ArmsAt, arms, out _);
                pose[Upper] = Quaternion.Inverse(pose[Hips]) * Quaternion.Slerp(pose[Hips] * pose[Upper], arms[Hips] * arms[Upper], 0.85f);
                for (int i = Upper + 1; i < pose.Length; i++)
                    pose[i] = arms[i];
            }
            bool turned = f.Move != move || f.Arms != upper || f.Cue != cue;
            move = f.Move;
            upper = f.Arms;
            cue = f.Cue;
            transition.Apply(pose, ref hipsPose, turned, (float)f.Ease, Fresh, beat);
            hips.localPosition = hipsPose;
            for (int i = 0; i < bones.Length; i++)
                bones[i].localRotation = pose[i];

            // What the moment adds: a jolt, a lean, and his eyes on where he is going
            if (f.Sink != 0)
                hips.position -= Vector3.up * ((float)f.Sink * size);
            if (f.Bow != 0 || f.Twist != 0 || f.Side != 0)
            {
                var half =
                    Quaternion.AngleAxis((float)f.Twist * -28.6f, up)
                    * Quaternion.AngleAxis((float)f.Side * -28.6f, ahead)
                    * Quaternion.AngleAxis((float)f.Bow * 28.6f, across);
                spine.rotation = half * spine.rotation;
                chest.rotation = half * chest.rotation;
            }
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

            Stand(legL, legR, f, floor);
            Stand(legR, legL, f, floor);
            Hands(f);
            var turn = hips.rotation * Quaternion.Inverse(hipsTurn);
            var hip = hips.position;
            Held(handR, f, f.Right, f.TrailRight, models, hip);
            Held(handL, f, f.Left, f.TrailLeft, models, hip);
            if (Night.On && Role.Eyes is Tint eyes && !f.Hidden && f.Gone <= 0 && f.Move != Clips.Fall && f.Move != Clips.Crumple)
                Eyes(f, eyes, models);
            Swing(turn, hip, dt, Mathf.InverseLerp(0.5f, 0.2f, (turn * Vector3.up).y), floor);
            lastHip = hip;
        }

        void Sample(Clip clip, double at, Quaternion[] into, out Vector3 middle)
        {
            player.Play(clip, at);
            for (int i = 0; i < bones.Length; i++)
                into[i] = bones[i].localRotation;
            middle = hips.localPosition;
        }

        void Eyes(Person f, Tint calm, ModelDrawer models)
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
                Color.Lerp(ToUnity.Color(calm), new Color(1, 0.16f, 0.08f), (float)f.Heat * 2)
            ); // red when his blow is one you cannot parry
        }

        // Bends a limb of two bones so its end gets to a spot, and leaves the knee or elbow on the side it is already on
        void Reach(Limb l, Vector3 to)
        {
            Vector3 from = l.A.position,
                joint = l.B.position,
                end = l.C.position,
                way = to - from;
            float a = l.Up * size,
                b = l.Low * size,
                n = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.01f, (a + b) * 0.998f);
            if (way == Vector3.zero)
                return;
            way.Normalize();
            var pole = Vector3.ProjectOnPlane(joint - from, (end - from).normalized);
            pole = Quaternion.FromToRotation(end - from, way) * pole;
            pole = Vector3.ProjectOnPlane(pole, way);
            if (pole.sqrMagnitude < 1e-6f)
                pole = Vector3.ProjectOnPlane(root.forward, way);
            pole.Normalize();
            float along = (n * n + a * a - b * b) / (2 * n),
                off = Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            Vector3 bend = from + way * along + pole * off;
            var keep = l.C.rotation;
            l.A.rotation = Quaternion.FromToRotation(joint - from, bend - from) * l.A.rotation;
            l.B.rotation = Quaternion.FromToRotation(l.C.position - l.B.position, from + way * n - l.B.position) * l.B.rotation;
            l.C.rotation = keep;
        }
    }
}
