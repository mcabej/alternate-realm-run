using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Step 4: hands, and what they hold.</summary>
    sealed partial class Puppet
    {
        // in the hand's own space: where the grip is, which way a blade leaves the fist, and which way its edge faces. At, Aim, Edge and Hold: where the game last wanted it, in his space, and how much of that is left. From and Left: the hold before this one, and how much is left of that. Turned: how far his forearm was turned a frame ago. Swung: how far his elbow went aside to clear his body. Was: how it was turned a frame ago
        sealed class Hand
        {
            public Limb Limb;
            public Vector3 Grip,
                Thumb,
                Knuckles,
                End,
                Fore,
                Hangs;
            public Quaternion RestA,
                RestB,
                RestC;
            public float Sits,
                Sat,
                Turned,
                Swung;
            public Trail Trail = new Trail();
            public Vector3 At,
                Aim,
                Edge,
                FromAt,
                FromAim,
                FromEdge;
            public float Hold,
                Left;
            public int Kind;
            public Quaternion Was;
            public bool Known;
        }

        // ---------- 4. Hands ----------
        float apart = 0.17f; // between his hands on a hilt
        public const float Under = 0.05f; // a sword's hilt is for two hands: the right one goes right under the guard, which is this far from the middle, and the left one at the end

        Vector3 GripOf(Hand h) => h.Limb.C.position + h.Limb.C.rotation * h.Grip * size;

        Vector3 BladeOf(Hand h) => h.Limb.C.rotation * h.Thumb;

        // From his fist to where it lies on top of his shoulder
        Vector3 OverShoulder(Hand h) => (h.Limb.A.position + Vector3.up * (0.11f * size) - GripOf(h)).normalized;

        // Brings a fist to a spot with its blade pointing some way. weight: 0 leaves the clip as it is
        void Put(Hand h, Vector3 to, Vector3 aim, float weight, Vector3 edge = default, bool kept = false, Hand lead = null)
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
            Reach(h.Limb, to - turn * h.Grip * size);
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
                if (gripped > 0 && !Fresh && h.Sat > -999)
                {
                    float most = 900 * beat;
                    to0 = h.Sat + Mathf.Clamp(Mathf.DeltaAngle(h.Sat, to0), -most, most);
                }
                h.Sits = to0;
                turn = Quaternion.AngleAxis(Mathf.DeltaAngle(sits, to0), shaft) * turn;
                Reach(h.Limb, to - turn * h.Grip * size);
            }
            for (int i = 0; i < 2; i++) // a forearm turns a quarter either way. For more than that the elbow swings out or in, round the line from his shoulder to his hand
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
            // a clip's own hand gives up what is still left over, and so does one that holds something out, a bit later
            if (aim == Vector3.zero || kept)
            {
                float most = kept ? 92 : 85,
                    past = Over(Turns(h, turn), -most, most);
                if (past != 0)
                    turn = Quaternion.AngleAxis(-past, (hand.position - fore.position).normalized) * turn;
            }
            Share(h, turn);
        }

        // A forearm turns along its whole length, so the bone has half of it and the wrist the other half
        void Share(Hand h, Quaternion hand)
        {
            var fore = h.Limb.B;
            fore.rotation =
                Quaternion.AngleAxis(Turns(h, hand) * 0.5f - Own(h), (h.Limb.C.position - fore.position).normalized) * fore.rotation;
            h.Limb.C.rotation = hand;
        }

        // How far his forearm is turned with the hand like this: 0 with the thumb up when he bends his elbow, and about 85 degrees either way is all there is. Past half a turn it keeps counting the way it went, so that it does not go from one end to the other in a frame. Seen along the forearm, from the hinge in his elbow
        float Turns(Hand h, Quaternion hand)
        {
            float near = Fresh ? 0 : h.Turned * 0.6f;
            return near
                + Mathf.DeltaAngle(near, Own(h) + Twist(Quaternion.Inverse(h.Limb.B.rotation * h.RestB) * (hand * h.RestC), h.Fore));
        }

        // and how much of that the bone of his forearm has
        static float Own(Hand h)
        {
            var bend = Quaternion.Inverse(h.Limb.A.rotation * h.RestA) * (h.Limb.B.rotation * h.RestB);
            return Twist(Quaternion.Inverse(Quaternion.FromToRotation(h.Fore, bend * h.Fore)) * bend, h.Fore);
        }

        static float Twist(Quaternion q, Vector3 axis) =>
            Mathf.DeltaAngle(0, 2 * Mathf.Atan2(q.x * axis.x + q.y * axis.y + q.z * axis.z, q.w) * Mathf.Rad2Deg);

        // Where a blade points says nothing about how it is rolled, and not everybody says which way the edge faces. Taken afresh every frame, that flips over whenever the clip's own hand points nearly the
        // other way, so it may not roll faster than a wrist does
        Quaternion Steady(Hand h, Quaternion turn, float weight)
        {
            var home = Quaternion.Inverse(root.rotation);
            var now = home * turn;
            if (Fresh || !h.Known)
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
            if (less != 0 || flat != 0)
            {
                Vector3 swing = Vector3.Cross(fore, up) * (thumb - less) + Vector3.Cross(fore, side) * (palm - flat);
                h.Limb.C.rotation = Quaternion.AngleAxis(swing.magnitude, swing.normalized) * straight;
            }
            float past = Over(Turns(h, h.Limb.C.rotation), -88 - room, 88 + room); // and the forearm with it, which a bent wrist says little about until it is straight again
            if (past != 0)
                Share(h, Quaternion.AngleAxis(-past, fore) * h.Limb.C.rotation);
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

        void Hands(Person f)
        {
            for (int i = 0; i < armBones.Length; i++)
            {
                var q = bones[armBones[i]].localRotation;
                moves[i] = Quaternion.Angle(given[i], q);
                given[i] = q;
            }
            foreach (var h in fists)
            {
                h.Swung = 0;
                h.Sat = gripped > 0 ? h.Sits : -9999;
                if (gripped <= 0)
                    h.Sits = -9999;
            }
            apart =
                f.Right == Parts.Hammer ? 0.22f
                : f.Right == Parts.Sword ? 0.14f
                : 0.17f;
            float let = Mathf.Clamp((float)f.Ease, 0.05f, 0.13f); // a cut takes its hand back as fast as it takes the rest of him
            Keep(handR, f.HoldRight, V(f.HandRight), V(f.AimRight), V(f.EdgeRight), let, f.Stuck ? 1 : 0);
            Keep(handL, f.HoldLeft, V(f.HandLeft), V(f.AimLeft), Vector3.zero, let);
            snaps = f.Aimed > 0 != aimed > 0 && !Fresh; // onto another blade and off it again he goes from how he was drawn last. What he held it with is no guide to the next cut
            aimed = (float)f.Aimed;
            if (f.Aimed > 0)
            {
                through = root.InverseTransformPoint(V(f.Through));
                aims = f.Other;
            }
            gripped = Fresh ? (float)f.Grip : Mathf.MoveTowards(gripped, (float)f.Grip, beat / 0.16f);
            shouldered = Fresh ? (float)f.Shouldered : Mathf.MoveTowards(shouldered, (float)f.Shouldered, beat / 0.25f);
            // as the clip has them, but with the elbow where such a forearm can have it
            Store(clear);
            if (f.Grip <= 0 || gripped < 1)
            {
                foreach (var h in fists)
                    if (h.Hold <= 0)
                    {
                        if (f.Raised > 0 && h == handR)
                            Put(h, GripOf(h), Vector3.up, (float)f.Raised);
                        if (shouldered > 0 && h == handR && f.Right != null)
                            Put(h, GripOf(h), OverShoulder(h), Eased(shouldered));
                        Put(h, GripOf(h), Vector3.zero, 1);
                        Free(h);
                    }
            }
            Wrists();
            void Wrists()
            {
                if (f.Right != Parts.Lance || f.HoldRight <= 0)
                    Bounds(handR);
                Bounds(handL);
            }
            float part = gripped;
            bool partly = part > 0 && part < 1 && f.Aimed <= 0;
            if (partly) // on his way to the hilt or off it he is somewhere between his arms without it and with both fists on it, and that is worked out as if they were. Brought there by halves, a hand would still be a forearm away in the last frame before it closes
            {
                Store(loose);
                Restore(clear);
                Wrists();
                foreach (var h in fists)
                    h.Swung = 0;
                gripped = 1;
            }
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
                if (Fresh || !met)
                {
                    met = true;
                    Start();
                    for (float step = 32; step > 2; step /= 2)
                    for (int i = 0; i < 2; i++)
                        Search(step);
                }
                else if (beat > 0)
                    Search(240 * beat);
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
                    Store(kept);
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
                    Restore(kept);
                }
                void Start() // the spot to search from: the best of a few all round, or it may end in the nearest dip and not the deepest
                {
                    round = default;
                    Store(kept);
                    float best = float.MaxValue;
                    var from = Vector3.zero;
                    for (int across = -1; across <= 1; across++)
                    for (int high = -1; high <= 1; high++)
                    for (int near = -1; near <= 1; near++)
                    {
                        var by = new Vector3(high * 45, across * 45, near * 30);
                        float pain = Try(by);
                        if (pain < best)
                        {
                            best = pain;
                            from = by;
                        }
                    }
                    Restore(kept);
                    round = from;
                }
                float Try(Vector3 by)
                {
                    Restore(kept);
                    Cross(by, 1);
                    float pain = Pain(meets) + by.sqrMagnitude * 0.02f;
                    if (other != null)
                    {
                        Vector3 aim = BladeOf(meets),
                            to = GripOf(meets) - aim * (apart * size);
                        Put(other, to, aim, 1, lead: meets);
                        pain +=
                            Pain(other)
                            + girth.WayOut(to - aim * (0.1f * size), 0.03f, size).sqrMagnitude / (size * size) * 60000 /* nor the end of the hilt */
                            + (GripOf(other) - to).sqrMagnitude / (size * size) * 200000;
                    }
                    return pain;
                }
            }
            else
                met = false;
            if (meets != null)
            {
                Bounds(meets, 12);
                Onto();
            }
            void Onto()
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector3 blade = BladeOf(meets),
                        gap = Vector3.ProjectOnPlane(spot - GripOf(meets), blade);
                    if (gap.magnitude < 0.01f * size)
                        break;
                    Reach(meets.Limb, meets.Limb.C.position + gap * aimed);
                    Bounds(meets, 12);
                }
            } // what his wrist gave up, his arm makes good, so the blades still touch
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
                if (gripped < 1)
                {
                    Free(main);
                    Free(off);
                }
                // and where that is not enough his wrist has the last word. A hand that is letting go is free again
                if (gripped < 1)
                    Bounds(off, f.Aimed > 0 ? 12 : 0);
                else if (f.Aimed <= 0)
                    for (int i = 0; i < 2; i++)
                    {
                        Bounds(off);
                        Reach(off.Limb, GripOf(main) - BladeOf(main) * (apart * size) - off.Limb.C.rotation * off.Grip * size);
                    }
                if (gripped >= 1 && f.Aimed <= 0)
                {
                    Around(main, off);
                    Together(main, off);
                }
                // also when he meets a blade, where he may go a bit further
                if (f.Aimed > 0)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        Bounds(main, 12);
                        if (meets == main)
                            Onto();
                        Together(main, off);
                    }
                }
            }
            if (partly)
            {
                gripped = part;
                Blend(loose, Eased(part));
                foreach (var h in fists) // the shortest way from the one to the other may lead through his belly
                {
                    for (int i = 0; i < 2; i++)
                        Reach(h.Limb, h.Limb.C.position + Round(h) * (4 * part * (1 - part)));
                    Bounds(h);
                }
            }
        }

        readonly Quaternion[] clear = new Quaternion[6], // his arms as the clip has them, with whatever the game put in his hands
            loose = new Quaternion[6]; // and with nothing for the two of them to hold together

        void Store(Quaternion[] arms)
        {
            for (int i = 0; i < armBones.Length; i++)
                arms[i] = bones[armBones[i]].localRotation;
        }

        void Restore(Quaternion[] arms)
        {
            for (int i = 0; i < armBones.Length; i++)
                bones[armBones[i]].localRotation = arms[i];
        }

        // From those arms this far toward how they are now
        void Blend(Quaternion[] from, float much)
        {
            for (int i = 0; i < armBones.Length; i++)
                bones[armBones[i]].localRotation = Quaternion.Slerp(from[i], bones[armBones[i]].localRotation, much);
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
            return Within(h) * 60000
                + Past(thumb, -30, 15)
                + Past(palm, -40, 40)
                + Past(Turns(h, h.Limb.C.rotation), -70, 70)
                + Past(Rolled(h), -85, 85)
                + Past(Mathf.Asin(Mathf.Clamp(arm.x * (h == handL ? 1 : -1), -1, 1)) * Mathf.Rad2Deg, -90, 30);
        }

        // How far this arm is inside his own body, in metres and squared, from the elbow to the wrist. A shoulder always is
        float Within(Hand h)
        {
            float sum = 0;
            for (int i = 0; i <= 4; i++)
                sum += WayOut(h, i * 0.25f).sqrMagnitude;
            return sum / (size * size);
        }

        Vector3 WayOut(Hand h, float along) => girth.WayOut(Vector3.Lerp(h.Limb.B.position, h.Limb.C.position, along), 0.03f, size);

        // and which way his hand has to go to bring all of it out again
        Vector3 Round(Hand h)
        {
            var most = Vector3.zero;
            for (float along = 0.25f; along <= 1; along += 0.25f)
            {
                var way = WayOut(h, along);
                if (way.sqrMagnitude > most.sqrMagnitude)
                    most = way;
            }
            return most;
        }

        // An arm that holds nothing with the other one is free to go round his body. Most of them are stouter than the person in the recording
        void Free(Hand h)
        {
            for (int i = 0; i < 3; i++)
            {
                var way = Round(h);
                if (way.sqrMagnitude < 1e-5f)
                    return;
                Put(h, GripOf(h) + way, Vector3.zero, 1);
                Elbow(h);
            }
        }

        // The same with both fists on a hilt: they go together
        void Around(Hand main, Hand off)
        {
            for (int i = 0; i < 3; i++)
            {
                Vector3 one = Round(main),
                    two = Round(off),
                    way = one.sqrMagnitude > two.sqrMagnitude ? one : two;
                if (way.sqrMagnitude < 1e-5f)
                    return;
                Reach(main.Limb, main.Limb.C.position + way);
                Elbow(main);
                Bounds(main);
                var aim = BladeOf(main);
                Put(off, GripOf(main) - aim * (apart * size), aim, 1, lead: main);
                Elbow(off);
                Bounds(off);
                Reach(off.Limb, GripOf(main) - aim * (apart * size) - off.Limb.C.rotation * off.Grip * size);
            }
        }

        // His elbow swings out of his side, round the line from his shoulder to his hand, which stays where it is
        void Elbow(Hand h)
        {
            Vector3 from = h.Limb.A.position,
                line = (h.Limb.C.position - from).normalized,
                most = Vector3.zero,
                spot = Vector3.zero;
            for (float along = 0; along < 0.6f; along += 0.25f)
            {
                var way = WayOut(h, along);
                if (way.sqrMagnitude <= most.sqrMagnitude)
                    continue;
                most = way;
                spot = Vector3.Lerp(h.Limb.B.position, h.Limb.C.position, along);
            }
            Vector3 round = Vector3.ProjectOnPlane(spot - from, line),
                goes = Vector3.Cross(line, round);
            float by = Vector3.Dot(goes, most) / Mathf.Max(0.01f * size * size, goes.sqrMagnitude) * Mathf.Rad2Deg;
            by *= Mathf.Clamp01(Vector3.Dot(h.Limb.B.position - from, hips.position - neck.position) / (h.Limb.Up * size * 0.25f)); // an arm he holds up has its elbow out already
            if (Mathf.Abs(by) < 0.5f)
                return;
            var hand = h.Limb.C.rotation;
            by = Mathf.Clamp(h.Swung + by, -35, 35) - h.Swung; // all together no further than this in one frame, or his upper arm goes over the top
            h.Swung += by;
            float rolled = Rolled(h);
            var before = h.Limb.A.rotation;
            h.Limb.A.rotation = Quaternion.AngleAxis(by, line) * before;
            float over = Mathf.Abs(Rolled(h)) - Mathf.Max(85, Mathf.Abs(rolled)); // nor does his upper arm roll further than a shoulder lets it
            if (over > 0)
                h.Limb.A.rotation = Quaternion.AngleAxis(by * Mathf.Clamp01(1 - over / Mathf.Max(1, Mathf.Abs(by))), line) * before;
            Share(h, hand);
        }

        // How far his upper arm is rolled in its shoulder: 0 as it is when it hangs down, wherever it points now
        float Rolled(Hand h)
        {
            var q = Quaternion.Inverse(chest.rotation * chestRest) * (h.Limb.A.rotation * h.RestA);
            return Twist(Quaternion.Inverse(Quaternion.FromToRotation(h.Hangs, q * h.Hangs)) * q, h.Hangs);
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
                if (Fresh || h.Hold <= 0)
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
            h.Hold = Fresh ? (float)hold : Mathf.MoveTowards(h.Hold, (float)hold, beat / (hold > 0 ? 0.13f : let));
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

        // The same for his legs. Going down into a slide the floor pushes a knee up, and it may swing from the one side to the other at once
        void Strides()
        {
            float most = Mathf.Max(50, 3000 * beat);
            if (Fresh)
                Array.Clear(legOffs, 0, legOffs.Length);
            for (int leg = 0; leg < 2; leg++)
            {
                bool jumps = false,
                    going = false;
                for (int i = leg * 3; i < leg * 3 + 3; i++)
                {
                    var q = bones[i + 1].localRotation;
                    going |= legOffs[i].Left;
                    jumps |= !Fresh && Quaternion.Angle(legSolved[i], q) > most; // it is the answer that jumps. What was drawn is on its way to the one before
                    float left = legOffs[i].Next(beat);
                    legSolved[i] = q;
                    if (left != 0)
                        q = Quaternion.AngleAxis(left * Mathf.Rad2Deg, legOffs[i].Way) * q;
                    bones[i + 1].localRotation = q;
                }
                if (jumps)
                    for (int i = leg * 3; i < leg * 3 + 3; i++)
                    {
                        Transition.Spin(seen[i + 1] * Quaternion.Inverse(legSolved[i]), out var axis, out float angle);
                        legOffs[i] = Settle.Begin(axis, angle, angle, beat, 0.1f);
                        bones[i + 1].localRotation = Quaternion.AngleAxis(legOffs[i].Next(beat) * Mathf.Rad2Deg, axis) * legSolved[i];
                    }
                var l = leg == 0 ? legL : legR;
                if (jumps || going || !l.On) // the floor may have pushed it up further than a hip goes
                {
                    if (!l.On)
                        Hip(l.Limb, leg == 0 ? -1 : 1);
                    Joint(l.Limb);
                    Ankle(l);
                }
            }
        }

        readonly Settle[] legOffs = new Settle[6];
        readonly Quaternion[] legSolved = new Quaternion[6];

        // His arms are worked out afresh every frame, and now and then another answer is suddenly the better one. No arm is somewhere else from one frame to the next, so it goes over from where it was
        void Steadied(Person f)
        {
            bool jumps = snaps;
            Hand main = f.Other ? handL : handR,
                off = f.Other ? handR : handL;
            var back = Quaternion.Inverse(main.Limb.C.rotation);
            Vector3 beside = back * (GripOf(off) - GripOf(main)); // where the one hand is, seen from the other
            var facesBy = back * off.Limb.C.rotation;
            float most = Mathf.Max(45, 2000 * beat);
            if (Fresh)
                Array.Clear(offs, 0, offs.Length);
            for (int i = 0; i < armBones.Length; i++)
            {
                var q = bones[armBones[i]].localRotation;
                float way = offs[i].Next(beat);
                float turned = Fresh ? 0 : Quaternion.Angle(solved[i], q);
                jumps |= turned - moves[i] > most || turned > Mathf.Max(75, 4500 * beat); // a fast cut is no jump: there the clip itself turns that much, whatever the frame rate
                solved[i] = q;
                if (way != 0)
                    q = Quaternion.AngleAxis(way * Mathf.Rad2Deg, offs[i].Way) * q;
                bones[armBones[i]].localRotation = q;
            }
            for (int i = 0; i < armBones.Length; i++)
            {
                if (jumps)
                {
                    Transition.Spin(shown[i] * Quaternion.Inverse(solved[i]), out var axis, out float angle);
                    offs[i] =
                        aimed > 0
                            ? Settle.Begin(axis, angle, angle * (1 + 1.1f * beat / Reaches), beat, Reaches) /* at speed from the first frame on, or he would cover most of it in one */
                            : Settle.Begin(axis, angle, angle, beat, 0.11f);
                    bones[armBones[i]].localRotation = Quaternion.AngleAxis(offs[i].Next(beat) * Mathf.Rad2Deg, axis) * solved[i];
                }
            }
            // on the way there an elbow is still a hinge, and a forearm and a wrist have their limits too
            if (jumps || offs[0].Left || offs[3].Left)
            {
                Joint(handL.Limb);
                Joint(handR.Limb);
                if (gripped <= 0 && aimed <= 0)
                    foreach (var h in fists)
                        if (h.Hold <= 0)
                            Put(h, GripOf(h), Vector3.zero, 1);
                Bounds(handL, aimed * 12);
                Bounds(handR, aimed * 12);
                if (gripped >= 1 || aimed > 0 && gripped > 0)
                    Together(main, off);
                else if (gripped > 0) // on the way to the hilt or off it the one hand keeps to the other as it was worked out. So there is nothing left to do once his arms have settled, and nothing new once the grip has closed
                {
                    Store(loose);
                    var turn = main.Limb.C.rotation * facesBy;
                    Reach(off.Limb, GripOf(main) + main.Limb.C.rotation * beside - turn * off.Grip * size);
                    Share(off, turn);
                    Bounds(off);
                    Blend(loose, Eased(gripped));
                }
                float between = 4 * gripped * (1 - gripped);
                if (f.Grip <= 0 && between > 0 && aimed <= 0) // the shortest way from a hilt to his side leads through his belly
                {
                    var h = f.Other ? handR : handL;
                    for (int i = 0; i < 3; i++)
                        Reach(h.Limb, h.Limb.C.position + Round(h) * between);
                    Bounds(h);
                }
            }
            for (int i = 0; i < armBones.Length; i++)
                shown[i] = bones[armBones[i]].localRotation;
            foreach (var h in fists)
                h.Turned = Turns(h, h.Limb.C.rotation);
        }

        // Both fists on the hilt again, after each arm went its own way there. Where the other arm is too short for it the first hand comes to meet it
        void Together(Hand main, Hand off)
        {
            if (gripped < 1)
            {
                Put(off, GripOf(main) - BladeOf(main) * (apart * size), BladeOf(main), gripped, lead: main);
                Bounds(off, aimed * 12);
                return;
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 aim = BladeOf(main),
                    to = GripOf(main) - aim * (apart * size);
                Put(off, to, aim, 1, lead: main);
                Bounds(off, aimed * 12);
                Reach(off.Limb, to - off.Limb.C.rotation * off.Grip * size);
                Vector3 gap = GripOf(off) - to;
                if (gap.magnitude < 0.004f * size || i == 7)
                    break;
                Reach(main.Limb, main.Limb.C.position + gap);
                Bounds(main, aimed * 12);
            }
        }

        const float Reaches = 0.05f;
        bool snaps; // his blade goes to meet another one from this frame on: his arms are there three frames later
        readonly Quaternion[] seen = new Quaternion[Upper]; // his legs, as they were drawn
        readonly Settle[] offs = new Settle[6];
        readonly Quaternion[] given = new Quaternion[6]; // his arms as the clip has them, and how far it turned each bone since the frame before
        readonly float[] moves = new float[6];
        readonly Quaternion[] shown = new Quaternion[6],
            solved = new Quaternion[6];

        static float Eased(float k) => k * k * (3 - 2 * k);

        static readonly Color hot = new Color(0.92f, 0.98f, 1, 0.9f); // steel that blazes

        void Held(Hand h, Person f, HeldModel part, bool cuts, ModelDrawer models, Vector3 home)
        {
            if (part == null)
            {
                h.Trail.Clear();
                return;
            }
            Vector3 grip = GripOf(h);
            var way = Quaternion.LookRotation(-BladeOf(h), h.Limb.C.rotation * h.Knuckles);
            if (h == handR)
                held = Quaternion.Inverse(root.rotation) * way;
            Vector3 aim = way * Vector3.back;
            if (part == Parts.Sword)
                grip -= aim * (Under * size);
            float far = size * (float)f.Long;
            Color wash = ToUnity.Color(f.Tint);
            wash.a = (float)(f.Tinted * 0.7);
            wash = Color.Lerp(wash, hot, (float)f.Ablaze);
            if (!f.Hidden)
                models.Add(part, Matrix4x4.TRS(grip, way, new Vector3(size, size, far)), wash, 1, (float)f.Eclipsed, (float)f.Gone);
            if (Fresh)
                h.Trail.Clear();
            if (cuts && !still)
                h.Trail.Add(grip - home, grip + aim * (models.LengthOf(part) * far) - home);
            h.Trail.Draw(home, ToUnity.Color(f.Trail), beat, f.Hidden ? null : models);
            if (f.Hidden)
                return;
            if (f.Ablaze > 0.02)
                models.Blaze(grip, grip + aim * (models.LengthOf(part) * far), size, (float)f.Ablaze);
            if (f.Eclipsed > 0)
                models.Eclipse(grip, grip + aim * (models.LengthOf(part) * far), size, (float)f.Eclipsed);
            var point = grip + aim * (models.LengthOf(part) * far * 0.8f); // a blade that cuts lights what is round it
            if (h.Trail.Fresh > 0 && f.Trail != Palette.Void)
                Night.Lamp(point, 4.2f * size, ToUnity.Color(f.Trail), 0.9f * h.Trail.Fresh);
        }
    }
}
