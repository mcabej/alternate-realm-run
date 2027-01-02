using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>The water on the floor in front of the gate, and the gate that is mirrored in it.</summary>
    sealed class Puddles : IDisposable
    {
        const float Near = -6, // where they begin, in metres from where he waits
            High = 0.008f; // over the floor, or the two flicker. Higher, and it drowns the chips his weapon broke out

        static readonly int gateAt = Shader.PropertyToID("_Gate"),
            himAt = Shader.PropertyToID("_Him"),
            stone = Shader.PropertyToID("_Stone"),
            across = Shader.PropertyToID("_Across"),
            low = Shader.PropertyToID("_Low");

        readonly GameObject floor;
        readonly Material water;
        readonly Texture2D hollows;

        /// <param name="gate">The square the gate is drawn on.</param>
        /// <param name="ground">What they lie on, so that they fill its joints.</param>
        public Puddles(Transform parent, Transform gate, Block ground)
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name = "Puddles";
            UnityEngine.Object.Destroy(floor.GetComponent<Collider>());
            floor.transform.SetParent(parent, false);
            var middle = gate.localPosition;
            floor.transform.localPosition = new Vector3(0, High, (Near + middle.z) / 2);
            floor.transform.localRotation = Quaternion.Euler(90, 0, 0);
            floor.transform.localScale = new Vector3((float)Edges.Room * 2, middle.z - Near, 1);
            water = new Material(Resources.Load<Shader>("Puddles"));
            water.SetVector(gateAt, new Vector4(middle.x, middle.y, middle.z, gate.localScale.x / 2));
            water.SetTexture(stone, Resources.Load<Texture2D>("Textures/" + ground.Picture));
            water.SetFloat(across, (float)ground.Across);
            water.SetTexture(
                low,
                hollows = SunkenFloor.Picture(new Rect((float)-Edges.Room, Near, (float)Edges.Room * 2, middle.z - Near))
            );
            var r = floor.GetComponent<MeshRenderer>();
            r.sharedMaterial = water;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(water);
            UnityEngine.Object.Destroy(hollows);
        }

        public void Show(bool on) => floor.SetActive(on);

        /// <summary>gate: what the gate looks like now. him: where he stands, since he is in the way of it.</summary>
        public void Mirror(Material gate, Vector3 him)
        {
            water.CopyMatchingPropertiesFromMaterial(gate);
            water.SetVector(himAt, him);
        }
    }
}
