using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Gets the mesh and the material of a Part, ready to be drawn. What it made goes when it does.</summary>
    sealed class PartMaker : IDisposable
    {
        static readonly Matrix4x4 about = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)); // Unity turns models round as it reads them

        readonly Dictionary<string, Dictionary<string, MeshFilter>> files = new Dictionary<string, Dictionary<string, MeshFilter>>();
        readonly Dictionary<(Finish, string), Material> surfaces = new Dictionary<(Finish, string), Material>();
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();
        readonly Mesh cube,
            gem,
            lump;

        /// <summary>A flat square that looks back at you.</summary>
        public readonly Mesh Card;

        public PartMaker()
        {
            cube = Keep(PlainMeshes.Cube());
            Card = Keep(PlainMeshes.Card());
            gem = Keep(PlainMeshes.Gem());
            lump = Keep(PlainMeshes.Lump());
        }

        public Pile Make(Part part) =>
            part switch
            {
                Model m => Make(m),
                Block b => new Pile { Mesh = cube, Material = Cover(b) },
                LightCard c => new Pile
                {
                    Mesh = Card,
                    Material = Keep(Materials.Light((int)c.Kind, 3000 + c.Order)),
                    Light = true,
                    Turns = c.FacesYou,
                },
                Gem _ => new Pile { Mesh = gem, Material = Surface(Finish.Spark, null) },
                Rubble _ => new Pile { Mesh = lump, Material = Surface(Finish.Loose, null) },
                _ => throw new NotSupportedException($"Nobody knows how to make a {part.GetType().Name}"),
            };

        Pile Make(Model m)
        {
            if (!FileOf(m.File).TryGetValue(m.Name, out var found))
            {
                Debug.LogError($"There is no {m.Name} in Models/Parts/{m.File}, so it is not drawn");
                return new Pile();
            }
            return new Pile
            {
                Mesh = found.sharedMesh,
                Material = Surface(m.Finish, m.Picture),
                Fix = about * found.transform.localToWorldMatrix,
                Shades = m is HeldModel,
            };
        }

        Dictionary<string, MeshFilter> FileOf(string name)
        {
            if (files.TryGetValue(name, out var file))
                return file;
            files[name] = file = new Dictionary<string, MeshFilter>();
            var all = Resources.Load<GameObject>("Models/Parts/" + name);
            if (all != null)
                foreach (var mesh in all.GetComponentsInChildren<MeshFilter>(true))
                    file[mesh.name] = mesh;
            return file;
        }

        Material Surface(Finish finish, string picture)
        {
            if (!surfaces.TryGetValue((finish, picture), out var m))
                surfaces[(finish, picture)] = m = Keep(Materials.Of(finish, picture));
            return m;
        }

        Material Cover(Block b)
        {
            var m = Keep(Materials.Of(Finish.Flat, b.Picture));
            m.SetFloat("_World", b.Across);
            return m;
        }

        public T Keep<T>(T thing)
            where T : UnityEngine.Object
        {
            made.Add(thing);
            return thing;
        }

        public void Dispose()
        {
            foreach (var m in made)
                UnityEngine.Object.Destroy(m);
        }
    }
}
