using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Somebody put together from the wardrobe: one body in one mesh, made for how he is built and dyed the way he wants it. The wardrobe's meshes never
    /// change. A colour or a face is put right in the mesh that is there, and for anything else there has to be another Suit.
    /// </summary>
    sealed class Suit : IDisposable
    {
        readonly List<Garment> worn = new List<Garment>();
        readonly Mesh mesh;
        readonly Vector3[] points,
            normals;
        readonly Vector2[] spots;
        readonly Color32[] first;
        readonly Vector4[] second;
        readonly float bust,
            her,
            him;
        Looks looks;
        bool lit; // the normals are there. Only what an outfit is cut for bends them, and that takes another Suit

        /// <summary>To make copies of. It stands where it was made and is not to be seen.</summary>
        public readonly GameObject Model;

        /// <summary>The pictures it needs, in Textures: a part of the mesh each. Its last part is all of it once more, for the shadow.</summary>
        public readonly string[] Pictures;

        /// <summary>How thick his thighs are, next to the one body everything was made for.</summary>
        public readonly float Thighs;

        /// <summary>The middle of his head, as the model stands there.</summary>
        public readonly Vector3 Head;
        readonly Vector3 ahead;

        public Suit(Looks looks, Rack rack, Transform parent)
        {
            foreach (var pattern in Patterns.Of(looks))
                worn.Add(rack[pattern]);
            var outfit = worn[worn.Count - 1];
            Pictures = new[] { "Wardrobe/Heads", "Wardrobe/" + outfit.Pattern.File };
            var physique = new Physique(looks);
            bust = (float)physique.Bust;
            her = (float)physique.Feminine;
            him = (float)physique.Masculine;
            Thighs = (float)(physique.Of("thigh").Across * physique.Tall);

            Model = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Models/Wardrobe/" + outfit.Pattern.File), parent);
            Model.name = "Suit";
            Model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var skin = Model.GetComponentInChildren<SkinnedMeshRenderer>();
            var named = new Dictionary<string, Transform>();
            foreach (var t in Model.GetComponentsInChildren<Transform>())
                named[t.name] = t;
            var bones = new List<Transform>();
            var binds = new List<Matrix4x4>();
            var places = worn.ConvertAll(g => Bones(g, named, bones, binds));

            var stature = new Stature(new Dictionary<string, Transform>(named), physique);
            Head = stature["head"].MultiplyPoint3x4(named["head"].position + Vector3.up * 0.11f);
            ahead = stature.Ahead;
            var made = bones.ConvertAll(b => b.localToWorldMatrix);
            var moves = bones.ConvertAll(b => stature[b.name]);
            var stand = new Dictionary<Transform, Vector3>();
            foreach (var t in named.Values)
                if (IsBone(t, bones))
                    stand[t] = stature[t.name].MultiplyPoint3x4(t.position);
            foreach (var t in Model.GetComponentsInChildren<Transform>()) // those above come first
                if (stand.TryGetValue(t, out var at))
                    t.position = at;
            for (int i = 0; i < bones.Count; i++)
                binds[i] = bones[i].worldToLocalMatrix * moves[i] * made[i] * binds[i];

            int many = 0;
            foreach (var g in worn)
                many += g.Points.Length;
            points = new Vector3[many];
            normals = new Vector3[many];
            spots = new Vector2[many];
            first = new Color32[many];
            second = new Vector4[many];
            var on = new BoneWeight[many];
            List<int> head = new List<int>(),
                body = new List<int>(),
                all = new List<int>();
            int start = 0;
            for (int n = 0; n < worn.Count; n++)
            {
                var g = worn[n];
                for (int i = 0; i < g.On.Length; i++)
                {
                    var w = g.On[i];
                    w.boneIndex0 = places[n][w.boneIndex0];
                    w.boneIndex1 = places[n][w.boneIndex1];
                    w.boneIndex2 = places[n][w.boneIndex2];
                    w.boneIndex3 = places[n][w.boneIndex3];
                    on[start + i] = w;
                }
                foreach (int c in g.Corners)
                {
                    (g == outfit ? body : head).Add(start + c);
                    all.Add(start + c);
                }
                start += g.Points.Length;
            }
            mesh = new Mesh { name = "Suit" };
            mesh.MarkDynamic();
            this.looks = looks.Copy();
            Shape();
            Colour();
            mesh.boneWeights = on;
            mesh.bindposes = binds.ToArray();
            mesh.subMeshCount = 3;
            mesh.SetTriangles(head, 0);
            mesh.SetTriangles(body, 1);
            mesh.SetTriangles(all, 2);
            mesh.RecalculateBounds();
            skin.sharedMesh = mesh;
            skin.bones = bones.ToArray();
            skin.updateWhenOffscreen = true; // the mesh says nothing about where he is once his bones have him
            Measure(named, bones, binds, on);
            Model.SetActive(false);
        }

        static bool IsBone(Transform t, List<Transform> bones) =>
            bones.Contains(t) || t.name.StartsWith("grip") || t.name.StartsWith("hilt") || t.name.StartsWith("tip");

        // Where the bones of this garment are among those of the whole suit. What only it hangs on, like a cape's, is hung on the skeleton
        static int[] Bones(Garment g, Dictionary<string, Transform> named, List<Transform> bones, List<Matrix4x4> binds)
        {
            var theirs = g.Worn.bones;
            foreach (var b in theirs)
                Hang(b, named);
            var places = new int[theirs.Length];
            for (int i = 0; i < theirs.Length; i++)
            {
                places[i] = bones.IndexOf(named[theirs[i].name]);
                if (places[i] >= 0)
                    continue;
                places[i] = bones.Count;
                bones.Add(named[theirs[i].name]);
                binds.Add(g.Binds[i]);
            }
            return places;
        }

        static void Hang(Transform bone, Dictionary<string, Transform> named)
        {
            if (named.ContainsKey(bone.name))
                return;
            Hang(bone.parent, named);
            var t = new GameObject(bone.name).transform;
            t.SetParent(named[bone.parent.name], false);
            t.SetLocalPositionAndRotation(bone.localPosition, bone.localRotation);
            t.localScale = bone.localScale;
            named[bone.name] = t;
        }

        void Measure(Dictionary<string, Transform> named, List<Transform> bones, List<Matrix4x4> binds, BoneWeight[] on)
        {
            var now = new Matrix4x4[bones.Count];
            for (int i = 0; i < now.Length; i++)
                now[i] = bones[i].localToWorldMatrix * binds[i];
            var trunk = new HashSet<int>();
            foreach (string b in Tape.Trunk)
                trunk.Add(bones.IndexOf(named[b]));
            var middle = new List<Vector3>();
            for (int i = 0; i < points.Length; i++)
                if (trunk.Contains(on[i].boneIndex0))
                    middle.Add(now[on[i].boneIndex0].MultiplyPoint3x4(points[i]));
            Tape.Measure(named, middle);
        }

        /// <summary>Makes him look like this, as far as that goes in the mesh that is there. If it does not, nothing changes and it says so.</summary>
        public bool Alter(Looks to)
        {
            var patterns = Patterns.Of(to);
            if (patterns.Count != worn.Count || !Physique.Same(looks, to))
                return false;
            for (int i = 0; i < worn.Count; i++)
                if (worn[i].Pattern.ToString() != patterns[i].ToString())
                    return false;
            looks = to.Copy();
            Shape();
            Colour();
            return true;
        }

        // How far a shape of the face goes. Most are called like the slide they belong to
        float Far(string shape)
        {
            float mood = looks[Slides.Mood] / (float)Slide.Most;
            switch (shape)
            {
                case "Chest":
                    return bust;
                case "Her":
                    return her;
                case "Him":
                    return him;
                case "Cropped":
                    return looks[Wardrobe.Fringe].None && (looks[Wardrobe.Back].None || looks[Wardrobe.Back].Id == "BackCrop") ? 1 : 0;
                case "Hood":
                    return looks[Wardrobe.Outfit].Id == "Hoodie" ? 1 : 0;
                case "Long":
                    return looks[Wardrobe.Ears].Id == shape ? 1 : 0;
                case "BrowThick": // thin is not nothing
                    return Mathf.Max(0.6f * looks[Slides.BrowThick], looks[Slides.BrowThick]) / Slide.Most;
                case "Smile":
                    return Mathf.Max(0, mood);
                case "Stern":
                    return Mathf.Max(0, -mood);
            }
            foreach (var slide in Slides.All)
                if (slide.Id == shape)
                    return looks[slide] / (float)Slide.Most;
            return 0;
        }

        void Shape()
        {
            int start = 0,
                eyes = 0;
            for (int i = 0; i < Wardrobe.Eyes.Choices.Count; i++)
                if (Wardrobe.Eyes.Choices[i] == looks[Wardrobe.Eyes])
                    eyes = i;
            foreach (var g in worn)
            {
                g.Points.CopyTo(points, start);
                if (!lit)
                    g.Normals.CopyTo(normals, start);
                bool bent = false;
                foreach (var shape in g.Shapes)
                {
                    float far = Far(shape.Key);
                    if (far != 0)
                    {
                        bent |= shape.Key == "Chest" || shape.Key == "Her" || shape.Key == "Him";
                        for (int i = 0; i < shape.Value.Length; i++)
                            points[start + i] += shape.Value[i] * far;
                    }
                }
                if (!lit && bent && g.Smooth != null)
                {
                    var now = new Vector3[g.Welded];
                    Garment.AreaNormals(points, g.Corners, g.Weld, now, start);
                    for (int i = 0; i < g.Points.Length; i++)
                    {
                        int w = g.Weld[i];
                        if (g.Smooth[w] != Vector3.zero && now[w] != Vector3.zero)
                            normals[start + i] = (Quaternion.FromToRotation(g.Smooth[w], now[w]) * g.Normals[i]).normalized;
                    }
                }
                for (int i = 0; i < g.Spots.Length; i++)
                    spots[start + i] = new Vector2(g.Spots[i].x, g.Spots[i].y + g.Step[i] * eyes);
                start += g.Points.Length;
            }
            mesh.vertices = points;
            if (!lit)
                mesh.normals = normals;
            lit = true;
            mesh.uv = spots;
        }

        void Colour()
        {
            var dyes = new Color[16];
            for (int i = 0; i < dyes.Length; i++)
                dyes[i] = i < Dyes.All.Count ? ToUnity.Color(looks[Dyes.All[i]]) : Color.white;
            int start = 0;
            foreach (var g in worn)
            {
                for (int i = 0; i < g.Dye.Length; i++)
                {
                    var c = dyes[g.Dye[i]] * g.Much[i];
                    c.a = g.Grey[i] ? 0 : 1;
                    first[start + i] = c;
                    second[start + i] = dyes[g.Second[i]];
                    second[start + i].w = g.Gone[i];
                }
                start += g.Dye.Length;
            }
            mesh.colors32 = first;
            mesh.SetUVs(1, second);
        }

        /// <summary>Turns the model so that a camera that looks along +Z sees him from the front, or from so many degrees to the side. The light falls on what it sees.</summary>
        public Quaternion Toward(float side) =>
            Quaternion.LookRotation(Vector3.back) * Quaternion.Inverse(Quaternion.Euler(0, side, 0) * Quaternion.LookRotation(ahead));

        public void Dispose()
        {
            Human.Forget(this);
            Scrap.Throw(mesh);
            Scrap.Throw(Model);
        }
    }
}
