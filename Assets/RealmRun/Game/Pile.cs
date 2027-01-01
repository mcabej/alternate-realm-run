using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>One mesh in one material, and every spot it is drawn in this frame.</summary>
    sealed class Pile
    {
        public Mesh Mesh;
        public Material Material;
        public Matrix4x4 Fix = Matrix4x4.identity;
        public bool Turns,
            Light,
            Shades;
        public readonly List<Matrix4x4> Places = new List<Matrix4x4>();
        public readonly List<Vector4> Tints = new List<Vector4>(),
            Overs = new List<Vector4>(),
            Mores = new List<Vector4>();

        public void Add(Matrix4x4 place, Vector4 color, Vector4 how)
        {
            Places.Add(place);
            Tints.Add(color);
            Overs.Add(default);
            Mores.Add(how);
        }

        /// <summary>How far it goes down its own -Z from its origin.</summary>
        public float Reach()
        {
            if (Mesh == null)
                return 1;
            var b = Mesh.bounds;
            float far = 0;
            for (int i = 0; i < 8; i++)
                far = Mathf.Max(
                    far,
                    -Fix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))).z
                );
            return far;
        }

        public void Clear()
        {
            Places.Clear();
            Tints.Clear();
            Overs.Clear();
            Mores.Clear();
        }
    }
}
