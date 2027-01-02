using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Tries on what is in the wardrobe and takes pictures of it, in the game's own light and on the game's own Puppet: those you can start from, and everything there is
    /// to choose one by one. From the menu, or in batch mode with -who "starts,Fringe,bodies" -frames C:/where/the/pictures/go.
    /// </summary>
    static class Fittings
    {
        sealed class View
        {
            public float Turn,
                High,
                Tall; // where it looks at: over the floor, or over his head bone when he is seen close by
            public bool Near;
        }

        static readonly View[] whole =
            {
                new View
                {
                    Turn = 0,
                    High = 0.93f,
                    Tall = 2.0f,
                },
                new View
                {
                    Turn = -40,
                    High = 0.93f,
                    Tall = 2.0f,
                },
                new View
                {
                    Turn = 180,
                    High = 0.93f,
                    Tall = 2.0f,
                },
            },
            near =
            {
                new View
                {
                    Turn = 0,
                    High = 0.10f,
                    Tall = 0.52f,
                    Near = true,
                },
                new View
                {
                    Turn = -42,
                    High = 0.10f,
                    Tall = 0.52f,
                    Near = true,
                },
            },
            round =
            {
                near[0],
                near[1],
                new View
                {
                    Turn = -110,
                    High = 0.10f,
                    Tall = 0.60f,
                    Near = true,
                },
                new View
                {
                    Turn = 180,
                    High = 0.0f,
                    Tall = 0.95f,
                    Near = true,
                },
            };

        static readonly View aside = new View
        {
            Turn = -90,
            High = 0.93f,
            Tall = 2.0f,
        };

        [MenuItem("Realm Run/Try on the wardrobe")]
        public static void All()
        {
            string Said(string flag, string other)
            {
                var a = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(a, flag);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : other;
            }
            string folder = Said("-frames", "Temp/Fittings");
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (
                string what in Said("-who", "starts,figures,bodies,slides,Face,Eyes,Fringe,Back,Beard,Mark,Top,Outfit,Over").Split(',')
            )
                Lay(what, Path.Combine(folder, "wardrobe " + what + ".png"));
        }

        static Looks With(Start start, params Action<Looks>[] how)
        {
            var l = start.Looks.Copy();
            foreach (var h in how)
                h(l);
            return l;
        }

        static void Lay(string what, string file)
        {
            var people = new List<Looks>();
            var views = near;
            if (what == "starts")
            {
                views = whole.Concat(near).ToArray();
                people.AddRange(Starts.All.Select(s => s.Looks));
            }
            else if (what == "bodies")
            {
                views = whole;
                foreach (var slide in Slides.Body)
                foreach (int end in new[] { -100, 100 })
                    people.Add(
                        With(
                            slide == Slides.Chest ? Starts.Ivory : Starts.Frost,
                            l => l[Wardrobe.Over] = Wardrobe.Over.Find(""),
                            l => l[slide] = end
                        )
                    );
            }
            else if (what == "figures") // a woman and a man in everything there is to wear
            {
                views = whole.Append(aside).ToArray();
                foreach (var outfit in Wardrobe.Outfit.Choices)
                foreach (int frame in new[] { 100, -100 })
                    people.Add(
                        With(
                            frame > 0 ? Starts.Ivory : Starts.Ember,
                            l => l[Wardrobe.Outfit] = outfit,
                            l => l[Slides.Height] = 0,
                            l => l[Slides.Build] = 0,
                            l => l[Slides.Frame] = frame
                        )
                    );
            }
            else if (Starts.All.FirstOrDefault(s => s.Name == what) is Start one) // what one has on, on the bodies that are hardest on it
            {
                views = whole;
                foreach (int frame in new[] { -100, 100 })
                foreach (int build in new[] { -100, 100 })
                foreach (int hips in new[] { -100, 100 })
                    people.Add(With(one, l => l[Slides.Frame] = frame, l => l[Slides.Build] = build, l => l[Slides.Hips] = hips));
                foreach (int waist in new[] { -100, 100 })
                foreach (int legs in new[] { -100, 100 })
                    people.Add(With(one, l => l[Slides.Waist] = waist, l => l[Slides.Legs] = legs));
            }
            else if (what == "slides")
                foreach (var slide in Slides.Face.Concat(Slides.Eyes))
                foreach (int end in new[] { -100, 100 })
                    people.Add(With(Starts.Ember, l => l[Wardrobe.Fringe] = Wardrobe.Fringe.Find(""), l => l[slide] = end));
            else
            {
                var slot = Wardrobe.Slots.First(s => s.Id == what);
                views =
                    slot == Wardrobe.Outfit || slot == Wardrobe.Over ? whole
                    : slot == Wardrobe.Fringe || slot == Wardrobe.Back || slot == Wardrobe.Top ? round
                    : near;
                foreach (var start in new[] { Starts.Ember, Starts.Night })
                foreach (var c in slot.Choices)
                    people.Add(With(start, l => l[slot] = c));
            }
            Take(people, views, file);
        }

        static void Take(List<Looks> people, View[] views, string file)
        {
            const int Wide = 300,
                High = 400;
            int across = Mathf.Max(1, 12 / views.Length),
                rows = (people.Count + across - 1) / across;
            var c = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            c.orthographic = true;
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
            var block = new MaterialPropertyBlock();
            var sheet = new Texture2D(Wide * views.Length * across, High * rows, TextureFormat.RGB24, false);
            var watch = new System.Diagnostics.Stopwatch();
            for (int n = 0; n < people.Count; n++)
            {
                watch.Start();
                var one = new Somebody("somebody", people[n]);
                watch.Stop();
                var cloth = one.Cloth();
                var home = new GameObject("Cast").transform;
                var puppet = one.Puppet(cloth, home);
                var skin = home.GetComponentInChildren<SkinnedMeshRenderer>();
                var f = new Person
                {
                    Who = people,
                    Role = Roles.Hero,
                    Floor = 0,
                    Move = Clips.AtEase, // folded arms hide half of somebody
                    Planted = true,
                    Beat = 1 / 60.0,
                };
                f.Body = Mat.Of(0, 0, 0, 0, 0, 0, 1, 1, 1);
                for (int i = 0; i < 90; i++) // until his clothes hang still
                {
                    f.At = i / 60.0;
                    puppet.Pose(f, 1 / 60f, models);
                }
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true); // Unity bends a skin once a frame, and here no frame ever passes
                var stood = new GameObject("Stood", typeof(MeshFilter), typeof(MeshRenderer));
                stood.GetComponent<MeshFilter>().sharedMesh = mesh;
                var r = stood.GetComponent<MeshRenderer>();
                r.sharedMaterials = cloth;
                skin.GetPropertyBlock(block);
                r.SetPropertyBlock(block);
                stood.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                stood.transform.localScale = skin.transform.lossyScale;
                skin.forceRenderingOff = true;
                var head = home.GetComponentsInChildren<Transform>().First(t => t.name == "head").position;
                var ahead = home.GetChild(0).forward;
                for (int v = 0; v < views.Length; v++)
                {
                    var view = views[v];
                    var at = view.Near ? head + Vector3.up * view.High : Vector3.up * view.High;
                    var way = Quaternion.Euler(0, view.Turn, 0) * ahead;
                    c.orthographicSize = view.Tall / 2;
                    c.transform.SetPositionAndRotation(at + way * 8, Quaternion.LookRotation(-way));
                    c.Render();
                    Graphics.Blit(film, small);
                    RenderTexture.active = small;
                    sheet.ReadPixels(new Rect(0, 0, Wide, High), Wide * (n % across * views.Length + v), High * (rows - 1 - n / across));
                    RenderTexture.active = null;
                }
                puppet.Dispose();
                UnityEngine.Object.DestroyImmediate(home.gameObject);
                UnityEngine.Object.DestroyImmediate(stood);
                UnityEngine.Object.DestroyImmediate(mesh);
                one.Dispose();
            }
            sheet.Apply();
            File.WriteAllBytes(file, sheet.EncodeToPNG());
            c.targetTexture = null;
            film.Release();
            small.Release();
            UnityEngine.Object.DestroyImmediate(c.gameObject);
            Debug.Log($"[Frames] {file}: {people.Count} people, {watch.ElapsedMilliseconds / people.Count} ms to put one together");
        }
    }
}
