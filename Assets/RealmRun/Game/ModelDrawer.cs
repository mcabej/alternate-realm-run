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
    public sealed partial class ModelDrawer : IDisposable
    {
        const int Batch = 250;
        static readonly int tint = Shader.PropertyToID("_Tint"),
            over = Shader.PropertyToID("_Over"),
            more = Shader.PropertyToID("_More"),
            floorAt = Shader.PropertyToID("_Floor");

        sealed class Pile
        {
            public Mesh Mesh;
            public Material Material;
            public Matrix4x4 Fix = Matrix4x4.identity;
            public bool Turns,
                Light;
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

            public void Clear()
            {
                Places.Clear();
                Tints.Clear();
                Overs.Clear();
                Mores.Clear();
            }
        }

        readonly Camera camera;
        readonly Material sky,
            streak,
            shadow;
        readonly Pile spill,
            halo;
        readonly Dictionary<Part, float> lengths = new Dictionary<Part, float>();
        readonly MaterialPropertyBlock paint = new MaterialPropertyBlock();
        readonly Mesh card;
        readonly Dictionary<Part, Pile> piles = new Dictionary<Part, Pile>();
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();
        readonly Matrix4x4[] places = new Matrix4x4[Batch];
        readonly Vector4[] tints = new Vector4[Batch],
            overs = new Vector4[Batch],
            mores = new Vector4[Batch];
        readonly float[] floors = new float[Batch];
        readonly List<MaterialPropertyBlock> blocks = new List<MaterialPropertyBlock>();
        int used;

        public ModelDrawer(Camera camera)
        {
            this.camera = camera;
            var about = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)); // Unity turns models round as it reads them
            var stone = Make("Figure", "Parts");
            stone.SetFloat("_Alpha", 1);
            stone.SetFloat("_Rim", 0.35f);
            Dusk(stone);
            var brick = Make("Figure", "Brick");
            brick.SetFloat("_Alpha", 2);
            brick.SetFloat("_Rim", 0);
            Dusk(brick);
            var trim = Make("Figure", "Deck");
            trim.SetFloat("_Alpha", 2);
            trim.SetFloat("_Rim", 0.2f);
            Dusk(trim);
            var steel = Make("Figure", "Parts");
            steel.SetFloat("_Alpha", 1);
            steel.SetFloat("_Rim", 1);
            steel.SetColor("_Edge", new Color(0.55f, 0.66f, 0.80f));
            steel.SetFloat("_Lift", 2);
            var threat = Make("Figure", "Parts");
            threat.SetFloat("_Alpha", 1);
            threat.SetFloat("_Rim", 0.35f);
            Dusk(threat);
            threat.SetColor("_Edge", new Color(0.75f, 0.20f, 0.14f, 0.6f));
            threat.SetFloat("_Lift", 2.2f);
            threat.SetFloat("_Beacon", 0.9f); // what is in your way
            var brink = Make("Figure", "Deck");
            brink.SetFloat("_Alpha", 2);
            brink.SetFloat("_Rim", 0.2f);
            Dusk(brink);
            brink.SetColor("_Edge", new Color(0.16f, 0.26f, 0.38f, 0));
            brink.SetFloat("_Lift", 2); // where the floor stops
            var charged = Make("Figure", "Parts");
            charged.SetFloat("_Alpha", 1);
            charged.SetColor("_Shade", new Color(0.8f, 1.7f, 2.3f));
            var parts = Resources.Load<GameObject>("Models/Parts");
            if (parts != null)
                foreach (var f in parts.GetComponentsInChildren<MeshFilter>(true))
                    if (Enum.TryParse(f.name, out Part part))
                    {
                        bool held = part <= Part.Chain;
                        piles[part] = new Pile
                        {
                            Mesh = f.sharedMesh,
                            Material =
                                part == Part.Wall ? brick
                                : part == Part.Lip ? brink
                                : part == Part.Cornice || part == Part.Skirting ? trim
                                : part >= Part.Barrier && part <= Part.Track ? threat
                                : part == Part.Chain ? charged
                                : held ? steel
                                : stone,
                            Fix = about * f.transform.localToWorldMatrix,
                        };
                    }

            var cube = MakeCube();
            foreach (
                var (part, picture, size) in new[] { (Part.Ground, "Floor", 4f), (Part.Dressed, "Deck", 2.5f), (Part.Void, "Deck", 9f) }
            )
            {
                var m = Make("Figure", picture);
                m.SetFloat("_World", size);
                m.SetFloat("_Rim", 0);
                Dusk(m);
                piles[part] = new Pile { Mesh = cube, Material = m };
            }
            var card = MakeCard();
            foreach (
                var (part, kind) in new[]
                {
                    (Part.Slash, 0),
                    (Part.Wave, 1),
                    (Part.Glint, 2),
                    (Part.Burst, 3),
                    (Part.Ring, 4),
                    (Part.Reticle, 5),
                    (Part.Sigil, 6),
                    (Part.Strip, 7),
                    (Part.Alert, 8),
                    (Part.Bar, 9),
                    (Part.Puff, 10),
                    (Part.Veil, 11),
                }
            )
            {
                var m = Make("Light", null);
                m.SetFloat("_Kind", kind);
                m.renderQueue =
                    3000
                    + (
                        part == Part.Sigil ? -30
                        : part == Part.Reticle ? -25
                        : part == Part.Strip ? -20
                        : part == Part.Veil || part == Part.Puff ? 0
                        : 10
                    );
                piles[part] = new Pile
                {
                    Mesh = card,
                    Material = m,
                    Light = true,
                    Turns = part == Part.Puff,
                };
            }
            spill = Shine(14, 2975);
            halo = Shine(15, 2990);
            Pile Shine(int kind, int queue)
            {
                var m = Make("Light", null);
                m.SetFloat("_Kind", kind);
                m.renderQueue = queue;
                return new Pile
                {
                    Mesh = card,
                    Material = m,
                    Light = true,
                };
            }
            sky = Make("Light", null);
            sky.SetFloat("_Kind", 12);
            sky.renderQueue = 2501; /* after all that is solid, so it only costs where it shows */
            this.card = card;
            shadow = new Material(Resources.Load<Material>("Shadow")) { enableInstancing = true }; /* a saved one, or a build leaves out the shader for many at once */
            shadow.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance));
            made.Add(shadow);
            streak = Make("Light", null);
            streak.SetFloat("_Kind", 13);
            streak.renderQueue = 3005;
            // held things point down their own -Z
            foreach (var pair in piles)
                if (pair.Key <= Part.Chain && pair.Value.Mesh != null)
                {
                    var b = pair.Value.Mesh.bounds;
                    float far = 0;
                    for (int i = 0; i < 8; i++)
                        far = Mathf.Max(
                            far,
                            -pair
                                .Value.Fix.MultiplyPoint3x4(
                                    b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))
                                )
                                .z
                        );
                    lengths[pair.Key] = far;
                }
            var spark = Make("Figure", null);
            spark.SetFloat("_Alpha", 1);
            spark.SetFloat("_Rim", 0);
            piles[Part.Gem] = new Pile { Mesh = MakeGem(), Material = spark }; // no picture, so all of it glows
        }

        Material Make(string look, string picture)
        {
            var m = new Material(Resources.Load<Material>(look)) { enableInstancing = true };
            made.Add(m);
            if (picture != null)
                m.mainTexture = Resources.Load<Texture2D>("Textures/" + picture);
            Air(m);
            return m;
        }

        /// <summary>Tells a material about the mist and the torches.</summary>
        internal static void Air(Material m)
        {
            m.SetVector("_FogColor", ShapeDrawer.ToColor(Palette.Mist));
            m.SetVector("_FogRange", new Vector4((float)Look.FogStart, (float)Look.ViewDistance));
            m.SetVector("_Torch", new Vector4((float)Look.Room - 0.5f, 3.9f, 10));
        }

        static void Dusk(Material m)
        {
            m.SetColor("_Shade", new Color(0.60f, 0.64f, 0.84f));
            m.SetFloat("_Fire", 1);
        }

        public void Dispose()
        {
            foreach (var m in made)
                UnityEngine.Object.Destroy(m);
        }

        /// <summary>From the fist to the point of a weapon.</summary>
        public float LengthOf(Part part) => lengths.TryGetValue(part, out var n) ? n : 1;

        internal void Keep(Mesh m) => made.Add(m);

        internal void Streak(Mesh mesh, Color color)
        {
            paint.SetVector(tint, color);
            paint.SetVector(more, new Vector4(1, 1, 1));
            Graphics.RenderMesh(
                new RenderParams(streak)
                {
                    camera = camera,
                    matProps = paint,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    worldBounds = new Bounds(camera.transform.position, Vector3.one * 400),
                },
                mesh,
                0,
                Matrix4x4.identity
            );
        }

        /// <summary>Something held in a hand, already in Unity's space.</summary>
        public void Add(Part part, Matrix4x4 place, Color wash, float glow, float heat, float gone)
        {
            if (!piles.TryGetValue(part, out var p) || p.Mesh == null)
                return;
            p.Places.Add(place * p.Fix);
            p.Tints.Add(Vector4.one);
            p.Overs.Add(wash);
            p.Mores.Add(new Vector4(glow, heat, gone));
        }

        /// <summary>floor: where there is a level one, weapons throw a shadow on it, whether somebody holds them or not.</summary>
        public void Draw(Pen pen, float? floor = null)
        {
            foreach (var m in pen.Models)
            {
                if (!piles.TryGetValue(m.Part, out var p) || p.Mesh == null)
                    continue;
                var at = ShapeDrawer.Flip(m.Place);
                Vector4 color = ShapeDrawer.ToColor(m.Part == Part.Strip ? Night.Warns(m.Color) : m.Color);
                float glow = (float)m.Glow;
                if (Night.Now != null)
                    Glow(m, ref at, color, glow);
                if (p.Light)
                {
                    float w = at.GetColumn(0).magnitude,
                        h = at.GetColumn(1).magnitude;
                    if (p.Turns)
                        at = Matrix4x4.TRS(at.GetColumn(3), camera.transform.rotation, new Vector3(w, h, 1));
                    p.Places.Add(at);
                    p.Tints.Add(color);
                    p.Overs.Add(default);
                    p.Mores.Add(new Vector4(glow, w, h));
                }
                else
                {
                    p.Places.Add(at * p.Fix);
                    p.Tints.Add(color);
                    p.Overs.Add(m.Part == Part.Flame && Night.Now != null ? (Vector4)Night.Now.Flame : default);
                    p.Mores.Add(new Vector4(glow, 0, 0));
                }
            }
            Night.Shine();
            var eye = camera.transform;
            Graphics.RenderMesh(
                new RenderParams(sky) { camera = camera, worldBounds = new Bounds(eye.position, Vector3.one * 400) },
                card,
                0,
                Matrix4x4.TRS(eye.position + eye.forward * 100, eye.rotation, new Vector3(400, 400, 1))
            );
            used = 0;
            if (floor is float ground)
                foreach (var pair in piles)
                    if (pair.Key <= Part.Chain)
                        Shade(pair.Value, ground);
            foreach (var p in piles.Values)
                Send(p);
            Send(spill);
            Send(halo);
            Forget();
        }

        public void Forget()
        {
            foreach (var p in piles.Values)
                p.Clear();
            spill.Clear();
            halo.Clear();
        }

        /// <summary>Eyes in the dark. They are the first you see of somebody: that he is there, and not who he is.</summary>
        public void Eyes(Vector3 left, Vector3 right, Vector3 ahead, float size, Color color)
        {
            Vector3 eye = camera.transform.position,
                mid = (left + right) / 2,
                to = (eye - mid).normalized;
            float away = Vector3.Distance(eye, mid),
                seen = Mathf.Clamp01(Vector3.Dot(ahead, to) * 3) * Mathf.Lerp(0.55f, 1, Mathf.InverseLerp(8, 24, away));
            if (seen <= 0)
                return;
            void Card(Vector3 at, float wide, float glow) =>
                halo.Add(
                    Matrix4x4.TRS(at + to * (0.06f * size), camera.transform.rotation, Vector3.one * wide),
                    color,
                    new Vector4(glow * seen, wide, wide)
                );
            float w = Mathf.Max(0.13f * size, away * 0.0065f);
            Card(left, w, 2.2f);
            Card(right, w, 2.2f);
            Card(mid, w * 5, 0.32f);
        }

        // By night a warning lights the stone round it, the air glows round a flame, and whatever flares up in a fight lights the hall. The glows are flat pictures, since a real one over the whole screen costs a phone too much
        void Glow(Placed m, ref Matrix4x4 at, Vector4 color, float glow)
        {
            Vector3 here = at.GetColumn(3);
            switch (m.Part)
            {
                case Part.Burst:
                    // two blades meet
                    Night.Flash(here, m.Color == 0xffd24a, color, glow);
                    break;
                case Part.Wave:
                    // a red blow, or what the king throws
                    if (Mathf.Abs(at.GetColumn(1).y) > 0.1f)
                        Night.Lamp(here, 6.5f, color, glow < 1 ? 0.3f : 1.1f, true);
                    break;
                case Part.Ring:
                    // he is open to a combo
                    if (m.Color == Palette.White)
                        Night.Lamp(here, 5, new Color(1, 0.72f, 0.22f), 0.7f);
                    break;
                case Part.Sigil:
                    Night.Lamp(here + Vector3.up * 0.7f, at.GetColumn(0).magnitude * 1.05f, color, 0.5f * glow);
                    break;
                case Part.Veil:
                    Night.Lamp(here, 7, color, 0.9f);
                    break;
            }
            if (m.Part == Part.Strip && m.Color == Palette.Red)
            {
                const float margin = 0.9f;
                float w = at.GetColumn(0).magnitude,
                    h = at.GetColumn(1).magnitude;
                spill.Add(
                    at * Matrix4x4.Scale(new Vector3((w + margin * 2) / w, (h + margin * 2) / h, 1)),
                    color,
                    new Vector4(0.55f, w + margin * 2, h + margin * 2)
                );
            }
            if (m.Part == Part.Flame)
            {
                float burns = Night.Burns(here.z);
                at *= Matrix4x4.Scale(Vector3.one * Mathf.Min(1.5f, Mathf.Sqrt(burns)));
                Vector3 spot = here,
                    eye = camera.transform.position;
                spot += Vector3.up * 0.15f + (eye - spot).normalized * 0.7f;
                halo.Add(
                    Matrix4x4.TRS(spot, camera.transform.rotation, Vector3.one * 2.6f),
                    new Vector4(Night.Now.Air.r, Night.Now.Air.g, Night.Now.Air.b, 1),
                    new Vector4(0.55f * burns * (float)m.Place.M11, 2.6f, 2.6f)
                );
            }
        }

        void Shade(Pile p, float floor)
        {
            for (int start = 0; start < p.Places.Count; start += Batch)
            {
                int n = Math.Min(Batch, p.Places.Count - start);
                p.Places.CopyTo(start, places, 0, n);
                for (int i = 0; i < n; i++)
                    floors[i] = floor;
                if (used == blocks.Count)
                    blocks.Add(new MaterialPropertyBlock());
                var block = blocks[used++];
                block.SetFloatArray(floorAt, floors);
                Graphics.RenderMeshInstanced(
                    new RenderParams(shadow)
                    {
                        camera = camera,
                        matProps = block,
                        shadowCastingMode = ShadowCastingMode.Off,
                        receiveShadows = false,
                        worldBounds = new Bounds(camera.transform.position, Vector3.one * 400),
                    },
                    p.Mesh,
                    0,
                    places,
                    n
                );
            }
        }

        void Send(Pile p)
        {
            for (int start = 0; start < p.Places.Count; start += Batch)
            {
                int n = Math.Min(Batch, p.Places.Count - start);
                p.Places.CopyTo(start, places, 0, n);
                p.Tints.CopyTo(start, tints, 0, n);
                p.Overs.CopyTo(start, overs, 0, n);
                p.Mores.CopyTo(start, mores, 0, n);
                if (used == blocks.Count)
                    blocks.Add(new MaterialPropertyBlock());
                var block = blocks[used++];
                block.SetVectorArray(tint, tints);
                block.SetVectorArray(over, overs);
                block.SetVectorArray(more, mores);
                var how = new RenderParams(p.Material)
                {
                    camera = camera,
                    matProps = block,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false,
                    worldBounds = new Bounds(camera.transform.position, Vector3.one * 400),
                };
                Graphics.RenderMeshInstanced(how, p.Mesh, 0, places, n);
            }
        }
    }
}
