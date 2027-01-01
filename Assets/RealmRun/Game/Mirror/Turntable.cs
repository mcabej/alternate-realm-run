using UnityEngine;

namespace RealmRun
{
    /// <summary>How far he is turned round in the mirror. A finger turns him, he goes on a little by himself, and after a while he comes back.</summary>
    public sealed class Turntable
    {
        const float Patience = 3.2f, // seconds until he comes back
            Most = 900, // degrees a second
            Drag = 3.4f,
            Back = 0.34f;
        float rest,
            pushed,
            pace,
            still;
        bool held;

        /// <summary>In degrees from facing you, to the right of the screen.</summary>
        public float Angle { get; private set; }

        public void Hold()
        {
            held = true;
            pace = pushed = 0;
        }

        public void Push(float degrees) => pushed += degrees;

        public void LetGo()
        {
            held = false;
            still = 0;
        }

        /// <summary>He turns to this by himself, now and whenever nobody has touched him for a while.</summary>
        public void Face(float angle)
        {
            rest = angle;
            still = Patience;
        }

        /// <summary>As he stands when you come in.</summary>
        public void Reset()
        {
            Angle = rest = pushed = pace = 0;
            still = Patience;
            held = false;
        }

        public void Frame(float dt)
        {
            if (dt <= 0)
                return;
            if (held)
            {
                Angle += pushed;
                pace = Mathf.Lerp(pace, Mathf.Clamp(pushed / dt, -Most, Most), 1 - Mathf.Exp(-dt * 24));
                pushed = 0;
                return;
            }
            pushed = 0;
            still += dt;
            if (still > Patience)
            {
                float to = Angle + Mathf.DeltaAngle(Angle, rest); // the shorter way round
                Angle = Mathf.SmoothDamp(Angle, to, ref pace, Back, Most, dt);
                return;
            }
            Angle += pace * dt;
            pace *= Mathf.Exp(-dt * Drag);
        }
    }
}
