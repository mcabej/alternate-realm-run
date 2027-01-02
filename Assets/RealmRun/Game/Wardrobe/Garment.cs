using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>One mesh of the wardrobe as it was made: for the one body they are all made for, and without a colour. What the numbers in it mean is in Art/Cast/pieces.py (stamp).</summary>
    sealed class Garment
    {
        public readonly Pattern Pattern;
        public readonly SkinnedMeshRenderer Worn;
        public readonly Vector3[] Points,
            Normals;
        public readonly Vector2[] Spots;
        public readonly BoneWeight[] On;
        public readonly int[] Corners;
        public readonly Matrix4x4[] Binds;

        /// <summary>How far each point goes when a slide is all the way at its end, by the name of that slide.</summary>
        public readonly Dictionary<string, Vector3[]> Shapes = new Dictionary<string, Vector3[]>();

        /// <summary>Smooth normals of the base body shape, welded across UV seams so deformed normals follow cloth shapes without seams.</summary>
        public readonly int[] Weld;
        public readonly Vector3[] Smooth;
        public readonly int Welded;

        /// <summary>For each point its place in <see cref="Dyes.All"/>, and that of the dye it goes to.</summary>
        public readonly byte[] Dye,
            Second;

        /// <summary>How far each point has gone to the second one, and how much of the first it takes.</summary>
        public readonly float[] Gone,
            Much;

        /// <summary>The picture is light and dark only, and the dye is its middle.</summary>
        public readonly bool[] Grey;

        /// <summary>How far down its picture the next kind of eye is.</summary>
        public readonly float[] Step;

        public Garment(Pattern pattern)
        {
            Pattern = pattern;
            foreach (
                var skin in Resources.Load<GameObject>("Models/Wardrobe/" + pattern.File).GetComponentsInChildren<SkinnedMeshRenderer>(true)
            )
                if (skin.name == pattern.Mesh)
                    Worn = skin;
            var mesh = Worn.sharedMesh;
            Points = mesh.vertices;
            Normals = mesh.normals;
            Spots = mesh.uv;
            On = mesh.boneWeights;
            Corners = mesh.triangles;
            Binds = mesh.bindposes;
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                var far = new Vector3[Points.Length];
                mesh.GetBlendShapeFrameVertices(i, 0, far, null, null);
                string name = mesh.GetBlendShapeName(i);
                Shapes[name.Substring(name.LastIndexOf('.') + 1)] = far;
            }
            if (Shapes.ContainsKey("Chest") || Shapes.ContainsKey("Her") || Shapes.ContainsKey("Him"))
            {
                var map = new Dictionary<(int, int, int), int>(Points.Length);
                Weld = new int[Points.Length];
                for (int i = 0; i < Points.Length; i++)
                {
                    var p = Points[i];
                    var key = (Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.y * 10000f), Mathf.RoundToInt(p.z * 10000f));
                    if (!map.TryGetValue(key, out int id))
                        map[key] = id = map.Count;
                    Weld[i] = id;
                }
                Welded = map.Count;
                Smooth = new Vector3[Welded];
                AreaNormals(Points, Corners, Weld, Smooth);
            }
            int many = Points.Length;
            Dye = new byte[many];
            Second = new byte[many];
            Gone = new float[many];
            Much = new float[many];
            Grey = new bool[many];
            Step = new float[many];
            var said = mesh.colors32;
            var more = mesh.uv2;
            for (int i = 0; i < many; i++)
            {
                int first = Mathf.RoundToInt(said[i].r / 8f);
                Dye[i] = (byte)(first & 15);
                Grey[i] = first > 15;
                Much[i] = said[i].g / 127.5f;
                Second[i] = (byte)Mathf.RoundToInt(said[i].b / 16f);
                Gone[i] = more[i].x;
                Step[i] = more[i].y;
            }
        }

        public static void AreaNormals(Vector3[] verts, int[] tris, int[] weld, Vector3[] into, int offset = 0)
        {
            Array.Clear(into, 0, into.Length);
            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = tris[t],
                    b = tris[t + 1],
                    c = tris[t + 2];
                var n = Vector3.Cross(verts[offset + b] - verts[offset + a], verts[offset + c] - verts[offset + a]);
                into[weld[a]] += n;
                into[weld[b]] += n;
                into[weld[c]] += n;
            }
            for (int i = 0; i < into.Length; i++)
            {
                float sq = into[i].sqrMagnitude;
                into[i] = sq > 1e-12f ? into[i] / Mathf.Sqrt(sq) : Vector3.zero;
            }
        }
    }
}
