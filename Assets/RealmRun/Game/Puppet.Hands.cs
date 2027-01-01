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
                Tip;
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

        Vector3 GripOf(Hand h) => h.Limb.C.position + h.Limb.C.rotation * h.Grip * size;

        Vector3 BladeOf(Hand h) => h.Limb.C.rotation * h.Thumb;

        // Brings a fist to a spot with its blade pointing some way. weight: 0 leaves the clip as it is
        void Put(Hand h, Vector3 to, Vector3 aim, float weight, Vector3 edge = default, bool kept = false)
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
            Vector3 along = (hand.position - fore.position).normalized;
            var twist = turn * Quaternion.Inverse(hand.rotation);
            float roll = 2 * Mathf.Atan2(Vector3.Dot(new Vector3(twist.x, twist.y, twist.z), along), twist.w) * Mathf.Rad2Deg;
            roll = Mathf.DeltaAngle(0, roll);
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

        void Hands(Figure f)
        {
            apart = f.Right == Part.Hammer ? 0.28f : 0.17f;
            float let = Mathf.Clamp((float)f.Ease, 0.05f, 0.13f); // a cut takes its hand back as fast as it takes the rest of him
            if (f.Rest > 0)
            {
                var (at, aim) = OnShoulder();
                Keep(handR, f.Rest, at, aim, Vector3.up, let, 1);
            }
            else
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
                aims = f.Lefty || f.Other;
            }
            if (fresh)
            {
                pass = 0;
                leads = f.Lefty;
            }
            else if (leads != f.Lefty)
            {
                leads = f.Lefty;
                pass = 1;
                gripped = 0;
                passAt = heldAt;
                passTurn = held;
            }
            else
                pass = Mathf.MoveTowards(pass, 0, beat / 0.14f);
            gripped = fresh ? (float)f.Grip : Mathf.MoveTowards(gripped, (float)f.Grip, beat / 0.1f);
            Hand main = f.Lefty || f.Other ? handL : handR,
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
                float far = Vector3.Distance(spot, grip),
                    good = Mathf.Clamp(far, 0.45f * size, 0.85f * size);
                Vector3 shoulder = meets.Limb.A.position,
                    to = spot - way * good;
                to = shoulder + Vector3.ClampMagnitude(to - shoulder, (meets.Limb.Up + meets.Limb.Low) * size * 0.97f);
                Put(meets, to, (spot - to).normalized, aimed);
            }
            if (gripped > 0) // the hilt goes where both his arms can get to it, and the blade still crosses that spot
            {
                Vector3 aim = BladeOf(main),
                    at = GripOf(main),
                    was = at;
                Vector3 mainWrist = main.Limb.C.position - at,
                    offWrist = -(Quaternion.FromToRotation(BladeOf(off), aim) * off.Limb.C.rotation * off.Grip) * size;
                for (int i = 0; i < 6; i++)
                {
                    at = Near(off, at - aim * (apart * size) + offWrist) - offWrist + aim * (apart * size);
                    at = Near(main, at + mainWrist) - mainWrist;
                    if (meets == main)
                        aim = Vector3.Slerp(aim, (spot - at).normalized, aimed);
                }
                if (at != was)
                {
                    Put(main, at, aim, gripped);
                    aim = BladeOf(main);
                    at = GripOf(main);
                }
                Put(off, at - aim * (apart * size), aim, gripped);
            }
        }

        Vector3 Near(Hand h, Vector3 wrist)
        {
            var shoulder = h.Limb.A.position;
            return shoulder + Vector3.ClampMagnitude(wrist - shoulder, (h.Limb.Up + h.Limb.Low) * size * 0.985f);
        }

        // Where his fist goes for the shaft to lie on his shoulder. It goes by the shoulder itself, so it stays there however he leans
        (Vector3, Vector3) OnShoulder()
        {
            var aim = (root.right * 0.14f + Vector3.up * 0.42f - root.forward * 0.90f).normalized;
            var top = Vector3.Lerp(handR.Limb.A.position, neck.position, -0.04f) + Vector3.up * (0.10f * size);
            return (top - aim * (0.40f * size), aim);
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

        static float Eased(float k) => k * k * (3 - 2 * k);

        void Held(Hand h, Figure f, Part part, bool cuts, ModelDrawer models, Vector3 home)
        {
            if (h == handL && f.Lefty)
                part = f.Right;
            else if (h == handR && f.Lefty)
                part = Part.None;
            if (part == Part.None)
            {
                h.Trail.Clear();
                return;
            }
            Vector3 grip = GripOf(h);
            var way = Quaternion.LookRotation(-BladeOf(h), h.Limb.C.rotation * h.Knuckles);
            if (part == f.Right && (h == handL) == f.Lefty) // handing it from one hand to the other, it goes over in one smooth move
            {
                if (pass > 0)
                {
                    float k = pass * pass * (3 - 2 * pass);
                    grip = Vector3.Lerp(grip, root.TransformPoint(passAt), k);
                    way = Quaternion.Slerp(way, root.rotation * passTurn, k);
                }
                heldAt = root.InverseTransformPoint(grip);
                held = Quaternion.Inverse(root.rotation) * way;
            }
            Vector3 aim = way * Vector3.back;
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
