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
                Top,
                Was,
                Held,
                Off;
            public bool On,
                Down;
            public float Go,
                Late;
        }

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
            if (!f.Planted && !runs) // off the floor, into a jump or a slide: from where his foot was, not straight to where the clip has it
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
                    l.Down =
                        ankle.y + (float)f.Sink * size + low < floor + (runs ? 0.03f : 0.05f) * size
                        && (runs ? Clips.RunsOn(l == legL, f.At) : speed < 1.6f * size);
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
                bool behind = runs && Vector3.Dot(l.Held - l.Limb.A.position, root.forward) < -0.62f * size; // on the run a foot that is this far back has left the floor, whatever a blend out of a jump makes of it
                if (l.On && (behind || !down || (far > limit || l.Late > 0.22f) && (other.Go < 0.3f || far > limit * 2.4f)))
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
                if (!l.On && (l.Go <= 0 || runs) && down && !(runs && Vector3.Dot(foot - l.Limb.A.position, root.forward) < -0.3f * size))
                {
                    l.On = true;
                    l.Held = foot;
                }
            }
            var to = foot - ball;
            to.y = Mathf.Max(to.y, floor - low);
            if ((to - ankle).sqrMagnitude > 1e-6f)
                Reach(l.Limb, to);
            for (int i = 0; i < 2; i++) // a shin leans only so far over a foot. After that the heel comes up, and he stands on the ball of it
            {
                var sole = l.Limb.C;
                Vector3 toes = sole.rotation * (l.Ball - l.Heel).normalized,
                    shin = (l.Limb.B.position - sole.position).normalized;
                float over = 90 - Vector3.Angle(toes, shin) - 35;
                if (over <= 0)
                    break;
                Vector3 stays = sole.position + sole.rotation * l.Ball * size;
                sole.rotation = Quaternion.AngleAxis(-over, Vector3.Cross(toes, shin).normalized) * sole.rotation;
                Reach(l.Limb, stays - sole.rotation * l.Ball * size);
            }
            Vector3 on = l.Limb.C.position + l.Limb.C.rotation * l.Ball * size;
            Ankle(l);
            for (int i = 0; l.On && i < 2; i++) // he turns on the ball of it, and then his shin stands otherwise
            {
                Reach(l.Limb, on - l.Limb.C.rotation * l.Ball * size);
                Ankle(l);
            }
        }
    }
}
