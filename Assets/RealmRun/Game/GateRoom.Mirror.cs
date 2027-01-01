using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>The gate room while you choose how you look: the camera comes to him, his weapon goes up out of the way, and he can be turned round.</summary>
    public sealed partial class GateRoom
    {
        const float Shines = 0.85f; // seconds the light takes to run up him

        /// <summary>From the floor to the middle of his head, in metres.</summary>
        public float HeadHeight = 1.6f;

        /// <summary>He stands in front of the mirror.</summary>
        public bool Mirrored;

        public readonly Turntable Turning = new Turntable();
        readonly MirrorCamera mirror = new MirrorCamera();
        bool wasMirrored;
        float shone = 9,
            shine;

        /// <summary>The part of the screen nothing flat is in, from the bottom to the top of it, 0 to 1.</summary>
        public Vector2 Free
        {
            set => mirror.Free = value;
        }

        /// <summary>The camera glides to this, and he turns so many degrees to show it.</summary>
        public void Present(MirrorView at, float turn)
        {
            mirror.Look(at);
            Turning.Face(turn);
        }

        /// <summary>So many times as large as now, as far as it goes.</summary>
        public void Closer(float times) => mirror.Closer(times);

        /// <summary>He is different. 1: all of him.</summary>
        public void Flash(float much)
        {
            shone = 0;
            shine = much;
            if (much > 0.9f)
                flare = Math.Min(flare, 0.45);
        }

        void Reflect(float dt)
        {
            if (Mirrored && !wasMirrored)
                Turning.Reset();
            if (!Mirrored && wasMirrored)
            {
                Turning.Face(0);
                landed = -Falls - 0.45; // and his weapon comes down again
            }
            wasMirrored = Mirrored;
            mirror.Move(Mirrored, HeadHeight, dt);
            Turning.Frame(dt);
            shone += dt;
        }

        // How far he is turned, in the hall's own space
        double Facing => Maths.Lerp(Math.PI + Turned, Math.PI, mirror.Here) + Turning.Angle * Math.PI / 180;

        // How high his weapon is pulled up, out of sight
        double Lifted => Mirrored ? mirror.Here * mirror.Here * Top : 0;
        bool Armed => !Mirrored || mirror.Here < 0.9f;

        // A ring of light runs up him from the sign on the floor, and what it has passed is new
        void Shine(Person f)
        {
            double k = shone / Shines;
            if (k >= 1)
                return;
            int light = Hex(Color.Lerp(Light, Color.white, 0.45f));
            double left = 1 - k,
                up = 1 - left * left;
            f.Tint = light;
            f.Tinted = Math.Min(0.85, shine * 1.1) * left * left * left;
            double high = up * (HeadHeight + 0.35),
                wide = 0.85 + 0.35 * left;
            Pen.Put(Parts.Ring, 0, high, 0, wide, wide, 1, -Math.PI / 2, 0, 0, light, shine * left * 0.9);
            Pen.Put(Parts.Ring, 0, 0.04, 0, 0.8 + up * 2, 0.8 + up * 2, 1, -Math.PI / 2, 0, 0, light, shine * left * left * 0.5);
            int sparks = (int)(26 * shine);
            for (int n = 0; n < sparks; n++)
            {
                double a = n * 2.4 + Drift(n, 2.7),
                    far = 0.42 + 0.34 * Drift(n, 4.1) + up * 0.25,
                    size = (0.05 + 0.08 * Drift(n, 8.3)) * left * 2;
                Pen.Put(
                    Parts.Puff,
                    Math.Cos(a) * far,
                    Maths.Lerp(Drift(n, 6.1) * 0.5, high + 0.5 * Drift(n, 3.3), up),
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
