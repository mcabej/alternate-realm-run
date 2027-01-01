using UnityEngine;

namespace RealmRun
{
    /// <summary>What Core hands over, as Unity has it. Core's Z points at the camera and Unity's points away, so Z is flipped here.</summary>
    public static class ToUnity
    {
        public static Color Color(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        public static Color Color(Tint t) => new Color(t.R, t.G, t.B, t.A);

        public static Vector3 Point(Vec v) => new Vector3((float)v.X, (float)v.Y, -(float)v.Z);

        public static Matrix4x4 Place(Mat m)
        {
            Matrix4x4 r = default;
            r.m00 = (float)m.M00;
            r.m01 = (float)m.M01;
            r.m02 = -(float)m.M02;
            r.m03 = (float)m.M03;
            r.m10 = (float)m.M10;
            r.m11 = (float)m.M11;
            r.m12 = -(float)m.M12;
            r.m13 = (float)m.M13;
            r.m20 = -(float)m.M20;
            r.m21 = -(float)m.M21;
            r.m22 = (float)m.M22;
            r.m23 = -(float)m.M23;
            r.m33 = 1;
            return r;
        }
    }
}
