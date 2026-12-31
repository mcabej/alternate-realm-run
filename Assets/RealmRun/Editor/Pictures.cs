using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Takes the pictures the screens show, of the weapons and the faces, from the game's own models. Take them again when a model changes.</summary>
    static class Pictures
    {
        const string Folder = "Assets/RealmRun/Resources/Icons/";

        [MenuItem("Realm Run/Take the pictures again")]
        public static void TakeAll()
        {
            Weapon("Sword", 1); Weapon("Hammer", 1); Weapon("Hook", 1.9f); Face(Role.Hero, 0.52f, -24); Face(Role.King, 0.56f, 24); AssetDatabase.Refresh();
        }

        static Material Dress(string picture, float alpha, Color shade)
        {
            var m = new Material(Resources.Load<Material>("Figure")) { mainTexture = Resources.Load<Texture2D>("Textures/" + picture), enableInstancing = false }; m.SetFloat("_Alpha", alpha); m.SetFloat("_Rim", 1.6f); m.SetFloat("_Fire", 0); m.SetColor("_Shade", shade); m.SetVector("_FogRange", new Vector4(900, 1000)); m.SetVector("_Torch", new Vector4(50, 50, 10)); return m;
        }

        // On the slant, the way it would hang on a wall, and turned a little so you see how thick it is
        static void Weapon(string name, float bright)
        {
            var f = Resources.Load<GameObject>("Models/Parts").GetComponentsInChildren<MeshFilter>(true).First(x => x.name == name); var mesh = f.sharedMesh; var box = mesh.bounds; var size = box.size; var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            int tall = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2, thin = Enumerable.Range(0, 3).Where(i => i != tall).OrderBy(i => size[i]).First();
            var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); thing.GetComponent<MeshFilter>().sharedMesh = mesh; thing.GetComponent<MeshRenderer>().sharedMaterial = Dress("Parts", 1, bright > 1 ? new Color(0.8f, 1.7f, 2.3f) : new Color(1.25f, 1.28f, 1.36f));
            var turn = Quaternion.Euler(0, 0, -58) * Quaternion.Euler(0, 28, 0) * Quaternion.Inverse(Quaternion.LookRotation(axes[thin], axes[tall])); thing.transform.SetPositionAndRotation(turn * -box.center, turn);
            var seen = Seen(mesh, turn, box.center); float half = Mathf.Max(seen.y, seen.x / 1.5f) * 1.06f; Take(thing, name, 480, 320, Vector3.back * 10, Quaternion.identity, half);
        }
        static Vector2 Seen(Mesh mesh, Quaternion turn, Vector3 middle) { var far = Vector2.zero; foreach (var p in Points(mesh)) { var q = turn * (p - middle); far = Vector2.Max(far, new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y))); } return far; }
        static Vector3[] Points(Mesh mesh) { using var data = MeshUtility.AcquireReadOnlyMeshData(mesh); using var points = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp); data[0].GetVertices(points); return points.ToArray(); }

        static void Face(Role role, float high, float side)
        {
            var body = Object.Instantiate(Resources.Load<GameObject>("Models/" + role)); var skin = body.GetComponentInChildren<SkinnedMeshRenderer>(); skin.sharedMaterial = Dress(role.ToString(), 0, Color.white); body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Transform Bone(string n) => body.GetComponentsInChildren<Transform>().First(t => t.name == n); var left = Bone("thighL").position - Bone("thighR").position; left.y = 0; var ahead = Vector3.Cross(Vector3.up, left.normalized); // the same way Puppet finds it
            var eye = Quaternion.Euler(0, side, 0) * ahead; Take(body, role + " face", 320, 320, Bone("head").position + Vector3.up * high * 0.12f + eye * 5, Quaternion.LookRotation(-eye), high / 2);
        }

        // Once on black and once on white: what differs between the two is how much you see through it
        static void Take(GameObject thing, string name, int w, int h, Vector3 from, Quaternion look, float half)
        {
            const int Fine = 3; var scene = EditorSceneManager.NewPreviewScene(); EditorSceneManager.MoveGameObjectToScene(thing, scene); var c = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>(); EditorSceneManager.MoveGameObjectToScene(c.gameObject, scene);
            c.scene = scene; c.orthographic = true; c.orthographicSize = half; c.nearClipPlane = 0.01f; c.farClipPlane = 60; c.clearFlags = CameraClearFlags.SolidColor; c.allowHDR = false; c.transform.SetPositionAndRotation(from, look); c.aspect = (float)w / h;
            var block = new MaterialPropertyBlock(); block.SetVector("_Tint", Vector4.one); block.SetVector("_Over", Vector4.zero); block.SetVector("_More", new Vector4(0.6f, 0, 0)); foreach (var r in thing.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
            var film = new RenderTexture(w * Fine, h * Fine, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; var sheet = new Texture2D(w * Fine, h * Fine, TextureFormat.RGBA32, false); c.targetTexture = film;
            Color32[] On(Color back) { c.backgroundColor = back; c.Render(); RenderTexture.active = film; sheet.ReadPixels(new Rect(0, 0, w * Fine, h * Fine), 0, 0); RenderTexture.active = null; return sheet.GetPixels32(); }
            Color32[] black = On(Color.black), white = On(Color.white); var dots = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float r = 0, g = 0, b = 0, a = 0; for (int v = 0; v < Fine; v++) for (int u = 0; u < Fine; u++) { int i = (y * Fine + v) * w * Fine + x * Fine + u; r += black[i].r; g += black[i].g; b += black[i].b; a += 255 - (white[i].g - black[i].g); }
                if (a > 0) dots[y * w + x] = new Color(r / a, g / a, b / a, a / (255 * Fine * Fine));
            }
            var picture = new Texture2D(w, h, TextureFormat.RGBA32, false); picture.SetPixels(dots); File.WriteAllBytes(Folder + name + ".png", picture.EncodeToPNG());
            c.targetTexture = null; Object.DestroyImmediate(film); Object.DestroyImmediate(sheet); Object.DestroyImmediate(picture); EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
