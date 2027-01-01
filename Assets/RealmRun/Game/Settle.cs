using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// What is left of a difference, and how fast that was changing, dying out along one smooth curve without a jerk. This is David Bollo's
    /// inertialization, from Gears of War 4.
    /// </summary>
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

        /// <summary>Whether there is any of it left.</summary>
        public bool Left => t < time;

        public float Next(float dt)
        {
            t += dt;
            if (t >= time)
                return 0;
            return ((((a * t + b) * t + c) * t + half) * t + speed) * t + off;
        }
    }
}
