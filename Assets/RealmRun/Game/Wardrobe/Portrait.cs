using System;
using UnityEngine;

namespace RealmRun
{
    /// <summary>The hero's face, for the frames on the screens: taken from the hero as he stands there now.</summary>
    sealed class Portrait : IDisposable
    {
        const int Size = 256;
        const float High = 0.52f, // metres from the top to the bottom of the picture
            Side = -24; // degrees he is seen from the side

        readonly Texture2D sheet = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        int taken = -1;

        /// <summary>Always the same one. What is on it changes.</summary>
        public readonly Sprite Picture;

        public Portrait()
        {
            Picture = Sprite.Create(sheet, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }

        /// <summary>version: another number whenever he looks different from before.</summary>
        public void Take(Suit of, int version)
        {
            if (taken == version)
                return;
            taken = version;
            var body = UnityEngine.Object.Instantiate(of.Model);
            body.SetActive(true);
            var cloth = Array.ConvertAll(of.Pictures, Materials.Studio);
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterials = cloth;
            var block = new MaterialPropertyBlock();
            Doll.Plain(block);
            skin.SetPropertyBlock(block);
            var film = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            var camera = new GameObject("Portrait").AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = High / 2;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 10;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.20f, 0.38f, 0); // the soft edge of his hair is half this, so it is as dark as the plate behind it
            camera.allowHDR = false;
            camera.targetTexture = film;
            var apart = Vector3.right * 400; // far from everybody else
            var turn = of.Toward(Side);
            body.transform.SetPositionAndRotation(apart, turn);
            camera.transform.position = apart + turn * of.Head + Vector3.down * 0.05f + Vector3.back * 5;
            camera.Render();
            var before = RenderTexture.active;
            var flat = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32); // not every phone can read a picture with smooth edges
            Graphics.Blit(film, flat);
            RenderTexture.active = flat;
            sheet.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            sheet.Apply();
            RenderTexture.active = before;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(film);
            RenderTexture.ReleaseTemporary(flat);
            body.SetActive(false); // it is there until the end of this frame
            UnityEngine.Object.Destroy(body);
            UnityEngine.Object.Destroy(camera.gameObject);
            foreach (var m in cloth)
                UnityEngine.Object.Destroy(m);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Picture);
            UnityEngine.Object.Destroy(sheet);
        }
    }
}
