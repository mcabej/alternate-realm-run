using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Going from one clip to the next without a jump. The new clip takes over at once, and what is left of the old one dies out. It only ever
    /// costs one clip.
    /// </summary>
    sealed class Transition
    {
        readonly Settle[] settles;
        readonly float[] same;
        readonly Quaternion[] last,
            before;
        Vector3 hipsLast,
            hipsBefore;
        Settle hipsSettle;
        float lastStep;

        public Transition(int bones)
        {
            settles = new Settle[bones];
            same = new float[bones];
            last = new Quaternion[bones];
            before = new Quaternion[bones];
        }

        /// <summary>To another clip this bone goes from how it was seen, and not from how the clip before had it.</summary>
        public void From(int bone, Quaternion seen) => before[bone] = last[bone] = seen;

        /// <summary>All of him in as many seconds.</summary>
        public void Apply(Quaternion[] pose, ref Vector3 hips, bool turned, float ease, bool fresh, float dt)
        {
            Array.Fill(same, ease);
            Apply(pose, ref hips, turned, same, fresh, dt);
        }

        /// <summary>
        /// pose, hips: how the clip has him, changed into how he is. turned: this is another clip than a frame ago. eases: the seconds each bone gets
        /// for that, the hips first. fresh: he was not there a frame ago. dt: 0 while nothing moves.
        /// </summary>
        public void Apply(Quaternion[] pose, ref Vector3 hips, bool turned, float[] eases, bool fresh, float dt)
        {
            if (fresh)
            {
                Array.Clear(settles, 0, settles.Length);
                hipsSettle = default;
            }
            else if (turned)
            {
                for (int i = 0; i < pose.Length; i++)
                {
                    var undo = Quaternion.Inverse(pose[i]);
                    Spin(last[i] * undo, out var axis, out float angle);
                    var was = before[i] * undo;
                    float earlier = 2 * Mathf.Atan2(Vector3.Dot(new Vector3(was.x, was.y, was.z), axis), was.w);
                    earlier = Mathf.Repeat(earlier + Mathf.PI, 2 * Mathf.PI) - Mathf.PI;
                    settles[i] = Settle.Begin(axis, angle, earlier, lastStep, eases[i]);
                }
                Vector3 gap = hipsLast - hips,
                    way = gap.normalized;
                hipsSettle = Settle.Begin(way, gap.magnitude, Vector3.Dot(hipsBefore - hips, way), lastStep, eases[0]);
            }
            for (int i = 0; i < pose.Length; i++)
            {
                float left = settles[i].Next(dt);
                if (left != 0)
                    pose[i] = Quaternion.AngleAxis(left * Mathf.Rad2Deg, settles[i].Way) * pose[i];
            }
            hips += hipsSettle.Way * hipsSettle.Next(dt);
            if (dt <= 0 && !fresh)
                return;
            if (fresh)
            {
                Array.Copy(pose, before, pose.Length);
                hipsBefore = hips;
            }
            else
            {
                Array.Copy(last, before, last.Length);
                hipsBefore = hipsLast;
            }
            Array.Copy(pose, last, pose.Length);
            hipsLast = hips;
            lastStep = dt;
        }

        /// <summary>A turn as an axis and an angle, the short way round.</summary>
        public static void Spin(Quaternion q, out Vector3 axis, out float angle)
        {
            if (q.w < 0)
                q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            var v = new Vector3(q.x, q.y, q.z);
            float n = v.magnitude;
            angle = 2 * Mathf.Atan2(n, q.w);
            axis = n > 1e-6f ? v / n : Vector3.up;
        }
    }
}
