using UnityEngine;

namespace RealmRun
{
    /// <summary>Step 3: feet.</summary>
    public sealed partial class Puppet
    {
        // Ball and Heel: from his ankle, in the foot's own space. Held: the spot he stands on. Off: how far from the clip his foot still is while it steps, Go: how much of that step is left, and Late: how long he has stood on a spot that is not quite right
        sealed class Leg
        {
            public Limb Limb;
            public Vector3 Ball,
                Heel,
                Was,
                Held,
                Off;
            public bool On,
                Down;
            public float Go,
                Late;
        }

        // ---------- 3. Feet ----------
        // The ball of a foot that is down stays where it is while he turns, leans, is pushed or lifts his heel. When it has fallen too far behind he takes
        // a step, one foot at a time
        void Stand(Leg l, Leg other, Figure f, float floor)
        {
            bool runs = f.Move == Clips.Run;
            Vector3 ankle = l.Limb.C.position,
                ball = l.Limb.C.rotation * l.Ball * size,
                foot = ankle + ball;
            float limit = (runs ? 0.4f : 0.2f) * size,
                low = Mathf.Min(ball.y, (l.Limb.C.rotation * l.Heel).y * size);
            floor += (float)f.Rise * (foot.z - root.position.z);
            if (f.Aloft || floor < -9)
            {
                l.On = l.Down = false;
                l.Go = 0;
                l.Was = foot - root.position;
                return;
            }
            if (!f.Planted && !runs)
            {
                l.On = false;
                l.Go = 0;
            }
            else
            {
                var own = foot - root.position;
                float speed = beat > 0 ? Vector3.ProjectOnPlane(own - l.Was, Vector3.up).magnitude / beat : 0;
                if (beat > 0 || fresh)
                {
                    l.Down = ankle.y + (float)f.Sink * size + low < floor + (runs ? 0.03f : 0.05f) * size && (runs || speed < 1.6f * size);
                    l.Was = own;
                }
                bool down = l.Down;
                if (fresh)
                {
                    l.On = down;
                    l.Held = foot;
                    l.Go = 0;
                }
                float far = Vector3.ProjectOnPlane(l.Held - foot, Vector3.up).magnitude;
                l.Late = l.On && !runs && far > 0.05f * size ? l.Late + beat : 0;
                if (l.On && (!down || (far > limit || l.Late > 0.22f) && (other.Go < 0.3f || far > limit * 2.4f)))
                {
                    l.On = false;
                    l.Off = l.Held - foot;
                    l.Off.y = 0;
                    l.Go = l.Off.magnitude > 1.5f ? 0 : 1;
                    l.Late = 0;
                }
                if (l.On)
                {
                    foot.x = l.Held.x;
                    foot.z = l.Held.z;
                }
                else if (l.Go > 0)
                {
                    l.Go = Mathf.Max(0, l.Go - beat / 0.15f);
                    float k = l.Go * l.Go * (3 - 2 * l.Go);
                    foot += l.Off * k;
                    if (down && !runs)
                        foot.y += Mathf.Sin(l.Go * Mathf.PI) * Mathf.Min(0.13f * size, l.Off.magnitude * 0.45f);
                }
                if (!l.On && (l.Go <= 0 || runs) && down)
                {
                    l.On = true;
                    l.Held = foot;
                }
            }
            var to = foot - ball;
            to.y = Mathf.Max(to.y, floor - low);
            if ((to - ankle).sqrMagnitude > 1e-6f)
                Reach(l.Limb, to);
        }
    }
}
