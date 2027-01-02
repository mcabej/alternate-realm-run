using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RealmRun
{
    /// <summary>The model of somebody, in the scene: its bones, and the colours over it.</summary>
    sealed class Doll
    {
        static readonly int tint = Shader.PropertyToID("_Tint"),
            over = Shader.PropertyToID("_Over"),
            more = Shader.PropertyToID("_More"),
            floorAt = Shader.PropertyToID("_Floor");

        readonly SkinnedMeshRenderer skin;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public readonly GameObject Body;
        public readonly Transform Root;
        public readonly Animator Animator;

        /// <summary>By the names they have in the model.</summary>
        public readonly Dictionary<string, Transform> Bones = new Dictionary<string, Transform>();

        /// <summary>What this body was made from. Two with the same one have the same bones.</summary>
        public readonly object Mould;

        /// <summary>How thick his thighs are, next to those of whoever his cloth was first hung on: it has to lie over them.</summary>
        public readonly float Thighs = 1;

        public Doll(Role role, Material[] materials, Transform parent)
            : this(role, Resources.Load<GameObject>("Models/" + role.Name), materials, parent) { }

        public Doll(Suit suit, Material[] materials, Transform parent)
            : this(suit, suit.Model, materials, parent) => Thighs = Mathf.Max(1, suit.Thighs);

        Doll(object mould, GameObject model, Material[] materials, Transform parent)
        {
            Mould = mould;
            Body = Object.Instantiate(model, parent);
            Body.name = mould.ToString();
            Body.SetActive(true);
            Root = Body.transform;
            Root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            skin = Body.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterials = materials;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.lightProbeUsage = LightProbeUsage.Off;
            skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
            skin.quality = SkinQuality.Bone4;
            skin.updateWhenOffscreen = true;
            foreach (var t in Body.GetComponentsInChildren<Transform>())
                Bones[t.name] = t;
            Animator = Body.GetComponent<Animator>();
            if (Animator == null)
                Animator = Body.AddComponent<Animator>();
        }

        /// <summary>
        /// From him as he was modelled to what one of his bones has. A model with clips does not stand that way to begin with, so only his skin
        /// knows.
        /// </summary>
        public Matrix4x4 Modelled(Transform bone) =>
            skin.sharedMesh.bindposes[System.Array.IndexOf(skin.bones, bone)] * skin.transform.worldToLocalMatrix * Root.localToWorldMatrix;

        public void Show(bool on)
        {
            if (Body.activeSelf != on)
                Body.SetActive(on);
        }

        /// <summary>Puts him on his spot, as big as he is, and says which way is up, ahead and across.</summary>
        public void Place(Figure f, out Vector3 up, out Vector3 ahead, out Vector3 across)
        {
            var m = ToUnity.Place(f.Body);
            up = ((Vector3)m.GetColumn(1)).normalized;
            ahead = ((Vector3)m.GetColumn(2)).normalized * (f.Away ? 1 : -1);
            across = Vector3.Cross(up, ahead);
            Root.localScale = Vector3.one * (float)f.Size;
            Root.SetPositionAndRotation(m.GetColumn(3), Quaternion.LookRotation(ahead, up));
        }

        /// <summary>No colour over somebody, and he glows as much as he does in the game.</summary>
        public static void Plain(MaterialPropertyBlock block)
        {
            block.SetVector(tint, Vector4.one);
            block.SetVector(over, Vector4.zero);
            block.SetVector(more, new Vector4(0.6f, 0, 0));
        }

        /// <summary>The colours over him, and whether he is to be seen at all.</summary>
        public void Paint(Figure f)
        {
            float floor = (float)f.Floor;
            Color wash = ToUnity.Color(f.Tint);
            wash.a = (float)f.Tinted;
            block.SetVector(tint, Vector4.one);
            block.SetVector(over, wash);
            block.SetVector(more, new Vector4(0.6f, 0, (float)f.Gone, (float)f.Lit));
            block.SetFloat(floorAt, floor < -9 || f.Gone > 0.5 ? -99 : floor);
            skin.SetPropertyBlock(block);
            if (skin.enabled == f.Hidden)
                skin.enabled = !f.Hidden;
        }
    }
}
