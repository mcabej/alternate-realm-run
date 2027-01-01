using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealmRun
{
    /// <summary>Puts a Pen's boxes and discs on screen in a few draw calls. The Pen's Z points at the camera and Unity's points away, so Z is flipped here.</summary>
    public sealed class ShapeDrawer : IDisposable
    {
        const int Batch = 500;
        static readonly int shapeColor = Shader.PropertyToID("_ShapeColor"),
            fogColor = Shader.PropertyToID("_FogColor"),
            fogRange = Shader.PropertyToID("_FogRange");

        readonly Camera camera;
        readonly Material material;
        readonly Mesh box = MakeBox(),
            disc = MakeDisc(20);
        readonly Matrix4x4[] places = new Matrix4x4[Batch];
        readonly Vector4[] colors = new Vector4[Batch];
        readonly List<MaterialPropertyBlock> blocks = new List<MaterialPropertyBlock>();
        int used;

        public ShapeDrawer(Camera camera)
        {
            this.camera = camera;
            material = new Material(Resources.Load<Material>("Shapes"));
            material.SetVector(fogColor, ToVector(Palette.Sky));
            material.SetVector(fogRange, new Vector4((float)Look.FogStart, (float)Look.ViewDistance));
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(box);
            UnityEngine.Object.Destroy(disc);
        }

        public void Aim(Shot s)
        {
            camera.transform.SetPositionAndRotation(Flip(s.Position), Quaternion.LookRotation(-Flip(s.Back), Flip(s.Up)));
            camera.fieldOfView = (float)s.Fov;
        }

        public void Draw(Pen pen)
        {
            used = 0;
            Draw(box, pen.Boxes);
            Draw(disc, pen.Discs);
        }

        void Draw(Mesh mesh, List<Shape> shapes)
        {
            for (int next = 0; next < shapes.Count; )
            {
                int n = 0;
                // the plain ones only stand in for models
                for (; next < shapes.Count && n < Batch; next++)
                {
                    var s = shapes[next];
                    if (s.Plain)
                        continue;
                    places[n] = Flip(s.Place);
                    colors[n++] = ToVector(s.Color);
                }
                if (n == 0)
                    break;
                if (used == blocks.Count)
                    blocks.Add(new MaterialPropertyBlock());
                var block = blocks[used++];
                block.SetVectorArray(shapeColor, colors);
                var how = new RenderParams(material)
                {
                    camera = camera,
                    matProps = block,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    worldBounds = new Bounds(camera.transform.position, Vector3.one * 400),
                };
                Graphics.RenderMeshInstanced(how, mesh, 0, places, n);
            }
        }

        public static Color ToColor(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        static Vector4 ToVector(int hex)
        {
            var c = ToColor(hex);
            return new Vector4(c.r, c.g, c.b, 1);
        }

        static Vector3 Flip(Vec v) => new Vector3((float)v.X, (float)v.Y, -(float)v.Z);

        public static Matrix4x4 Flip(Mat m)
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

        // ---------- The two meshes, each one metre across ----------
        sealed class Builder
        {
            readonly List<Vector3> points = new List<Vector3>(),
                normals = new List<Vector3>();
            readonly List<int> triangles = new List<int>();

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc)
            {
                // keep the outside facing out
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb + nc) < 0)
                {
                    (b, c) = (c, b);
                    (nb, nc) = (nc, nb);
                }
                int n = points.Count;
                points.Add(a);
                points.Add(b);
                points.Add(c);
                normals.Add(na);
                normals.Add(nb);
                normals.Add(nc);
                triangles.Add(n);
                triangles.Add(n + 1);
                triangles.Add(n + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
            {
                Triangle(a, b, c, n, n, n);
                Triangle(a, c, d, n, n, n);
            }

            public Mesh Done(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(points);
                m.SetNormals(normals);
                m.SetTriangles(triangles, 0);
                m.RecalculateBounds();
                m.UploadMeshData(true);
                return m;
            }
        }

        static Mesh MakeBox()
        {
            var b = new Builder();
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                var u = new Vector3(n.y, n.z, n.x);
                var v = Vector3.Cross(n, u);
                b.Quad((n - u - v) / 2, (n + u - v) / 2, (n + u + v) / 2, (n - u + v) / 2, n);
            }
            return b.Done("Box");
        }

        static Mesh MakeDisc(int sides) // round when seen along Z
        {
            var b = new Builder();
            Vector3 half = Vector3.forward / 2;
            for (int i = 0; i < sides; i++)
            {
                float p = i * 2 * Mathf.PI / sides,
                    q = (i + 1) * 2 * Mathf.PI / sides;
                Vector3 a = new Vector3(Mathf.Sin(p), Mathf.Cos(p)),
                    c = new Vector3(Mathf.Sin(q), Mathf.Cos(q));
                b.Triangle(a / 2 - half, a / 2 + half, c / 2 + half, a, a, c);
                b.Triangle(a / 2 - half, c / 2 + half, c / 2 - half, a, c, c);
                b.Triangle(half, a / 2 + half, c / 2 + half, Vector3.forward, Vector3.forward, Vector3.forward);
                b.Triangle(-half, a / 2 - half, c / 2 - half, Vector3.back, Vector3.back, Vector3.back);
            }
            return b.Done("Disc");
        }
    }
}
