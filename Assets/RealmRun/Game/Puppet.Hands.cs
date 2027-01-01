using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Step 4: hands, and what they hold.</summary>
    public sealed partial class Puppet
    {
        // in the hand's own space: where the grip is, which way a blade leaves the fist, and which way its edge faces. At, Aim, Edge and Hold: where the game last wanted it, in his space, and how much of that is left. From and Left: the hold before this one, and how much is left of that. Roll and Over: how far his forearm turned along, and what is left of a turn the other way round. Was: how it was turned a frame ago
        sealed class Hand
        {
            public Limb Limb;
            public Vector3 Grip,
                Thumb,
                Knuckles,
                End,
                Fore;
            public Quaternion RestA,
                RestB,
                RestC;
            public float Sits,
                Sat,
                Turned;
            public Trail Trail = new Trail();
            public Vector3 At,
                Aim,
                Edge,
                FromAt,
                FromAim,
                FromEdge;
            public float Hold,
                Left,
                Roll,
                Over;
            public int Kind;
            public Quaternion Was;
            public bool Known;
        }

        // ---------- 4. Hands ----------
        float apart = 0.17f; // between his hands on a hilt
        public const float Under = 0.05f; // a sword's hilt is for two hands: the right one goes right under the guard, which is this far from the middle, and the left one at the end

        Vector3 GripOf(Hand h) => h.Limb.C.position + h.Limb.C.rotation * h.Grip * size;

        Vector3 BladeOf(Hand h) => h.Limb.C.rotation * h.Thumb;

        // Brings a fist to a spot with its blade pointing some way. weight: 0 leaves the clip as it is
        void Put(
            Hand h,
            Vector3 to,
            Vector3 aim,
            float weight,
            Vector3 edge = default,
            bool kept = false,
            Vector3 elbow = default,
            Hand lead = null
        )
        {
            if (weight <= 0)
                return;
            var hand = h.Limb.C;
            var from = BladeOf(h);
            var turn =
                aim == Vector3.zero
                    ? hand.rotation
                    : Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, aim), weight) * hand.rotation;
            if (edge != Vector3.zero && aim != Vector3.zero)
                turn = Quaternion.Slerp(
                    hand.rotation,
                    Quaternion.LookRotation(aim, edge) * Quaternion.Inverse(Quaternion.LookRotation(h.Thumb, h.Knuckles)),
                    weight
                );
            if (kept)
                turn = Steady(h, turn, edge == Vector3.zero ? weight : 0);
            to = Vector3.Lerp(GripOf(h), to, weight);
            Reach(h.Limb, to - turn * h.Grip * size, elbow);
            var fore = h.Limb.B;
            for (int i = 0; lead != null && i < 2; i++) // a hand that only helps may sit on the shaft any way round, so it turns to where its wrist is straight. It slides round there, next to the other hand, and never jumps
            {
                Vector3 shaft = turn * h.Thumb,
                    arm = Vector3.ProjectOnPlane((hand.position - fore.position).normalized, shaft),
                    other = Vector3.ProjectOnPlane(lead.Limb.C.rotation * lead.End, shaft);
                float sits = Vector3.SignedAngle(other, Vector3.ProjectOnPlane(turn * h.End, shaft), shaft),
                    to0 =
                        sits
                        + Over(Vector3.SignedAngle(Vector3.ProjectOnPlane(turn * h.End, shaft), arm, shaft), -20, 20)
                            * Mathf.Clamp01(arm.magnitude * 2)
                            * weight;
                if (gripped > 0 && !fresh && h.Sat > -999)
                {
                    float most = 900 * beat;
                    to0 = h.Sat + Mathf.Clamp(Mathf.DeltaAngle(h.Sat, to0), -most, most);
                }
                h.Sits = to0;
                turn = Quaternion.AngleAxis(Mathf.DeltaAngle(sits, to0), shaft) * turn;
                Reach(h.Limb, to - turn * h.Grip * size, elbow);
            }
            for (int i = 0; elbow == Vector3.zero && i < 2; i++) // a forearm turns a quarter either way. For more than that the elbow swings out or in, round the line from his shoulder to his hand
            {
                Vector3 line = (hand.position - h.Limb.A.position).normalized;
                float over = Over(Turns(h, turn), -75, 75) * weight,
                    share = Vector3.Dot(line, (hand.position - fore.position).normalized);
                if (Mathf.Abs(over) < 0.5f || share < 0.3f)
                    break;
                var stays = hand.rotation;
                h.Limb.A.rotation = Quaternion.AngleAxis(Mathf.Clamp(over / share, -50, 50), line) * h.Limb.A.rotation;
                hand.rotation = stays;
            }
            // a clip's own hand gives up what is still left over
            if (aim == Vector3.zero)
            {
                float past = Over(Turns(h, turn), -85, 85);
                if (past != 0)
                    turn = Quaternion.AngleAxis(-past, (hand.position - fore.position).normalized) * turn;
            }
            Vector3 along = (hand.position - fore.position).normalized;
            float roll = Turns(h, turn) - Turns(h, hand.rotation); // the way round that a forearm can go, which need not be the shortest
            // past half a turn it is shorter the other way round, but he gets there in a few frames and not in one
            if (kept)
            {
                float was = h.Roll;
                h.Roll = roll;
                if (h.Hold <= 0 || fresh || still)
                {
                    if (!still)
                        h.Over = 0;
                }
                else
                {
                    if (Mathf.Abs(roll - was) > 180)
                        h.Over += roll > was ? -360 : 360;
                    h.Over = Mathf.MoveTowards(h.Over, 0, beat * 2400);
                }
                roll += h.Over;
            }
            fore.rotation = Quaternion.AngleAxis(roll * 0.5f, along) * fore.rotation;
            hand.rotation = turn; // half of what the wrist turns, the forearm does
        }

        // How far his forearm is turned with the hand like this: 0 with the thumb up when he bends his elbow, and about 85 degrees either way is all there is. Past half a turn it keeps counting the way it went, so that it does not go from one end to the other in a frame. Seen along the forearm, from the hinge in his elbow
        float Turns(Hand h, Quaternion hand)
        {
            var bend = Quaternion.Inverse(h.Limb.A.rotation * h.RestA) * (h.Limb.B.rotation * h.RestB);
            float near = fresh ? 0 : h.Turned * 0.6f;
            return near
                + Mathf.DeltaAngle(
                    near,
                    Twist(Quaternion.Inverse(Quaternion.FromToRotation(h.Fore, bend * h.Fore)) * bend, h.Fore)
                        + Twist(Quaternion.Inverse(h.Limb.B.rotation * h.RestB) * (hand * h.RestC), h.Fore)
                );
        }

        static float Twist(Quaternion q, Vector3 axis) =>
            Mathf.DeltaAngle(0, 2 * Mathf.Atan2(q.x * axis.x + q.y * axis.y + q.z * axis.z, q.w) * Mathf.Rad2Deg);

        // Where a blade points says nothing about how it is rolled, and not everybody says which way the edge faces. Taken afresh every frame, that flips over whenever the clip's own hand points nearly the
        // other way, so it may not roll faster than a wrist does
        Quaternion Steady(Hand h, Quaternion turn, float weight)
        {
            var home = Quaternion.Inverse(root.rotation);
            var now = home * turn;
            if (fresh || !h.Known)
                h.Was = home * h.Limb.C.rotation;
            Vector3 way = now * h.Thumb;
            (now * Quaternion.Inverse(Quaternion.FromToRotation(h.Was * h.Thumb, way) * h.Was)).ToAngleAxis(out float roll, out var axis);
            roll = Mathf.DeltaAngle(0, roll) * Mathf.Sign(Vector3.Dot(axis, way));
            float most = 540 * beat;
            now = Quaternion.AngleAxis((Mathf.Clamp(roll, -most, most) - roll) * Mathf.Clamp01(weight * 1.2f), way) * now;
            h.Was = now;
            h.Known = true;
            return root.rotation * now;
        }

        // A wrist goes only so far: about 20 degrees to the thumb, 40 the other way and 60 to either side. What a clip or the game asks for past that, the blade gives up instead, softly, so that it never sticks at the limit
        static float Over(float a, float low, float high)
        {
            float e =
                a > high ? a - high
                : a < low ? a - low
                : 0;
            return e * Mathf.Abs(e) / (Mathf.Abs(e) + 10);
        }

        void Bounds(Hand h, float room = 0)
        {
            var (thumb, palm) = Wrist(h, out var fore, out var straight, out var up, out var side);
            float less = Over(thumb, -36 - room, 18 + room),
                flat = Over(palm, -48 - room, 48 + room);
            if (less == 0 && flat == 0)
                return;
            Vector3 swing = Vector3.Cross(fore, up) * (thumb - less) + Vector3.Cross(fore, side) * (palm - flat);
            h.Limb.C.rotation = Quaternion.AngleAxis(swing.magnitude, swing.normalized) * straight;
        }

        // How far a hand is bent from its forearm, in degrees toward the thumb and toward the palm's side. straight: the same hand with no bend in the wrist, and there up and side are where the thumb and the palm are
        (float thumb, float palm) Wrist(Hand h, out Vector3 fore, out Quaternion straight, out Vector3 up, out Vector3 side)
        {
            var turn = h.Limb.C.rotation;
            fore = (h.Limb.C.position - h.Limb.B.position).normalized;
            Vector3 end = turn * h.End,
                axis = Vector3.Cross(fore, end).normalized;
            float bent = Vector3.Angle(fore, end);
            straight = Quaternion.AngleAxis(-bent, axis) * turn;
            up = Vector3.ProjectOnPlane(straight * h.Thumb, fore).normalized;
            side = Vector3.Cross(fore, up);
            return (Vector3.Dot(axis, Vector3.Cross(fore, up)) * bent, Vector3.Dot(axis, Vector3.Cross(fore, side)) * bent);
        }

        void Hands(Figure f)
        {
            foreach (var h in new[] { handL, handR })
            {
                h.Sat = gripped > 0 ? h.Sits : -9999;
                if (gripped <= 0)
                    h.Sits = -9999;
            }
            apart =
                f.Right == Part.Hammer ? 0.22f
                : f.Right == Part.Sword ? 0.14f
                : 0.17f;
            float let = Mathf.Clamp((float)f.Ease, 0.05f, 0.13f); // a cut takes its hand back as fast as it takes the rest of him
            Keep(
                handR,
                f.HoldRight,
                V(f.HandRight) + (f.Near ? chest.position - root.position : Vector3.zero),
                V(f.AimRight),
                V(f.EdgeRight),
                let,
                f.Near ? 2
                    : f.Stuck ? 3
                    : 0
            );
            Keep(handL, f.HoldLeft, V(f.HandLeft), V(f.AimLeft), Vector3.zero, let);
            aimed =
                fresh ? 0
                : f.Aimed > 0 ? Mathf.Min((float)f.Aimed, aimed + beat / 0.03f)
                : Mathf.MoveTowards(aimed, 0, beat / 0.1f);
            if (f.Aimed > 0)
            {
                through = root.InverseTransformPoint(V(f.Through));
                aims = f.Other;
            }
            // as the clip has them, but with the elbow where such a forearm can have it
            if (f.Grip <= 0)
            {
                if (f.HoldRight <= 0)
                    Put(handR, GripOf(handR), Vector3.zero, 1);
                if (f.HoldLeft <= 0)
                    Put(handL, GripOf(handL), Vector3.zero, 1);
            }
            if (f.Right != Part.None && (f.Right != Part.Lance || f.HoldRight <= 0) && !f.Stuck)
                Bounds(handR);
            if (f.Left != Part.Shield)
                Bounds(handL);
            if (f.Right == Part.None)
                Bounds(handR);
            gripped = fresh ? (float)f.Grip : Mathf.MoveTowards(gripped, (float)f.Grip, beat / 0.1f);
            Hand main = f.Other ? handL : handR,
                off = main == handR ? handL : handR;
            Hand meets =
                aimed <= 0 ? null
                : aims ? handL
                : handR;
            Vector3 spot = root.TransformPoint(through);
            if (meets != null) // his blade has to cross this spot, with a hand's room at either end
            {
                Vector3 grip = GripOf(meets),
                    way = (spot - grip).normalized;
                float far = Mathf.Clamp(Vector3.Distance(spot, grip), 0.45f * size, 0.85f * size);
                var other = gripped > 0.5f && meets == main ? off : null;
                if (fresh || !met)
                {
                    met = true;
                    Start();
                    for (float step = 32; step > 2; step /= 2)
                    for (int i = 0; i < 2; i++)
                        Search(step);
                }
                else if (f.Aimed > 0 && beat > 0)
                    Search(4);
                Cross(round, aimed);
                void Cross(Vector3 by, float weight)
                {
                    Vector3 to =
                            spot
                            - Quaternion.AngleAxis(by.x, root.up) * Quaternion.AngleAxis(by.y, root.right) * way * (far * (1 + by.z / 100)),
                        shoulder = meets.Limb.A.position;
                    to = shoulder + Vector3.ClampMagnitude(to - shoulder, (meets.Limb.Up + meets.Limb.Low) * size * 0.97f);
                    Put(meets, to, (spot - to).normalized, weight);
                }
                // There are many ways to hold a blade across a spot. From the clip's own, step by step to one where his wrists, his forearms and his shoulders are all within what they can do
                void Search(float step)
                {
                    Keep(0);
                    float best = Try(round);
                    for (int axis = 0; axis < 3; axis++)
                        foreach (int sign in signs)
                        {
                            var by = round;
                            by[axis] = Mathf.Clamp(by[axis] + sign * step, axis < 2 ? -70 : -40, axis < 2 ? 70 : 40);
                            float pain = Try(by);
                            if (pain < best - 0.01f)
                            {
                                best = pain;
                                round = by;
                            }
                        }
                    Keep(1);
                }
                void Start() // the spot to search from: the best of a few all round, or it may end in the nearest dip and not the deepest
                {
                    round = default;
                    Keep(0);
                    float best = float.MaxValue;
                    var from = Vector3.zero;
                    for (int across = -1; across <= 1; across++)
                    for (int high = -1; high <= 1; high++)
                    {
                        var by = new Vector3(high * 45, across * 45, 0);
                        float pain = Try(by);
                        if (pain < best)
                        {
                            best = pain;
                            from = by;
                        }
                    }
                    Keep(1);
                    round = from;
                }
                void Keep(int back)
                {
                    for (int i = 0; i < armBones.Length; i++)
                        if (back == 0)
                            kept[i] = bones[armBones[i]].localRotation;
                        else
                            bones[armBones[i]].localRotation = kept[i];
                }
                float Try(Vector3 by)
                {
                    Keep(1);
                    Cross(by, 1);
                    float pain = Pain(meets) + by.sqrMagnitude * 0.02f;
                    if (other != null)
                    {
                        Vector3 aim = BladeOf(meets),
                            to = GripOf(meets) - aim * (apart * size);
                        Put(other, to, aim, 1, lead: meets);
                        pain += Pain(other) + (GripOf(other) - to).sqrMagnitude / (size * size) * 40000;
                    }
                    return pain;
                }
            }
            else
                met = false;
            if (meets != null && (f.Aimed > 0 || gripped <= 0))
                Bounds(meets, f.Aimed > 0 ? 15 : 0);
            if (gripped > 0) // the hilt goes where both his arms can get to it, and the blade still crosses that spot
            {
                Vector3 aim = BladeOf(main),
                    at = GripOf(main);
                Vector3 mainWrist = main.Limb.C.position - at,
                    offWrist = -(Quaternion.FromToRotation(BladeOf(off), aim) * off.Limb.C.rotation * off.Grip) * size;
                for (int i = 0; i < 6; i++)
                {
                    at = Near(off, at - aim * (apart * size) + offWrist) - offWrist + aim * (apart * size);
                    at = Near(main, at + mainWrist) - mainWrist;
                    if (meets == main)
                        aim = Vector3.Slerp(aim, (spot - at).normalized, aimed);
                }
                Put(main, at, aim, gripped);
                aim = BladeOf(main);
                at = GripOf(main);
                Put(off, at - aim * (apart * size), aim, gripped, lead: main);
                for (int i = 0; i < 5; i++) // where that opens either wrist too far, the hilt swings round the first hand to meet it
                {
                    Vector3 swing = (Strain(off, aim) + Strain(main, aim)) * (0.6f * gripped * (1 - aimed));
                    // both wrists have a say, or what helps the one breaks the other
                    if (swing.magnitude < 0.5f)
                        break;
                    aim = Quaternion.AngleAxis(swing.magnitude, swing.normalized) * aim;
                    Put(main, at, aim, gripped);
                    aim = BladeOf(main);
                    at = GripOf(main);
                    Put(off, at - aim * (apart * size), aim, gripped, lead: main);
                }
                if (f.Aimed <= 0)
                {
                    Bounds(main);
                    if (gripped >= 1)
                    {
                        aim = BladeOf(main);
                        Put(off, GripOf(main) - aim * (apart * size), aim, 1, lead: main);
                    }
                }
                // and where that is not enough his wrist has the last word. A hand that is letting go is free again
                if (gripped < 1)
                    Bounds(off);
                else if (f.Aimed <= 0)
                    for (int i = 0; i < 2; i++)
                    {
                        Bounds(off);
                        Reach(off.Limb, GripOf(main) - BladeOf(main) * (apart * size) - off.Limb.C.rotation * off.Grip * size);
                    }
                // also when he meets a blade, where he may go a bit further
                if (f.Aimed > 0 && gripped >= 1)
                    for (int i = 0; i < 2; i++)
                    {
                        Bounds(main, 8);
                        Bounds(off, 8);
                        Reach(off.Limb, GripOf(main) - BladeOf(main) * (apart * size) - off.Limb.C.rotation * off.Grip * size);
                    }
            }
        }

        // How far a joint of this arm is past where it is comfortable
        float Pain(Hand h)
        {
            var (thumb, palm) = Wrist(h, out _, out _, out _, out _);
            Vector3 arm = Quaternion.Inverse(chest.rotation * chestRest * facing) * (h.Limb.B.position - h.Limb.A.position).normalized;
            float Past(float v, float low, float high)
            {
                float e =
                    v > high ? v - high
                    : v < low ? low - v
                    : 0;
                return e * e;
            }
            return Past(thumb, -30, 15)
                + Past(palm, -40, 40)
                + Past(Turns(h, h.Limb.C.rotation), -70, 70)
                + Past(Mathf.Asin(Mathf.Clamp(arm.x * (h == handL ? 1 : -1), -1, 1)) * Mathf.Rad2Deg, -90, 30);
        }

        // round: how far the blade is turned from the clip's about the spot where two of them meet, across and up, and how much further out his fist is
        readonly Quaternion[] kept = new Quaternion[6];
        static readonly int[] signs = { -1, 1 };
        Vector3 round;
        bool met;

        // The turn, in degrees round an axis, that would take a hilt back to where this wrist can follow
        static Vector3 Strain(Hand h, Vector3 aim)
        {
            Vector3 arm = (h.Limb.C.position - h.Limb.B.position).normalized,
                end = h.Limb.C.rotation * h.End;
            float over = Over(
                -Mathf.Asin(Mathf.Clamp(Vector3.Dot(arm, Vector3.ProjectOnPlane(aim, end).normalized), -1, 1)) * Mathf.Rad2Deg,
                -38,
                26
            );
            return Vector3.Cross(arm, aim).normalized * -over;
        }

        Vector3 Near(Hand h, Vector3 wrist)
        {
            var shoulder = h.Limb.A.position;
            return shoulder + Vector3.ClampMagnitude(wrist - shoulder, (h.Limb.Up + h.Limb.Low) * size * 0.985f);
        }

        // The game wants a hand somewhere, or lets go of it again. Either way it eases there
        void Keep(Hand h, double hold, Vector3 at, Vector3 aim, Vector3 edge, float let, int kind = 0)
        {
            if (hold > 0)
            {
                at = root.InverseTransformPoint(at);
                aim = root.InverseTransformDirection(aim).normalized;
                edge = root.InverseTransformDirection(edge);
                // another hold: from the one before it in one move
                if (fresh || h.Hold <= 0)
                    h.Left = 0;
                else if (kind != h.Kind || kind == 0 && (Vector3.Distance(at, h.At) > 0.12f || Vector3.Angle(aim, h.Aim) > 20))
                {
                    float was = Eased(h.Left);
                    h.FromAt = Vector3.Lerp(h.At, h.FromAt, was);
                    h.FromAim = Vector3.Slerp(h.Aim, h.FromAim, was);
                    h.FromEdge = Vector3.Slerp(h.Edge, h.FromEdge, was);
                    h.Left = 1;
                }
                h.At = at;
                h.Aim = aim;
                h.Edge = edge;
                h.Kind = kind;
            }
            h.Left = Mathf.MoveTowards(h.Left, 0, beat / 0.24f);
            h.Hold = fresh ? (float)hold : Mathf.MoveTowards(h.Hold, (float)hold, beat / (hold > 0 ? 0.13f : let));
            if (h.Hold <= 0)
            {
                h.Known = false;
                return;
            }
            float k = Eased(h.Left);
            Put(
                h,
                root.TransformPoint(Vector3.Lerp(h.At, h.FromAt, k)),
                root.TransformDirection(Vector3.Slerp(h.Aim, h.FromAim, k)).normalized,
                Eased(h.Hold),
                root.TransformDirection(Vector3.Slerp(h.Edge, h.FromEdge, k)),
                true
            );
        }

        // His arms are worked out afresh every frame, and now and then another answer is suddenly the better one. No arm is somewhere else from one frame to the next, so it goes over from where it was
        void Steadied()
        {
            bool jumps = false;
            float most = Mathf.Max(45, 2700 * beat);
            if (fresh)
                Array.Clear(offs, 0, offs.Length);
            for (int i = 0; i < armBones.Length; i++)
            {
                var q = bones[armBones[i]].localRotation;
                float left = offs[i].Next(beat);
                solved[i] = q;
                if (left != 0)
                    q = Quaternion.AngleAxis(left * Mathf.Rad2Deg, offs[i].Way) * q;
                jumps |= !fresh && beat > 0 && Quaternion.Angle(shown[i], q) > most;
                bones[armBones[i]].localRotation = q;
            }
            for (int i = 0; i < armBones.Length; i++)
            {
                if (jumps)
                {
                    Spin(shown[i] * Quaternion.Inverse(solved[i]), out var axis, out float angle);
                    offs[i] = Settle.Begin(axis, angle, angle, beat, aimed > 0 ? 0.05f : 0.11f);
                    bones[armBones[i]].localRotation = Quaternion.AngleAxis(offs[i].Next(beat) * Mathf.Rad2Deg, axis) * solved[i];
                }
            }
            // on the way there an elbow is still a hinge, and a wrist has its limits too
            if (jumps || offs[0].Left || offs[3].Left)
            {
                Joint(handL.Limb);
                Joint(handR.Limb);
                Bounds(handL);
                Bounds(handR);
            }
            for (int i = 0; i < armBones.Length; i++)
                shown[i] = bones[armBones[i]].localRotation;
            foreach (var h in new[] { handL, handR })
                h.Turned = Turns(h, h.Limb.C.rotation);
        }

        readonly Quaternion[] seen = new Quaternion[Upper]; // his legs, as they were drawn
        readonly Settle[] offs = new Settle[6];
        readonly Quaternion[] shown = new Quaternion[6],
            solved = new Quaternion[6];

        static float Eased(float k) => k * k * (3 - 2 * k);

        void Held(Hand h, Figure f, Part part, bool cuts, ModelDrawer models, Vector3 home)
        {
            if (part == Part.None)
            {
                h.Trail.Clear();
                return;
            }
            Vector3 grip = GripOf(h);
            var way = Quaternion.LookRotation(-BladeOf(h), h.Limb.C.rotation * h.Knuckles);
            if (h == handR)
                held = Quaternion.Inverse(root.rotation) * way;
            Vector3 aim = way * Vector3.back;
            if (part == Part.Sword)
                grip -= aim * (Under * size);
            float far = size * (float)f.Long;
            Color wash = ShapeDrawer.ToColor(f.Tint);
            wash.a = (float)(f.Tinted * 0.7);
            if (!f.Hidden)
                models.Add(part, Matrix4x4.TRS(grip, way, new Vector3(size, size, far)), wash, 1, (float)f.Heat, (float)f.Gone);
            if (fresh)
                h.Trail.Clear();
            if (cuts && !still)
                h.Trail.Add(grip - home, grip + aim * (models.LengthOf(part) * far) - home);
            h.Trail.Draw(home, ShapeDrawer.ToColor(f.Trail), beat, f.Hidden ? null : models);
            if (Night.Now == null || f.Hidden)
                return;
            var point = grip + aim * (models.LengthOf(part) * far * 0.8f); // a blade that cuts, or glows with heat, lights what is round it
            if (f.Heat > 0)
                Night.Lamp(point, 3.6f * size, new Color(1, 0.17f, 0.07f), 1.4f * (float)f.Heat);
            else if (h.Trail.Fresh > 0)
                Night.Lamp(point, 4.2f * size, ShapeDrawer.ToColor(f.Trail), 0.9f * h.Trail.Fresh);
        }
    }
}
