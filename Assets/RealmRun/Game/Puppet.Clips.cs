using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace RealmRun
{
    /// <summary>Steps 1 and 2: the clip, and going from one clip to the next.</summary>
    public sealed partial class Puppet
    {
        // ---------- 1. The clip ----------
        void Sample(Clip clip, double at, Quaternion[] into, out Vector3 middle)
        {
            if (!inputs.TryGetValue(clip, out int n))
            {
                if (clips == null || clips.Count == 0)
                {
                    clips = new Dictionary<string, AnimationClip>();
                    foreach (var c in Resources.LoadAll<AnimationClip>("Moves"))
                        clips[c.name] = c;
                }
                var made = AnimationClipPlayable.Create(graph, clips[Clips.FileOf(clip)]);
                made.SetApplyFootIK(false);
                made.SetApplyPlayableIK(false);
                n = inputs[clip] = mixer.AddInput(made, 0);
            }
            if (playing != n)
            {
                if (playing >= 0)
                    mixer.SetInputWeight(playing, 0);
                mixer.SetInputWeight(n, 1);
                playing = n;
            }
            var p = mixer.GetInput(n);
            p.SetTime(at);
            p.SetTime(at);
            graph.Evaluate(0);
            for (int i = 0; i < bones.Length; i++)
                into[i] = bones[i].localRotation;
            middle = hips.localPosition;
        }

        // ---------- 2. From one clip to the next ----------
        // The new clip takes over at once. What is left of the old one is how far off he still is and how fast that was changing, and it dies out along
        // one smooth curve. Jerk-free, and it only ever costs one clip. This is David Bollo's inertialization, from Gears of War 4
        struct Settle
        {
            public Vector3 Way;
            float a,
                b,
                c,
                half,
                speed,
                off,
                time,
                t;

            public static Settle Begin(Vector3 way, float off, float earlier, float dt, float time)
            {
                float v = dt > 0 ? (off - earlier) / dt : 0;
                if (v * off > 0)
                    v = 0;
                if (off != 0 && v != 0)
                    time = Mathf.Min(time, -5 * off / v);
                if (time < 0.001f)
                    return default;
                float now = Mathf.Max(0, (-8 * v * time - 20 * off) / (time * time)),
                    t2 = time * time,
                    t3 = t2 * time;
                return new Settle
                {
                    Way = way,
                    off = off,
                    speed = v,
                    half = now / 2,
                    time = time,
                    a = -(now * t2 + 6 * v * time + 12 * off) / (2 * t3 * t2),
                    b = (3 * now * t2 + 16 * v * time + 30 * off) / (2 * t2 * t2),
                    c = -(3 * now * t2 + 12 * v * time + 20 * off) / (2 * t3),
                };
            }

            public bool Left => t < time;

            public float Next(float dt)
            {
                t += dt;
                if (t >= time)
                    return 0;
                return ((((a * t + b) * t + c) * t + half) * t + speed) * t + off;
            }
        }

        void Blend(Figure f, float dt)
        {
            bool turned = f.Move != move || f.Arms != upper || f.Cue != cue;
            move = f.Move;
            upper = f.Arms;
            cue = f.Cue;
            if (fresh)
            {
                Array.Clear(settles, 0, settles.Length);
                hipsSettle = default;
            }
            else if (turned)
            {
                // off the floor, his legs go on from how they were seen. They stood on a spot, and the clip under them did not
                if (!f.Planted && f.Move != Clip.Run)
                    for (int i = 1; i < Upper; i++)
                        before[i] = last[i] = seen[i];
                for (int i = 0; i < bones.Length; i++)
                {
                    var undo = Quaternion.Inverse(pose[i]);
                    Spin(last[i] * undo, out var axis, out float angle);
                    var was = before[i] * undo;
                    float earlier = 2 * Mathf.Atan2(Vector3.Dot(new Vector3(was.x, was.y, was.z), axis), was.w);
                    earlier = Mathf.Repeat(earlier + Mathf.PI, 2 * Mathf.PI) - Mathf.PI;
                    settles[i] = Settle.Begin(axis, angle, earlier, lastStep, (float)(i >= Upper && f.ArmsEase > 0 ? f.ArmsEase : f.Ease));
                }
                if (f.Aimed > 0) // to another blade his arms go by themselves, see Steadied. To blend the clip under that as well would move the spot they are on the way to
                    foreach (int i in armBones)
                        settles[i] = default;
                Vector3 gap = hipsLast - hipsPose,
                    way = gap.normalized;
                hipsSettle = Settle.Begin(way, gap.magnitude, Vector3.Dot(hipsBefore - hipsPose, way), lastStep, (float)f.Ease);
            }
            for (int i = 0; i < bones.Length; i++)
            {
                float left = settles[i].Next(dt);
                if (left != 0)
                    pose[i] = Quaternion.AngleAxis(left * Mathf.Rad2Deg, settles[i].Way) * pose[i];
            }
            hipsPose += hipsSettle.Way * hipsSettle.Next(dt);
            if (dt <= 0 && !fresh)
                return;
            if (fresh)
            {
                Array.Copy(pose, before, pose.Length);
                hipsBefore = hipsPose;
            }
            else
            {
                Array.Copy(last, before, last.Length);
                hipsBefore = hipsLast;
            }
            Array.Copy(pose, last, pose.Length);
            hipsLast = hipsPose;
            lastStep = dt;
        }

        static float Supple(float angle) => angle < 25 ? angle : 25 + 25 * (1 - Mathf.Exp((25 - angle) / 25)); // never past 50 degrees, and it does not stop dead there

        static void Spin(Quaternion q, out Vector3 axis, out float angle)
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
