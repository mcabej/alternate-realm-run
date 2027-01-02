using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>A ring of light that runs up him from the sign on the floor when he becomes different. What it has passed is new.</summary>
    sealed class Shine
    {
        const float Takes = 0.85f; // seconds to run up him
        readonly Pen pen;
        float since = 9,
            much;

        public Shine(Pen pen)
        {
            this.pen = pen;
        }

        /// <summary>much: 1 for all of him.</summary>
        public void Start(float much)
        {
            since = 0;
            this.much = much;
        }

        public void Frame(float dt) => since += dt;

        /// <summary>head: how high the middle of his head is, in metres.</summary>
        public void On(Person f, float head, Color colour)
        {
            double k = since / Takes;
            if (k >= 1)
                return;
            int light = GateRoom.Hex(Color.Lerp(colour, Color.white, 0.45f));
            double left = 1 - k,
                up = 1 - left * left;
            f.Tint = light;
            f.Tinted = Math.Min(0.85, much * 1.1) * left * left * left;
            double high = up * (head + 0.35),
                wide = 0.85 + 0.35 * left;
            pen.Put(Parts.Ring, 0, high, 0, wide, wide, 1, -Math.PI / 2, 0, 0, light, much * left * 0.9);
            pen.Put(Parts.Ring, 0, 0.04, 0, 0.8 + up * 2, 0.8 + up * 2, 1, -Math.PI / 2, 0, 0, light, much * left * left * 0.5);
            int sparks = (int)(26 * much);
            for (int n = 0; n < sparks; n++)
            {
                double a = n * 2.4 + GateRoom.Drift(n, 2.7),
                    far = 0.42 + 0.34 * GateRoom.Drift(n, 4.1) + up * 0.25,
                    size = (0.05 + 0.08 * GateRoom.Drift(n, 8.3)) * left * 2;
                pen.Put(
                    Parts.Puff,
                    Math.Cos(a) * far,
                    Maths.Lerp(GateRoom.Drift(n, 6.1) * 0.5, high + 0.5 * GateRoom.Drift(n, 3.3), up),
                    Math.Sin(a) * far,
                    size,
                    size,
                    1,
                    0,
                    0,
                    0,
                    light,
                    1
                );
            }
        }
    }
}
