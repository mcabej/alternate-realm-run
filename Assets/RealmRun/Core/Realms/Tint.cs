using System;

namespace RealmRun
{
    /// <summary>A colour of light. 1 is as bright as the screen gets, and light may be brighter than that.</summary>
    public readonly struct Tint
    {
        public readonly float R,
            G,
            B,
            A;

        public Tint(float r, float g, float b, float a = 1)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        /// <summary>The same colour, as bright as the screen gets.</summary>
        public Tint Full
        {
            get
            {
                float most = Math.Max(R, Math.Max(G, B));
                return most > 0 ? new Tint(R / most, G / most, B / most, A) : this;
            }
        }

        /// <summary>The nearest colour a surface can have: 0xRRGGBB. What is brighter than the screen gets is cut off.</summary>
        public int Hex => Byte(R) << 16 | Byte(G) << 8 | Byte(B);

        static int Byte(float v) => (int)Math.Round(Maths.Clamp(v, 0, 1) * 255);
    }
}
