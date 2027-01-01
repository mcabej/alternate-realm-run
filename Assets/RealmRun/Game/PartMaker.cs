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
            gem;

        /// <summary>A flat square that looks back at you.</summary>
        public readonly Mesh Card;

        public PartMaker()
        {
            cube = Keep(PlainMeshes.Cube());
            Card = Keep(PlainMeshes.Card());
            gem = Keep(PlainMeshes.Gem());
        }

        public Pile Make(Part part) =>
            part switch
            {
                Model m => Make(m),
                Block b => new Pile { Mesh = cube, Material = Cover(b) },
                LightCard c => new Pile
                {
                    Mesh = Card,
                    Material = Light((int)c.Kind, 3000 + c.Order),
                    Light = true,
                    Turns = c.FacesYou,
                },
                Gem _ => new Pile { Mesh = gem, Material = Surface(Finish.Spark, null) },
                _ => throw new NotSupportedException($"Nobody knows how to make a {part.GetType().Name}"),
            };

        Pile Make(Model m)
        {
            if (!FileOf(m.File).TryGetValue(m.Name, out var found))
            {
                Debug.LogError($"There is no {m.Name} in Models/{m.File}, so it is not drawn");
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
            var all = Resources.Load<GameObject>("Models/" + name);
            if (all != null)
                foreach (var mesh in all.GetComponentsInChildren<MeshFilter>(true))
                    file[mesh.name] = mesh;
            return file;
        }

        Material Surface(Finish finish, string picture)
        {
            if (!surfaces.TryGetValue((finish, picture), out var m))
                surfaces[(finish, picture)] = m = Dressed(finish, picture);
            return m;
        }

        Material Cover(Block b)
        {
            var m = Dressed(Finish.Flat, b.Picture);
            m.SetFloat("_World", b.Across);
            return m;
        }

        Material Dressed(Finish finish, string picture)
        {
            var m = Copy("Figure");
            if (picture != null)
            {
                m.mainTexture = Resources.Load<Texture2D>("Textures/" + picture);
                if (m.mainTexture == null)
                    Debug.LogError($"There is no picture called {picture} in Textures");
            }
            m.SetFloat("_Alpha", (float)finish.Alpha);
            m.SetFloat("_Rim", finish.Rim);
            m.SetFloat("_Fire", finish.Fire);
            m.SetFloat("_Lift", finish.Lift);
            m.SetFloat("_Beacon", finish.Beacon);
            m.SetColor("_Shade", ToUnity.Color(finish.Shade));
            m.SetColor("_Edge", ToUnity.Color(finish.Edge));
            return m;
        }

        /// <summary>One of the pictures in Light.shader.</summary>
        public Material Light(int kind, int queue)
        {
            var m = Copy("Light");
            m.SetFloat("_Kind", kind);
            m.renderQueue = queue;
            return m;
        }

        // Of a saved material, or a build leaves out the shader for many at once
        Material Copy(string look)
        {
            var m = Keep(new Material(Resources.Load<Material>(look)) { enableInstancing = true });
            Air(m);
            return m;
        }

        /// <summary>What a weapon leaves on the floor.</summary>
        public Material Shadow()
        {
            var m = Keep(new Material(Resources.Load<Material>("Shadow")) { enableInstancing = true });
            m.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance));
            return m;
        }

        /// <summary>Tells a material about the mist and the torches.</summary>
        internal static void Air(Material m)
        {
            m.SetVector("_FogColor", ToUnity.Color(Palette.Mist));
            m.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance));
            m.SetVector("_Torch", new Vector4((float)Edges.Room - 0.5f, 3.9f, 10));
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
