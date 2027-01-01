using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Lays out how somebody moves, frame after frame, from the front, the side and the back, which is the only way to see a knee through a coat or a cape through a
    /// back. It is the game's own Puppet that moves them. From the menu, or in batch mode with -who "Hero,Cast/Ivory" -frames C:/where/the/pictures/go.
    /// </summary>
    static class Frames
    {
        const int Wide = 200,
            High = 262,
            Across = 10;
        const float Dt = 1 / 60f;

        sealed class Act
        {
            // Speed: metres a second down the hall. From: how long they have been at it before the first picture
            public string Name;
            public Clip Move,
                Arms;
            public double Seconds,
                Speed,
                From;
            public bool Turned; // towards you, the way they wait at the gate
        }

        static readonly Act[] acts =
        {
            new Act
            {
                Name = "run",
                Move = Clips.Run,
                Seconds = 0.47,
                Speed = 10,
                From = 1,
            },
            new Act
            {
                Name = "cut on the run",
                Move = Clips.Run,
                Arms = Clips.Slash,
                Seconds = 1.1,
                Speed = 10,
                From = 0.02,
            },
            new Act
            {
                Name = "slash",
                Move = Clips.Slash,
                Seconds = 1.2,
                From = 0.02,
            },
            new Act
            {
                Name = "spin",
                Move = Clips.Spin,
                Seconds = 1.1,
                From = 0.02,
            },
            new Act
            {
                Name = "folded",
                Move = Clips.Folded,
                Seconds = 2.4,
                From = 1,
                Turned = true,
            },
            new Act
            {
                Name = "hurt",
                Move = Clips.Hurt,
                Seconds = 0.8,
                From = 0.02,
            },
        };

        [MenuItem("Realm Run/Lay out how the cast moves")]
        public static void All()
        {
            string Said(string flag, string other)
            {
                var a = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(a, flag);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : other;
            }
            string folder = Said("-frames", "Temp/Frames");
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var who in Said("-who", "Hero,Cast/Ivory,Cast/Knight,Cast/Giant,Cast/Frost,Cast/Ember,Cast/Night").Split(','))
                Lay(who, folder);
        }

        static void Lay(string who, string folder)
        {
            var c = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            c.orthographic = true;
            c.orthographicSize = 1.12f;
            c.aspect = (float)Wide / High;
            c.nearClipPlane = 0.1f;
            c.farClipPlane = 30;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.36f, 0.36f, 0.42f);
            c.allowHDR = false;
            c.enabled = false;
            var film = new RenderTexture(Wide * 2, High * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var small = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32);
            c.targetTexture = film;
            var models = new ModelDrawer(c);
            var home = new GameObject("Cast").transform;
            var pen = new Pen();
            var m = new Material(Resources.Load<Material>("Figure"))
            {
                mainTexture = Resources.Load<Texture2D>("Textures/" + who),
                enableInstancing = false,
            };
            m.SetColor("_Shade", new Color(0.96f, 0.98f, 1.08f));
            m.SetFloat("_Fire", 0.45f);
            m.SetVector("_FogRange", new Vector4(900, 1000));
            m.SetVector("_Torch", new Vector4(50, 50, 10));
            var stood = new GameObject("Stood", typeof(MeshFilter), typeof(MeshRenderer));
            var mesh = new Mesh();
            stood.GetComponent<MeshFilter>().sharedMesh = mesh;
            stood.GetComponent<MeshRenderer>().sharedMaterial = m;
            var block = new MaterialPropertyBlock(); // Unity bends a skin once a frame, and here no frame ever passes, so each pose is taken as a mesh of its own
            var views = new[] { Vector3.forward, Vector3.right, Vector3.back };
            var sheet = new Texture2D(Wide * Across, High * views.Length, TextureFormat.RGB24, false);
            var role = Somebody.Called(who);
            foreach (var act in acts)
            {
                var puppet = new Puppet(role, new Doll(role, new[] { m }, home));
                var skin = home.GetComponentsInChildren<SkinnedMeshRenderer>().Last();
                skin.forceRenderingOff = true;
                var f = new Person
                {
                    Who = act,
                    Role = Roles.Hero,
                    Floor = 0,
                    Away = false,
                    Move = act.Move,
                    Arms = act.Arms,
                    Right = act.Turned ? null : Parts.Sword,
                    Planted = act.Speed == 0,
                    Beat = Dt,
                    Gaze = act.Speed > 0 ? 0.5 : 0,
                };
                double stride = 3.1 + act.Speed * 0.16,
                    last = act.From + act.Seconds;
                int shot = 0;
                for (int n = 0; shot < Across; n++)
                {
                    double t = n * (double)Dt,
                        gone = t * act.Speed;
                    f.Body = Mat.Of(0, 0, -gone, 0, act.Turned ? Math.PI : 0, 0, 1, 1, 1);
                    f.At = act.Speed > 0 ? Clips.RunAt(gone / stride, stride) : Math.Min(t, act.Move.Length);
                    f.ArmsAt = Math.Min(t, (act.Arms == null ? act.Move : act.Arms).Length);
                    if (act.Turned)
                        f.At = t % act.Move.Length;
                    puppet.Pose(f, Dt, models);
                    if (t + 1e-6 < act.From + act.Seconds * shot / Across)
                    {
                        models.Forget();
                        continue;
                    }
                    skin.BakeMesh(mesh, true);
                    stood.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                    stood.transform.localScale = skin.transform.lossyScale;
                    skin.GetPropertyBlock(block);
                    stood.GetComponent<MeshRenderer>().SetPropertyBlock(block);
                    var at = (Vector3)ToUnity.Place(f.Body).GetColumn(3) + Vector3.up * 1.06f;
                    float way = act.Turned ? -1 : 1;
                    for (int v = 0; v < views.Length; v++)
                    {
                        // the blade is drawn anew for each picture
                        if (v > 0)
                            puppet.Pose(f, 0, models);
                        c.transform.SetPositionAndRotation(at + views[v] * (way * 8), Quaternion.LookRotation(views[v] * -way));
                        models.Draw(pen);
                        c.Render();
                        Graphics.Blit(film, small);
                        RenderTexture.active = small;
                        sheet.ReadPixels(new Rect(0, 0, Wide, High), Wide * shot, High * (views.Length - 1 - v));
                        RenderTexture.active = null;
                    }
                    shot++;
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(folder, who.Split('/').Last() + " " + act.Name + ".png"), sheet.EncodeToPNG());
                puppet.Show(false);
            }
            c.targetTexture = null;
            film.Release();
            small.Release();
            UnityEngine.Object.DestroyImmediate(home.gameObject);
            UnityEngine.Object.DestroyImmediate(stood);
            UnityEngine.Object.DestroyImmediate(c.gameObject);
            Debug.Log("[Frames] " + who);
        }
    }
}
