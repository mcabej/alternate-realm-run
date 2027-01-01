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
    /// Takes a close look at everybody's hands. A weapon may sit right in one pose and float beside the fist in the next, and from the game's own camera you only see that something is off.
    /// This plays the real game (the rules, Look and Puppet) and takes pictures at the moments that matter: all of him from behind, the front and the side, and his fist from the back of the hand, the
    /// palm and the knuckles. From the menu, or in batch mode with -who "Hero,Cast/Ivory" -arms "Sword,Hammer" -foes "King,Blade" -frames C:/where/the/pictures/go.
    /// </summary>
    static class Holds
    {
        const int Size = 200;
        const double Dt = 1 / 60.0;

        [MenuItem("Realm Run/Lay out how everybody holds things")]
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
            foreach (var w in Said("-arms", "Sword").Split(','))
                if (who != "-")
                    using (var p = new Studio(who, Path.Combine(folder, who.Split('/').Last() + " holds " + w + ".png"), 26))
                        Hero(p, (Weapon)Enum.Parse(typeof(Weapon), w));
            foreach (var kind in Said("-foes", "-").Split(','))
                if (kind != "-")
                    using (var p = new Studio(kind == "Goon" ? "Grunt" : kind, Path.Combine(folder, kind + " holds.png"), 22))
                        Foe(p, foes[kind]);
        }

        static Run Empty(Weapon w, out Arena stop)
        {
            var s = new Run(0, w, 7);
            stop = s.Course.Items.OfType<Arena>().Last();
            stop.Foes = new List<Foe> { new Blade(0, 3, 500) };
            stop.Boss = true; // with him down he has won
            stop.More = new List<FoeMaker>();
            foreach (var i in s.Course.Items)
                if (i != stop)
                    i.Done = true;
            s.Course.Pits.Clear();
            s.Course.Decks.Clear();
            return s;
        }

        static void Hero(Studio p, Weapon w)
        {
            var s = Empty(w, out var stop);
            var look = new Look(() => 0.5);
            Figure Me() => look.Cast.First(f => f.Role == Roles.Hero);
            void Go(double t, bool rules = true)
            {
                for (int n = (int)Math.Round(t / Dt); n > 0; n--)
                {
                    if (rules)
                    {
                        s.Step(Dt);
                        foreach (var e in s.Moment.Events)
                            look.Seen(s, e);
                        s.Moment.Events.Clear();
                    }
                    look.Draw(s, Dt);
                    p.Pose(Me(), (float)Dt);
                }
            }
            void Shots(int n, double apart, bool rules = true)
            {
                for (int i = 0; i < n; i++)
                {
                    Go(apart, rules);
                    p.Take(Me());
                }
            }
            Go(1);
            Shots(4, 0.1);
            s.Jump();
            Go(0.15);
            Shots(1, 0.1);
            Go(1);
            s.Slide();
            Go(0.1);
            Shots(1, 0.15);
            Go(1);
            look.Seen(
                s,
                new GameEvent
                {
                    Kind = EventKind.Cut,
                    X = s.You.X + 0.5,
                    Z = s.You.D + 1,
                }
            );
            Shots(2, 0.083);
            Go(1);
            look.Seen(
                s,
                new GameEvent
                {
                    Kind = EventKind.Cut,
                    X = s.You.X - 0.5,
                    Z = s.You.D + 1,
                }
            );
            Shots(2, 0.083);
            Go(0.5);
            s.You.D = stop.D - 0.05;
            for (int i = 0; i < 90 && (s.Fight == null || i < 50); i++)
                Go(Dt);
            Go(0.1, false);
            Shots(2, 0.2, false);
            foreach (char way in "lrud")
            {
                look.Seen(
                    s,
                    new GameEvent
                    {
                        Kind = EventKind.Slash,
                        Way = way,
                        X = s.You.X,
                        Y = 1.2,
                        Z = 1,
                    }
                );
                Shots(2, 0.083, false);
                Go(0.7, false);
            }
            // he parries one that is really fighting him
            for (int n = 0, met = 0; n < 3000 && met < 2; n++)
            {
                var a = s.Fight?.Attack;
                s.Health.Lives = 50;
                if (a != null && a.Now.Kind == BlowKind.Cut && a.Left < 0.03)
                    s.Tap();
                Go(Dt);
                if (s.Moment.Events.Count == 0 && Me().Aimed > 0)
                {
                    met++;
                    Shots(1, 0.034);
                    Shots(1, 0.25);
                    Go(0.6);
                }
            }
            // and once he has won
            for (int n = 0; n < 3000 && s.Mode != Mode.Win; n++)
            {
                s.Health.Lives = 50;
                foreach (var e in s.Fight.Foes)
                    (e.Hp, e.Guard) = (Math.Min(e.Hp, 0.01), Math.Min(e.Guard, 0.01));
                if (n % 20 == 0)
                    s.Tap();
                if (n % 20 == 10)
                    s.Flick('l');
                Go(Dt);
            }
            Shots(2, 0.9);
        }

        static readonly Dictionary<string, FoeMaker> foes = new Dictionary<string, FoeMaker>
        {
            [nameof(Goon)] = (x, z, tough, hardy) => new Goon(x, z, tough, hardy),
            [nameof(Blade)] = (x, z, tough, hardy) => new Blade(x, z, tough, hardy),
            [nameof(Twin)] = (x, z, tough, hardy) => new Twin(x, z, tough, hardy),
            [nameof(Brute)] = (x, z, tough, hardy) => new Brute(x, z, tough, hardy),
            [nameof(King)] = (x, z, tough, hardy) => new King(x, z, tough, hardy),
        };

        static void Foe(Studio p, FoeMaker made)
        {
            var s = Empty(Weapon.Sword, out var stop);
            stop.Foes = new List<Foe> { made(0, 3, 50) };
            stop.More = new List<FoeMaker>();
            s.You.D = stop.D - 0.05;
            var look = new Look(() => 0.5);
            int shot = 0;
            for (int n = 0; shot < 22 && n < 3000; n++)
            {
                s.Health.Lives = 50;
                s.Step(Dt);
                foreach (var e in s.Moment.Events)
                    look.Seen(s, e);
                s.Moment.Events.Clear();
                look.Draw(s, Dt);
                var f = look.Cast.FirstOrDefault(c => c.Role != Roles.Hero);
                if (f == null)
                    continue;
                p.Pose(f, (float)Dt);
                if (n % 14 == 13)
                {
                    p.Take(f);
                    shot++;
                }
            }
        }

        /// <summary>One of them in front of a grey wall, and a sheet that fills up from left to right.</summary>
        sealed class Studio : IDisposable
        {
            readonly Camera c;
            readonly RenderTexture film,
                small;
            readonly ModelDrawer models;
            readonly Transform home;
            readonly Pen pen = new Pen();
            readonly Puppet puppet;
            readonly SkinnedMeshRenderer skin;
            readonly GameObject stood;
            readonly Mesh mesh = new Mesh();
            readonly Texture2D sheet;
            readonly string file;
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            Transform[] bonesOf;
            int shot;
            const int Rows = 6;
            readonly List<string> bent = new List<string>();

            public Studio(string who, string file, int across)
            {
                this.file = file;
                c = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
                c.orthographic = true;
                c.aspect = 1;
                c.nearClipPlane = 0.01f;
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = new Color(0.36f, 0.36f, 0.42f);
                c.allowHDR = false;
                c.enabled = false;
                film = new RenderTexture(Size * 2, Size * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                small = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32);
                c.targetTexture = film;
                models = new ModelDrawer(c);
                home = new GameObject("Cast").transform;
                var m = new Material(Resources.Load<Material>("Figure"))
                {
                    mainTexture = Resources.Load<Texture2D>("Textures/" + who),
                    enableInstancing = false,
                };
                m.SetColor("_Shade", new Color(0.96f, 0.98f, 1.08f));
                m.SetFloat("_Fire", 0.45f);
                m.SetVector("_FogRange", new Vector4(900, 1000));
                m.SetVector("_Torch", new Vector4(50, 50, 10));
                puppet = new Puppet(
                    Realms.All.SelectMany(r => r.Cast).FirstOrDefault(r => r.Name == who) ?? Roles.Hero,
                    who,
                    new[] { m },
                    home
                );
                skin = home.GetComponentInChildren<SkinnedMeshRenderer>();
                skin.forceRenderingOff = true;
                stood = new GameObject("Stood", typeof(MeshFilter), typeof(MeshRenderer));
                stood.GetComponent<MeshFilter>().sharedMesh = mesh;
                stood.GetComponent<MeshRenderer>().sharedMaterial = m;
                sheet = new Texture2D(Size * across, Size * Rows, TextureFormat.RGB24, false);
            }

            public void Pose(Figure f, float dt)
            {
                models.Forget();
                f.Hidden = false;
                f.TrailLeft = f.TrailRight = false;
                if (dt <= 0)
                {
                    puppet.Pose(f, dt, models);
                    return;
                }
                watch.Restart();
                puppet.Pose(f, dt, models);
                watch.Stop();
                frames++;
                if (frames > 20)
                    Weigh(f, dt);
            }

            // What the eye forgives and the player feels: every frame is measured, not only those that get a picture
            readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
            int frames;
            double cost,
                slid,
                standing;
            float thumb,
                palm,
                off,
                turn,
                low = 9,
                high,
                still;
            readonly Vector3[] balls = new Vector3[2];
            readonly bool[] stands = new bool[2];
            Quaternion lastBlade;
            bool drawn;
            string worst = "";

            void Weigh(Figure f, float dt)
            {
                cost += watch.Elapsed.TotalMilliseconds;
                if (f.Aimed > 0)
                {
                    if (!meeting)
                        gaps.Add("|");
                    gaps.Add(GapOf(f).ToString("0"));
                }
                meeting = f.Aimed > 0;
                var main = puppet.FistOf(false);
                var other = puppet.FistOf(true);
                bool two = f.Grip > 0.99;
                if (two)
                    off = Mathf.Max(off, Mathf.Abs(Vector3.Distance(main.at, other.at)));
                if (f.Right != null || f.Left != null)
                {
                    float t = Mathf.Max(Mathf.Abs(main.thumb), two ? Mathf.Abs(other.thumb) : 0),
                        p = Mathf.Max(Mathf.Abs(main.palm), two ? Mathf.Abs(other.palm) : 0);
                    if (Mathf.Max(t, p) > Mathf.Max(thumb, palm))
                        worst = f.Move + (f.Arms != null ? "+" + f.Arms : "") + " at " + f.At.ToString("0.00");
                    thumb = Mathf.Max(thumb, t);
                    palm = Mathf.Max(palm, p);
                }
                if (drawn)
                    turn = Mathf.Max(turn, Vector3.Angle(lastBlade * Vector3.down, puppet.Drawn * Vector3.down));
                lastBlade = puppet.Drawn;
                drawn = true;
                for (int i = 0; i < 2; i++)
                {
                    var s = puppet.SoleOf(i == 0);
                    bool on = s.stands && f.Planted;
                    if (on && stands[i])
                    {
                        slid += Vector3.ProjectOnPlane(s.ball - balls[i], Vector3.up).magnitude;
                        standing += dt;
                        low = Mathf.Min(low, Mathf.Min(s.ball.y, s.heel.y) - (float)f.Floor);
                        high = Mathf.Max(high, s.ball.y - (float)f.Floor);
                    }
                    stands[i] = on;
                    balls[i] = s.ball;
                }
            }

            // how far his blade is from where it meets theirs, in cm, for each frame of that as the player sees it
            readonly List<string> gaps = new List<string>();
            bool meeting;

            float GapOf(Figure f)
            {
                var (fist, blade, _, _, _) = puppet.FistOf(f.Other);
                return Vector3.Cross(new Vector3((float)f.Through.X, (float)f.Through.Y, -(float)f.Through.Z) - fist, blade).magnitude
                    * 100;
            }

            string Sums =>
                $"\n[Frames]   {frames} frames: wrist at most {thumb:0} sideways {palm:0} to the palm ({worst}), hands apart at most {off * 100:0} cm, blade turns at most {turn:0} a frame, a standing foot slides {(standing > 0 ? slid / standing : 0):0.000} m/s, ball {low * 100:0.0} to {high * 100:0.0} cm over the floor, paused it moves {still * 1000:0.000} mm, {cost / Math.Max(1, frames - 20):0.000} ms each, blades apart when they meet {string.Join(" ", gaps)}";

            public void Take(Figure f)
            {
                if ((shot + 1) * Size > sheet.width)
                    return;
                var were = Array.ConvertAll(bonesOf ?? (bonesOf = skin.bones), b => b.position);
                Pose(f, 0);
                for (int i = 0; i < were.Length; i++)
                    still = Mathf.Max(still, (were[i] - bonesOf[i].position).magnitude);
                skin.BakeMesh(mesh, true);
                mesh.RecalculateBounds();
                stood.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                stood.transform.localScale = skin.transform.lossyScale;
                skin.GetPropertyBlock(block);
                stood.GetComponent<MeshRenderer>().SetPropertyBlock(block);
                var body = ToUnity.Place(f.Body);
                var at = (Vector3)body.GetColumn(3) + Vector3.up * (1.05f * (float)f.Size);
                var ahead = f.Away ? Vector3.forward : Vector3.back;
                var (fist, blade, knuckles, toThumb, toPalm) = puppet.FistOf(false);
                var other = puppet.FistOf(true);
                bent.Add(
                    (f.Aimed > 0 ? $"[meets within {GapOf(f):0} cm] " : "")
                        + $"{toThumb:0}/{toPalm:0}"
                        + (f.Grip > 0 ? $"({other.thumb:0}/{other.palm:0}, {Vector3.Distance(fist, other.at) * 100:0}cm)" : "")
                );
                var back = Vector3.Cross(blade, knuckles);
                var views = new (Vector3 from, Vector3 up, Vector3 to, float size)[]
                {
                    (-ahead + Vector3.up * 0.55f, Vector3.up, at, 1.5f),
                    (ahead, Vector3.up, at, 1.5f),
                    (Vector3.Cross(Vector3.up, ahead), Vector3.up, at, 1.5f),
                    (back, blade, fist, 0.2f),
                    (-back, blade, fist, 0.2f),
                    (knuckles, blade, fist, 0.2f),
                };
                for (int v = 0; v < Rows; v++)
                {
                    if (v > 0)
                        Pose(f, 0);
                    var d = views[v].from.normalized;
                    float far = views[v].size > 1 ? 8 : 0.45f;
                    c.orthographicSize = views[v].size * (float)f.Size;
                    c.farClipPlane = far * 2.5f;
                    c.transform.SetPositionAndRotation(views[v].to + d * far, Quaternion.LookRotation(-d, views[v].up));
                    models.Draw(pen);
                    c.Render();
                    Graphics.Blit(film, small);
                    RenderTexture.active = small;
                    sheet.ReadPixels(new Rect(0, 0, Size, Size), Size * shot, Size * (Rows - 1 - v));
                    RenderTexture.active = null;
                }
                shot++;
            }

            public void Dispose()
            {
                sheet.Apply();
                File.WriteAllBytes(file, sheet.EncodeToPNG());
                c.targetTexture = null;
                film.Release();
                small.Release();
                puppet.Dispose();
                foreach (var o in new[] { home.gameObject, stood, c.gameObject })
                    UnityEngine.Object.DestroyImmediate(o);
                Debug.Log("[Frames] " + Path.GetFileName(file) + " wrist to the thumb/to the palm: " + string.Join(" ", bent) + Sums);
            }
        }
    }
}
