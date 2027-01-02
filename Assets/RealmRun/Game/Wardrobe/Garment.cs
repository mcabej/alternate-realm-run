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
    }
}
