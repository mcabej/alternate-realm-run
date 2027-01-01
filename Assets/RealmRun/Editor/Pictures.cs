using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Takes the pictures the screens show, of the weapons and the faces, from the game's own models, and the letters for the gate from its font. Take them again when a model changes.</summary>
    static class Pictures
    {
        const string Folder = "Assets/RealmRun/Resources/Icons/";

        [MenuItem("Realm Run/Take the pictures again")]
        public static void TakeAll()
        {
            Weapon("Sword", 1);
            Weapon("Hammer", 1);
            Weapon("Hook", 1);
            Face("Hero", 0.52f, -24);
            foreach (string king in Realms.All.Select(r => r.Kit.King(0, 0, 1).Face).Distinct())
                Face(king, 0.56f, 24);
            foreach (var one in LineUp.All)
                Face(one.Name, 0.50f, -24);
            Letters();
            AssetDatabase.Refresh();
        }

        // The gates' letters side by side. How see-through a dot is says how far it is from the letter's edge, so Whirl.shader can make it glow
        static void Letters()
        {
            const int Cell = 128,
                Fine = 2,
                Reach = 22,
                Tall = 88;
            int count = Tuning.Gates.Length,
                w = Cell * count * Fine,
                h = Cell * Fine;
            var font = Resources.Load<Font>("Fonts/NewRocker");
            string all = string.Concat(Tuning.Gates.Select(g => g.Name));
            font.RequestCharactersInTexture(all, 220);
            var film = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            RenderTexture.active = film;
            GL.Clear(false, true, Color.black);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, w, 0, h);
            font.material.color = Color.white;
            font.material.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(Color.white);
            for (int i = 0; i < count; i++)
            {
                font.GetCharacterInfo(all[i], out var c, 220);
                float k = Mathf.Min((float)Tall * Fine / c.glyphHeight, (float)Tall * Fine / c.glyphWidth),
                    x = (i + 0.5f) * h,
                    y = h / 2f,
                    a = c.glyphWidth * k / 2,
                    b = c.glyphHeight * k / 2;
                GL.TexCoord(c.uvBottomLeft);
                GL.Vertex3(x - a, y - b, 0);
                GL.TexCoord(c.uvTopLeft);
                GL.Vertex3(x - a, y + b, 0);
                GL.TexCoord(c.uvTopRight);
                GL.Vertex3(x + a, y + b, 0);
                GL.TexCoord(c.uvBottomRight);
                GL.Vertex3(x + a, y - b, 0);
            }
            GL.End();
            GL.PopMatrix();
            var sheet = new Texture2D(w, h, TextureFormat.RGBA32, false);
            sheet.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(film);
            var on = System.Array.ConvertAll(sheet.GetPixels32(), p => p.r > 127);
            const int Far = Reach * Fine;
            var dots = new Color32[Cell * count * Cell];
            System.Threading.Tasks.Parallel.For(
                0,
                Cell,
                y =>
                {
                    for (int x = 0; x < Cell * count; x++)
                    {
                        int cx = x * Fine,
                            cy = y * Fine,
                            best = Far * Far;
                        bool here = on[cy * w + cx];
                        for (int v = Mathf.Max(0, cy - Far); v <= Mathf.Min(h - 1, cy + Far); v++)
                        for (int u = Mathf.Max(0, cx - Far); u <= Mathf.Min(w - 1, cx + Far); u++)
                            if (on[v * w + u] != here)
                                best = Mathf.Min(best, (u - cx) * (u - cx) + (v - cy) * (v - cy));
                        float d = Mathf.Sqrt(best) / Far * (here ? 1 : -1);
                        dots[y * Cell * count + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt((d * 0.5f + 0.5f) * 255));
                    }
                }
            );
            var picture = new Texture2D(Cell * count, Cell, TextureFormat.RGBA32, false);
            picture.SetPixels32(dots);
            File.WriteAllBytes("Assets/RealmRun/Resources/Textures/Ranks.png", picture.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Object.DestroyImmediate(picture);
        }

        static Material Dress(string picture, float alpha, Color shade)
        {
            var m = new Material(Resources.Load<Material>("Figure"))
            {
                mainTexture = Resources.Load<Texture2D>("Textures/" + picture),
                enableInstancing = false,
            };
            m.SetFloat("_Alpha", alpha);
            m.SetFloat("_Rim", 1.6f);
            m.SetFloat("_Fire", 0);
            m.SetColor("_Shade", shade);
            m.SetVector("_FogRange", new Vector4(900, 1000));
            m.SetVector("_Torch", new Vector4(50, 50, 10));
            return m;
        }

        // On the slant, the way it would hang on a wall, and turned a little so you see how thick it is
        static void Weapon(string name, float bright)
        {
            var f = Resources.Load<GameObject>("Models/Parts/Parts").GetComponentsInChildren<MeshFilter>(true).First(x => x.name == name);
            var mesh = f.sharedMesh;
            var box = mesh.bounds;
            var size = box.size;
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            int tall = size.x >= size.y && size.x >= size.z ? 0
                : size.y >= size.z ? 1
                : 2,
                thin = Enumerable.Range(0, 3).Where(i => i != tall).OrderBy(i => size[i]).First();
            var thing = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            thing.GetComponent<MeshFilter>().sharedMesh = mesh;
            thing.GetComponent<MeshRenderer>().sharedMaterial = Dress(
                "Parts",
                1,
                bright > 1 ? new Color(0.8f, 1.7f, 2.3f) : new Color(1.25f, 1.28f, 1.36f)
            );
            var turn =
                Quaternion.Euler(0, 0, -58)
                * Quaternion.Euler(0, 28, 0)
                * Quaternion.Inverse(Quaternion.LookRotation(axes[thin], axes[tall]));
            thing.transform.SetPositionAndRotation(turn * -box.center, turn);
            var seen = Seen(mesh, turn, box.center);
            float half = Mathf.Max(seen.y, seen.x / 1.5f) * 1.06f;
            Take(thing, name, 480, 320, Vector3.back * 10, Quaternion.identity, half);
        }

        static Vector2 Seen(Mesh mesh, Quaternion turn, Vector3 middle)
        {
            var far = Vector2.zero;
            foreach (var p in Points(mesh))
            {
                var q = turn * (p - middle);
                far = Vector2.Max(far, new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y)));
            }
            return far;
        }

        static Vector3[] Points(Mesh mesh)
        {
            using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var points = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
            data[0].GetVertices(points);
            return points.ToArray();
        }

        // who: the file in Models, and in Textures
        static void Face(string who, float high, float side)
        {
            var body = Object.Instantiate(Resources.Load<GameObject>("Models/" + who));
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterial = Dress(who, 0, Color.white);
            body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Transform Bone(string n) => body.GetComponentsInChildren<Transform>().First(t => t.name == n);
            var left = Bone("thighL").position - Bone("thighR").position;
            left.y = 0;
            var ahead = Vector3.Cross(Vector3.up, left.normalized); // the same way Puppet finds it
            var eye = Quaternion.Euler(0, side, 0) * ahead;
            Directory.CreateDirectory(Folder + "Cast");
            Take(
                body,
                who + " face",
                320,
                320,
                Bone("head").position + Vector3.up * high * 0.12f + eye * 5,
                Quaternion.LookRotation(-eye),
                high / 2
            );
        }

        // Once on black and once on white: what differs between the two is how much you see through it
        static void Take(GameObject thing, string name, int w, int h, Vector3 from, Quaternion look, float half)
        {
            const int Fine = 3;
            var scene = EditorSceneManager.NewPreviewScene();
            EditorSceneManager.MoveGameObjectToScene(thing, scene);
            var c = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            EditorSceneManager.MoveGameObjectToScene(c.gameObject, scene);
            c.scene = scene;
            c.orthographic = true;
            c.orthographicSize = half;
            c.nearClipPlane = 0.01f;
            c.farClipPlane = 60;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.allowHDR = false;
            c.transform.SetPositionAndRotation(from, look);
            c.aspect = (float)w / h;
            var block = new MaterialPropertyBlock();
            block.SetVector("_Tint", Vector4.one);
            block.SetVector("_Over", Vector4.zero);
            block.SetVector("_More", new Vector4(0.6f, 0, 0));
            foreach (var r in thing.GetComponentsInChildren<Renderer>())
                r.SetPropertyBlock(block);
            var film = new RenderTexture(w * Fine, h * Fine, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var sheet = new Texture2D(w * Fine, h * Fine, TextureFormat.RGBA32, false);
            c.targetTexture = film;
            Color32[] On(Color back)
            {
                c.backgroundColor = back;
                c.Render();
                RenderTexture.active = film;
                sheet.ReadPixels(new Rect(0, 0, w * Fine, h * Fine), 0, 0);
                RenderTexture.active = null;
                return sheet.GetPixels32();
            }
            Color32[] black = On(Color.black),
                white = On(Color.white);
            var dots = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float r = 0,
                    g = 0,
                    b = 0,
                    a = 0;
                for (int v = 0; v < Fine; v++)
                for (int u = 0; u < Fine; u++)
                {
                    int i = (y * Fine + v) * w * Fine + x * Fine + u;
                    r += black[i].r;
                    g += black[i].g;
                    b += black[i].b;
                    a += 255 - (white[i].g - black[i].g);
                }
                if (a > 0)
                    dots[y * w + x] = new Color(r / a, g / a, b / a, a / (255 * Fine * Fine));
            }
            var picture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            picture.SetPixels(dots);
            File.WriteAllBytes(Folder + name + ".png", picture.EncodeToPNG());
            c.targetTexture = null;
            Object.DestroyImmediate(film);
            Object.DestroyImmediate(sheet);
            Object.DestroyImmediate(picture);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
