using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealmRun
{
    /// <summary>
    /// Draws every model in a Pen in a few calls: the hall, the traps, the weapons and everything made of light. The models live in
    /// Resources/Models/Parts, one mesh for each name in <see cref="Part"/>.
    /// </summary>
    public sealed class ModelDrawer : IDisposable
    {
        const int Batch = 250;
        static readonly int tint = Shader.PropertyToID("_Tint"), over = Shader.PropertyToID("_Over"), more = Shader.PropertyToID("_More"), floorAt = Shader.PropertyToID("_Floor");

        sealed class Pile { public Mesh Mesh; public Material Material; public Matrix4x4 Fix = Matrix4x4.identity; public bool Turns, Light; public readonly List<Matrix4x4> Places = new List<Matrix4x4>(); public readonly List<Vector4> Tints = new List<Vector4>(), Overs = new List<Vector4>(), Mores = new List<Vector4>(); }

        readonly Camera camera; readonly Material sky, streak, shadow; readonly Dictionary<Part, float> lengths = new Dictionary<Part, float>(); readonly MaterialPropertyBlock paint = new MaterialPropertyBlock(); readonly Mesh card; readonly Dictionary<Part, Pile> piles = new Dictionary<Part, Pile>(); readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();
        readonly Matrix4x4[] places = new Matrix4x4[Batch]; readonly Vector4[] tints = new Vector4[Batch], overs = new Vector4[Batch], mores = new Vector4[Batch]; readonly float[] floors = new float[Batch]; readonly List<MaterialPropertyBlock> blocks = new List<MaterialPropertyBlock>(); int used;

        public ModelDrawer(Camera camera)
        {
            this.camera = camera; var about = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)); // Unity turns models round as it reads them
            var stone = Make("Figure", "Parts"); stone.SetFloat("_Alpha", 1); stone.SetFloat("_Rim", 0.35f); Dusk(stone); var brick = Make("Figure", "Brick"); brick.SetFloat("_Alpha", 2); brick.SetFloat("_Rim", 0); Dusk(brick); var trim = Make("Figure", "Deck"); trim.SetFloat("_Alpha", 2); trim.SetFloat("_Rim", 0.2f); Dusk(trim); var steel = Make("Figure", "Parts"); steel.SetFloat("_Alpha", 1); steel.SetFloat("_Rim", 1); var charged = Make("Figure", "Parts"); charged.SetFloat("_Alpha", 1); charged.SetColor("_Shade", new Color(0.8f, 1.7f, 2.3f));
            var parts = Resources.Load<GameObject>("Models/Parts");
            if (parts != null) foreach (var f in parts.GetComponentsInChildren<MeshFilter>(true))
                if (Enum.TryParse(f.name, out Part part)) { bool held = part <= Part.Chain; piles[part] = new Pile { Mesh = f.sharedMesh, Material = part == Part.Wall ? brick : part == Part.Cornice || part == Part.Skirting || part == Part.Lip ? trim : part == Part.Hook || part == Part.Chain ? charged : held ? steel : stone, Fix = about * f.transform.localToWorldMatrix }; }

            var cube = MakeCube(); foreach (var (part, picture, size) in new[] { (Part.Ground, "Floor", 4f), (Part.Dressed, "Deck", 2.5f), (Part.Void, "Deck", 9f) }) { var m = Make("Figure", picture); m.SetFloat("_World", size); m.SetFloat("_Rim", 0); Dusk(m); piles[part] = new Pile { Mesh = cube, Material = m }; }
            var card = MakeCard(); foreach (var (part, kind) in new[] { (Part.Slash, 0), (Part.Wave, 1), (Part.Glint, 2), (Part.Burst, 3), (Part.Ring, 4), (Part.Reticle, 5), (Part.Sigil, 6), (Part.Strip, 7), (Part.Alert, 8), (Part.Bar, 9), (Part.Puff, 10), (Part.Veil, 11) })
            {
                var m = Make("Light", null); m.SetFloat("_Kind", kind); m.renderQueue = 3000 + (part == Part.Sigil ? -30 : part == Part.Reticle ? -25 : part == Part.Strip ? -20 : part == Part.Veil || part == Part.Puff ? 0 : 10);
                piles[part] = new Pile { Mesh = card, Material = m, Light = true, Turns = part == Part.Puff };
            }
            sky = Make("Light", null); sky.SetFloat("_Kind", 12); sky.renderQueue = 1000; this.card = card;
            shadow = new Material(Resources.Load<Material>("Shadow")) { enableInstancing = true }; /* a saved one, or a build leaves out the shader for many at once */ shadow.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance)); made.Add(shadow);
            streak = Make("Light", null); streak.SetFloat("_Kind", 13); streak.renderQueue = 3005;
            foreach (var pair in piles) if (pair.Key <= Part.Chain && pair.Value.Mesh != null) { var b = pair.Value.Mesh.bounds; float far = 0; for (int i = 0; i < 8; i++) far = Mathf.Max(far, -pair.Value.Fix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))).z); lengths[pair.Key] = far; } // held things point down their own -Z
            var spark = Make("Figure", null); spark.SetFloat("_Alpha", 1); spark.SetFloat("_Rim", 0); piles[Part.Gem] = new Pile { Mesh = MakeGem(), Material = spark }; // no picture, so all of it glows
        }

        Material Make(string look, string picture)
        {
            var m = new Material(Resources.Load<Material>(look)) { enableInstancing = true }; made.Add(m); if (picture != null) m.mainTexture = Resources.Load<Texture2D>("Textures/" + picture);
            Air(m); return m;
        }

        /// <summary>Tells a material about the mist and the torches.</summary>
        internal static void Air(Material m) { m.SetVector("_FogColor", ShapeDrawer.ToColor(Palette.Mist)); m.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance)); m.SetVector("_Torch", new Vector4((float)Look.Room - 0.5f, 3.9f, 10)); }
        static void Dusk(Material m) { m.SetColor("_Shade", new Color(0.60f, 0.64f, 0.84f)); m.SetFloat("_Fire", 1); }

        public void Dispose() { foreach (var m in made) UnityEngine.Object.Destroy(m); }

        /// <summary>From the fist to the point of a weapon.</summary>
        public float LengthOf(Part part) => lengths.TryGetValue(part, out var n) ? n : 1;
        internal void Keep(Mesh m) => made.Add(m);
        internal void Streak(Mesh mesh, Color color) { paint.SetVector(tint, color); paint.SetVector(more, new Vector4(1, 1, 1)); Graphics.RenderMesh(new RenderParams(streak) { camera = camera, matProps = paint, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(camera.transform.position, Vector3.one * 400) }, mesh, 0, Matrix4x4.identity); }

        /// <summary>Something held in a hand, already in Unity's space.</summary>
        public void Add(Part part, Matrix4x4 place, Color wash, float glow, float heat, float gone)
        {
            if (!piles.TryGetValue(part, out var p) || p.Mesh == null) return;
            p.Places.Add(place * p.Fix); p.Tints.Add(Vector4.one); p.Overs.Add(wash); p.Mores.Add(new Vector4(glow, heat, gone));
        }

        /// <summary>floor: where there is a level one, weapons throw a shadow on it, whether somebody holds them or not.</summary>
        public void Draw(Pen pen, float? floor = null)
        {
            foreach (var m in pen.Models)
            {
                if (!piles.TryGetValue(m.Part, out var p) || p.Mesh == null) continue;
                var at = ShapeDrawer.Flip(m.Place); Vector4 color = ShapeDrawer.ToColor(m.Color); float glow = (float)m.Glow;
                if (p.Light)
                {
                    float w = at.GetColumn(0).magnitude, h = at.GetColumn(1).magnitude; if (p.Turns) at = Matrix4x4.TRS(at.GetColumn(3), camera.transform.rotation, new Vector3(w, h, 1));
                    p.Places.Add(at); p.Tints.Add(color); p.Overs.Add(default); p.Mores.Add(new Vector4(glow, w, h));
                }
                else { p.Places.Add(at * p.Fix); p.Tints.Add(color); p.Overs.Add(default); p.Mores.Add(new Vector4(glow, 0, 0)); }
            }
            var eye = camera.transform; Graphics.RenderMesh(new RenderParams(sky) { camera = camera, worldBounds = new Bounds(eye.position, Vector3.one * 400) }, card, 0, Matrix4x4.TRS(eye.position + eye.forward * 100, eye.rotation, new Vector3(400, 400, 1)));
            used = 0; if (floor is float ground) foreach (var pair in piles) if (pair.Key <= Part.Chain) Shade(pair.Value, ground); foreach (var p in piles.Values) Send(p); Forget();
        }

        public void Forget() { foreach (var p in piles.Values) { p.Places.Clear(); p.Tints.Clear(); p.Overs.Clear(); p.Mores.Clear(); } }

        void Shade(Pile p, float floor)
        {
            for (int start = 0; start < p.Places.Count; start += Batch)
            {
                int n = Math.Min(Batch, p.Places.Count - start); p.Places.CopyTo(start, places, 0, n); for (int i = 0; i < n; i++) floors[i] = floor; if (used == blocks.Count) blocks.Add(new MaterialPropertyBlock()); var block = blocks[used++]; block.SetFloatArray(floorAt, floors);
                Graphics.RenderMeshInstanced(new RenderParams(shadow) { camera = camera, matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(camera.transform.position, Vector3.one * 400) }, p.Mesh, 0, places, n);
            }
        }

        void Send(Pile p)
        {
            for (int start = 0; start < p.Places.Count; start += Batch)
            {
                int n = Math.Min(Batch, p.Places.Count - start); p.Places.CopyTo(start, places, 0, n); p.Tints.CopyTo(start, tints, 0, n); p.Overs.CopyTo(start, overs, 0, n); p.Mores.CopyTo(start, mores, 0, n);
                if (used == blocks.Count) blocks.Add(new MaterialPropertyBlock()); var block = blocks[used++]; block.SetVectorArray(tint, tints); block.SetVectorArray(over, overs); block.SetVectorArray(more, mores);
                var how = new RenderParams(p.Material) { camera = camera, matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(camera.transform.position, Vector3.one * 400) };
                Graphics.RenderMeshInstanced(how, p.Mesh, 0, places, n);
            }
        }

        // ---------- The plain meshes: a block, a flat square and a shard ----------
        Mesh Done(string name, List<Vector3> points, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            var m = new Mesh { name = name }; m.SetVertices(points); m.SetNormals(normals); m.SetUVs(0, uvs); var white = new Color32[points.Count]; for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255); m.colors32 = white; m.SetTriangles(triangles, 0); m.RecalculateBounds(); made.Add(m); return m;
        }

        Mesh MakeCube()
        {
            var p = new List<Vector3>(); var ns = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                var u = new Vector3(n.y, n.z, n.x); var v = Vector3.Cross(n, u); int b = p.Count;
                foreach (var q in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) }) { p.Add((n + u * q.x + v * q.y) / 2); ns.Add(n); uv.Add((q + Vector2.one) / 2); }
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            return Done("Block", p, ns, uv, t);
        }

        Mesh MakeCard() => Done("Card", new List<Vector3> { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) }, new List<int> { 0, 2, 1, 0, 3, 2 });

        Mesh MakeGem()
        {
            var p = new List<Vector3>(); var ns = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); Vector3 top = Vector3.up * .9f, low = Vector3.down * .7f; var ring = new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
            for (int i = 0; i < 4; i++) foreach (var end in new[] { top, low }) { Vector3 a = ring[i] * .4f, b = ring[(i + 1) % 4] * .4f, n = Vector3.Cross(b - a, end - a).normalized; if (Vector3.Dot(n, a + b) < 0) n = -n; int k = p.Count; p.Add(a); p.Add(b); p.Add(end); for (int j = 0; j < 3; j++) { ns.Add(n); uv.Add(new Vector2(0.996f, 0.996f)); } t.AddRange(new[] { k, k + 1, k + 2 }); }
            return Done("Gem", p, ns, uv, t);
        }
    }
}
