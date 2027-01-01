using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealmRun
{
    /// <summary>
    /// Draws every model in a Pen in a few calls: the hall, the traps, the weapons and everything made of light.
    /// </summary>
    public sealed class ModelDrawer : IDisposable
    {
        const int Batch = 250;
        static readonly int tint = Shader.PropertyToID("_Tint"),
            over = Shader.PropertyToID("_Over"),
            more = Shader.PropertyToID("_More"),
            floorAt = Shader.PropertyToID("_Floor");

        readonly Camera camera;
        readonly Material sky,
            streak,
            shadow;
        readonly Pile spill,
            halo;
        readonly Dictionary<HeldModel, float> lengths = new Dictionary<HeldModel, float>();
        readonly MaterialPropertyBlock paint = new MaterialPropertyBlock();
        readonly PartMaker maker = new PartMaker();
        readonly Dictionary<Part, Pile> piles = new Dictionary<Part, Pile>();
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
            Ready(Parts.All);
            spill = Shine(14, 2975);
            halo = Shine(15, 2990);
            sky = maker.Keep(Materials.Light(12, 2501)); // after all that is solid, so it only costs where it shows
            streak = maker.Keep(Materials.Light(13, 3005));
            shadow = maker.Keep(Materials.Shadow());
        }

        Pile Shine(int kind, int queue) =>
            new Pile
            {
                Mesh = maker.Card,
                Material = maker.Keep(Materials.Light(kind, queue)),
                Light = true,
            };

        /// <summary>Gets these ready, so that none of them has to be made in the middle of a run.</summary>
        public void Ready(IEnumerable<Part> parts)
        {
            foreach (var part in parts)
                PileOf(part);
        }

        Pile PileOf(Part part)
        {
            if (!piles.TryGetValue(part, out var p))
                piles[part] = p = maker.Make(part);
            return p;
        }

        public void Dispose() => maker.Dispose();

        /// <summary>From the fist to the point of a weapon.</summary>
        public float LengthOf(HeldModel part)
        {
            if (!lengths.TryGetValue(part, out float far))
                lengths[part] = far = PileOf(part).Reach();
            return far;
        }

        internal void Keep(Mesh m) => maker.Keep(m);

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
        public void Add(HeldModel part, Matrix4x4 place, Color wash, float glow, float heat, float gone)
        {
            var p = PileOf(part);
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
                var p = PileOf(m.Part);
                var at = ToUnity.Place(m.Place);
                Vector4 color = ToUnity.Color(m.Part == Parts.Strip ? Night.Warns(m.Color) : m.Color);
                float glow = (float)m.Glow;
                if (Night.On)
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
                    p.Overs.Add(m.Part == Parts.Flame && Night.On ? Night.Flame : default);
                    p.Mores.Add(new Vector4(glow, 0, 0));
                }
            }
            Night.Shine();
            var eye = camera.transform;
            Graphics.RenderMesh(
                new RenderParams(sky) { camera = camera, worldBounds = new Bounds(eye.position, Vector3.one * 400) },
                maker.Card,
                0,
                Matrix4x4.TRS(eye.position + eye.forward * 100, eye.rotation, new Vector3(400, 400, 1))
            );
            used = 0;
            if (floor is float ground)
                foreach (var p in piles.Values)
                    if (p.Shades)
                        Shade(p, ground);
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

        /// <summary>
        /// Eyes in the dark. They are the first you see of somebody: that he is there, and not who he is. heat: they turn red when his blow is one
        /// you cannot parry.
        /// </summary>
        public void Eyes(Vector3 left, Vector3 right, Vector3 ahead, float size, Tint calm, double heat)
        {
            var color = Color.Lerp(ToUnity.Color(calm), new Color(1, 0.16f, 0.08f), (float)heat * 2);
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
            switch ((m.Part as LightCard)?.Kind)
            {
                case LightKind.Burst:
                    // two blades meet
                    Night.Flash(here, m.Color == 0xffd24a, color, glow);
                    break;
                case LightKind.Wave:
                    // a red blow, or what the king throws
                    if (Mathf.Abs(at.GetColumn(1).y) > 0.1f)
                        Night.Lamp(here, 6.5f, color, glow < 1 ? 0.3f : 1.1f, true);
                    break;
                case LightKind.Ring:
                    // he is open to a combo
                    if (m.Color == Palette.White)
                        Night.Lamp(here, 5, new Color(1, 0.72f, 0.22f), 0.7f);
                    break;
                case LightKind.Sigil:
                    Night.Lamp(here + Vector3.up * 0.7f, at.GetColumn(0).magnitude * 1.05f, color, 0.5f * glow);
                    break;
                case LightKind.Veil:
                    Night.Lamp(here, 7, color, 0.9f);
                    break;
            }
            if (m.Part == Parts.Strip && m.Color == Palette.Red)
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
            if (m.Part == Parts.Flame)
            {
                float burns = Night.Burns(here.z);
                at *= Matrix4x4.Scale(Vector3.one * Mathf.Min(1.5f, Mathf.Sqrt(burns)));
                Vector3 spot = here,
                    eye = camera.transform.position;
                spot += Vector3.up * 0.15f + (eye - spot).normalized * 0.7f;
                halo.Add(
                    Matrix4x4.TRS(spot, camera.transform.rotation, Vector3.one * 2.6f),
                    Night.Air,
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
            if (p.Mesh == null)
                return;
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
