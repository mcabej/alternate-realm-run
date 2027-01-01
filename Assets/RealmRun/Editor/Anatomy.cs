using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RealmRun
{
    /// <summary>
    /// Plays whole runs, with everybody in them, and holds every joint of every one of them against what a human's can do, sixty times a second. A knee that
    /// folds forward for two frames is not in any still, and the player sees it all the same. From the menu, or in batch mode with -who "Hero,Cast/Ivory"
    /// -arms "Sword,Hammer" -gates "0,3". The ranges are those doctors measure (AAOS), with some room on top: these people fight, and where a joint
    /// starts is judged from the model's own bones. What is over one is logged with the clip and the moment, so it can be looked up.
    /// </summary>
    static class Anatomy
    {
        const double Dt = 1 / 60.0;

        [MenuItem("Realm Run/Check everybody's joints")]
        public static void All()
        {
            string Said(string flag, string other)
            {
                var a = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(a, flag);
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : other;
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var c = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            var models = new ModelDrawer(c);
            var notes = new SortedDictionary<string, Note>(StringComparer.Ordinal);
            string first = null;
            foreach (var who in Said("-who", "Hero,Cast/Ivory,Cast/Knight,Cast/Giant,Cast/Frost,Cast/Ember,Cast/Night").Split(','))
            foreach (var w in Said("-arms", "Sword,Hammer,Hook").Split(','))
            foreach (var g in Said("-gates", "3").Split(','))
                Play(
                    who,
                    (Weapon)Enum.Parse(typeof(Weapon), w),
                    int.Parse(g),
                    models,
                    notes,
                    who == (first ?? (first = who)) && Said("-foes", "yes") != "no"
                ); // the enemies do the same whoever he is, so once is enough for them
            // the frames that led to the worst one
            foreach (var j in Said("-trace", "").Replace('_', ' ').Split(';'))
                if (notes.TryGetValue(j, out var n) && n.Around != null)
                    Debug.Log("[Joints] trace " + j + "\n" + string.Join("\n", n.Around.Select(x => "[Joints]   " + x)));
            int bad = 0;
            foreach (var n in notes)
            {
                bool over = n.Value.Over > 0;
                if (over)
                    bad++;
                Debug.Log(
                    $"[Joints] {(over ? "OVER" : "fine")} {n.Key}: {n.Value.Low:0} to {n.Value.High:0}"
                        + (
                            over
                                ? $", over in {n.Value.Over} of {n.Value.Frames} frames, {n.Value.Longest} in a row, worst by {n.Value.Most:0} in {n.Value.Where}"
                                : ""
                        )
                );
            }
            Debug.Log($"[Joints] {notes.Count} joints measured, {bad} go too far somewhere");
            UnityEngine.Object.DestroyImmediate(c.gameObject);
        }

        sealed class Note
        {
            public readonly (string half, float v, string when)[] Row12 = new (string, float, string)[24];
            public string[] Around;
            public int Frames,
                Over,
                Longest;
            public float Low = 999,
                High = -999,
                Most;
            public string Where = "";
        }

        static void Play(string hero, Weapon w, int gate, ModelDrawer models, SortedDictionary<string, Note> notes, bool foes)
        {
            var s = new Run(gate, w, 7);
            var look = new Look(() => 0.5);
            var home = new GameObject("Cast").transform;
            var on = new Dictionary<object, (Puppet puppet, Skeleton bones)>();
            var spare = new Dictionary<string, Stack<(Puppet, Skeleton)>>();
            var dice = new System.Random(5);
            Blow seen = null;
            double clock = 0,
                flick = 0,
                tap = 0;
            string keys = "";
            Combo combo = null;
            bool wrong = false;
            while (s.Active && clock < 150)
            {
                s.Lives = 50;
                var fight = s.Fight; // somebody who does everything there is to do, and not all of it well
                if (fight == null)
                {
                    var next = s
                        .Items.Skip(s.First)
                        .FirstOrDefault(i => !i.Done && i.D > s.D + 1 && i.D < s.D + 14 && i.Kind != ItemKind.Arena);
                    if (next != null)
                        s.TargetX += Math.Max(-0.2, Math.Min(0.2, next.X - s.TargetX));
                    if (s.Incoming != null && s.Incoming.Due < 0.05 && dice.NextDouble() < 0.3)
                        s.Tap();
                    if (dice.NextDouble() < 0.012)
                        s.Jump();
                    if (dice.NextDouble() < 0.012)
                        s.Slide();
                }
                else if (fight.Done == 0)
                {
                    var a = fight.Attack;
                    var b = a?.Now;
                    if (fight.Combo != combo)
                    {
                        combo = fight.Combo;
                        keys = "ddullr";
                        flick = clock + 0.5;
                    }
                    if (combo != null)
                    {
                        if (keys != "" && clock >= flick)
                        {
                            s.Flick(keys[0]);
                            keys = keys.Substring(1);
                            flick = clock + FightTuning.BeatTime;
                        }
                    }
                    else if (
                        b != null
                        && b != seen
                        && a.Left
                            < (
                                b.Kind == BlowKind.Cut ? 0.05
                                : b.Kind == BlowKind.Slam ? 0.42
                                : 0.2
                            )
                    )
                    {
                        seen = b;
                        wrong = dice.NextDouble() < 0.3;
                        if (!wrong)
                        {
                            if (b.Kind == BlowKind.Cut)
                                s.Tap();
                            else if (b.Kind == BlowKind.Low)
                                s.Jump();
                            else if (b.Kind == BlowKind.High)
                                s.Slide();
                            else
                                s.TargetX = a.Aim + (a.Aim > 0 ? -1.7 : 1.7);
                        }
                    }
                    else if (b == null)
                    {
                        s.TargetX = 0;
                        if (clock > tap)
                        {
                            tap = clock + 0.3 + dice.NextDouble() * 0.5;
                            s.Tap();
                        }
                    }
                }
                s.Step(Dt);
                clock += Dt;
                foreach (var e in s.Events)
                    look.Seen(s, e);
                s.Events.Clear();
                look.Draw(s, Dt);
                models.Forget();
                var here = new HashSet<object>();
                foreach (var f in look.Cast)
                {
                    if (f.Role != Role.Hero && !foes)
                        continue;
                    string model = f.Role == Role.Hero ? hero : f.Role.ToString();
                    here.Add(f.Who);
                    if (!on.TryGetValue(f.Who, out var p))
                    {
                        p = spare.TryGetValue(model, out var pile) && pile.Count > 0 ? pile.Pop() : Make(f.Role, model, home);
                        p.puppet.Show(true);
                        p.bones.Fresh();
                        on[f.Who] = p;
                    }
                    p.puppet.Pose(f, (float)Dt, models);
                    if (!(f.Role == Role.Hero && s.Mode == Mode.Lose))
                        p.bones.Measure(p.puppet, f, model.Replace("Cast/", ""), notes);
                }
                foreach (var gone in on.Keys.Where(k => !here.Contains(k)).ToList())
                {
                    var p = on[gone];
                    p.puppet.Show(false);
                    if (!spare.TryGetValue(p.puppet.Model, out var pile))
                        spare[p.puppet.Model] = pile = new Stack<(Puppet, Skeleton)>();
                    pile.Push(p);
                    on.Remove(gone);
                }
            }
            foreach (var p in on.Values)
                p.puppet.Dispose();
            foreach (var pile in spare.Values)
            foreach (var (p, _) in pile)
                p.Dispose();
            UnityEngine.Object.DestroyImmediate(home.gameObject);
        }

        static (Puppet puppet, Skeleton bones) Make(Role role, string model, Transform home)
        {
            var m = Resources.Load<Material>("Figure");
            int n = home.childCount;
            var p = new Puppet(role, model, new[] { m }, home);
            return (p, new Skeleton(Resources.Load<GameObject>("Models/" + model), home.GetChild(n)));
        }

        /// <summary>The joints of one of them, each as a doctor would give it: from how he stands with his arms down, seen from the bone above it.</summary>
        sealed class Skeleton
        {
            sealed class Bone
            {
                public Transform T;
                public Quaternion Rest;
                public Vector3 At;
            }

            // mine: his notes by joint, since looking them up by a long name took longer than all the rest
            readonly Dictionary<string, Bone> b = new Dictionary<string, Bone>();
            readonly Vector3 ahead,
                left;
            readonly Dictionary<string, Quaternion> last = new Dictionary<string, Quaternion>();
            readonly Dictionary<(string, string), int> rows = new Dictionary<(string, string), int>();
            readonly Dictionary<string, Note> mine = new Dictionary<string, Note>();

            public Skeleton(GameObject model, Transform body)
            {
                var made = UnityEngine.Object.Instantiate(model);
                made.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var mine = new Dictionary<string, Transform>();
                foreach (var t in body.GetComponentsInChildren<Transform>(true))
                    mine[t.name] = t;
                foreach (var t in made.GetComponentsInChildren<Transform>(true))
                    if (mine.TryGetValue(t.name, out var m))
                        b[t.name] = new Bone
                        {
                            T = m,
                            Rest = t.rotation,
                            At = t.position,
                        };
                left = b["thighL"].At - b["thighR"].At;
                left.y = 0;
                left.Normalize();
                ahead = Vector3.Cross(Vector3.up, left);
                UnityEngine.Object.DestroyImmediate(made);
            }

            public void Fresh()
            {
                last.Clear();
                did = "";
                was = "";
            }

            // what he did before this, and how many frames ago it ended
            string did = "",
                was = "";
            int since;

            Quaternion Turned(string n) => b[n].T.rotation * Quaternion.Inverse(b[n].Rest);

            Quaternion From(string above, string n) => Quaternion.Inverse(Turned(above)) * Turned(n);

            Vector3 Way(string from, string to) => (b[to].At - b[from].At).normalized; // as he was made

            static float Twist(Quaternion q, Vector3 axis) =>
                Mathf.DeltaAngle(0, 2 * Mathf.Atan2(q.x * axis.x + q.y * axis.y + q.z * axis.z, q.w) * Mathf.Rad2Deg);

            static float Lean(Vector3 v, Vector3 to) => Mathf.Asin(Mathf.Clamp(Vector3.Dot(v.normalized, to), -1, 1)) * Mathf.Rad2Deg;

            public void Measure(Puppet p, Figure f, string who, SortedDictionary<string, Note> notes)
            {
                string when =
                    $"{f.Move}@{f.At:0.00}"
                    + (f.Arms != Clip.None ? $"+{f.Arms}@{f.ArmsAt:0.00}" : "")
                    + (f.Aimed > 0 ? " meeting" : "")
                    + (f.Right != Part.None ? " " + f.Right : "");
                string does = f.Move + (f.Arms != Clip.None ? "+" + f.Arms : "");
                if (does != did)
                {
                    was = did;
                    did = does;
                    since = 0;
                }
                else
                    since++;
                if (since < 30 && was != "")
                    when += $" ({since} after {was})";
                string half = "";
                void Say(string joint, float v, float low, float high)
                {
                    if (!mine.TryGetValue(joint, out var n))
                    {
                        string name = who + " " + joint;
                        if (!notes.TryGetValue(name, out n))
                            notes[name] = n = new Note();
                        mine[joint] = n;
                    }
                    var key = (joint, half);
                    n.Frames++;
                    n.Low = Mathf.Min(n.Low, v);
                    n.High = Mathf.Max(n.High, v);
                    float over = Mathf.Max(low - v, v - high);
                    n.Row12[(n.Frames - 1) % 24] = (half, v, when);
                    rows.TryGetValue(key, out int row);
                    if (over <= 0)
                    {
                        rows[key] = 0;
                        return;
                    }
                    n.Over++;
                    rows[key] = ++row;
                    n.Longest = Mathf.Max(n.Longest, row);
                    if (over > n.Most)
                    {
                        n.Most = over;
                        n.Where = when;
                        n.Around = Enumerable
                            .Range(n.Frames, 24)
                            .Select(i => n.Row12[i % 24])
                            .Where(x => x.when != null && x.half == half)
                            .Select(x => $"{x.half} {x.v:0} {x.when}")
                            .ToArray();
                    }
                }
                foreach (var side in new[] { "L", "R" })
                {
                    string arm = "arm" + side,
                        fore = "fore" + side,
                        hand = "hand" + side,
                        thigh = "thigh" + side,
                        shin = "shin" + side,
                        foot = "foot" + side;
                    Vector3 outward = side == "L" ? left : -left;
                    half = side;
                    // Elbow: a hinge. It folds toward the pit of the elbow, which looks ahead when his arms hang down
                    Vector3 a0 = Way(arm, fore),
                        f0 = Way(fore, hand);
                    var bend = From(arm, fore);
                    Vector3 now = bend * f0;
                    float folds = Vector3.Angle(a0, now);
                    Say("elbow folds", folds, -1, 155);
                    Vector3 pit = Vector3.ProjectOnPlane(ahead, a0),
                        goes = Vector3.ProjectOnPlane(now, a0);
                    float aside = Vector3.SignedAngle(pit, goes, a0) * (side == "L" ? 1 : -1);
                    if (folds > 25)
                        Say("elbow folds aside", aside, -60, 60);
                    float turned = Twist(Quaternion.Inverse(Quaternion.FromToRotation(f0, now)) * bend, f0) + Twist(From(fore, hand), f0);
                    Say("forearm turns", Mathf.DeltaAngle(0, turned) * (side == "L" ? 1 : -1), -110, 110);
                    // Shoulder: where the upper arm points, seen from his chest, and how it is rolled
                    Vector3 up = Quaternion.Inverse(Turned("chest")) * (b[fore].T.position - b[arm].T.position);
                    float behind = -Lean(up, ahead),
                        across = -Lean(up, outward);
                    Say("upper arm behind him", behind, -91, 70);
                    Say("upper arm across him", across, -91, behind > 15 ? 30 : 60);
                    Say(
                        "upper arm rolls",
                        Twist(Quaternion.Inverse(Quaternion.FromToRotation(a0, up)) * From("chest", arm), a0) * (side == "L" ? 1 : -1),
                        -110,
                        110
                    );
                    var (_, _, _, thumb, palm) = p.FistOf(side == "L");
                    Say("wrist to the thumb", thumb, -50, 30);
                    Say("wrist to the palm", palm, -75, 80);
                    // Hip, knee and ankle
                    Vector3 t0 = Way(thigh, shin),
                        s0 = Way(shin, foot),
                        leg = Quaternion.Inverse(Turned("hips")) * (b[shin].T.position - b[thigh].T.position);
                    float raised = Mathf.Atan2(Vector3.Dot(leg, ahead), -leg.y) * Mathf.Rad2Deg;
                    if (Mathf.Abs(Lean(leg, outward)) < 60)
                        Say("thigh raised", raised, -50, 145);
                    Say("thigh out to the side", Lean(leg, outward), -40, 70);
                    var knee = From(thigh, shin);
                    now = knee * s0;
                    folds = Vector3.Angle(t0, now);
                    Say("knee folds", folds, -1, 155);
                    if (folds > 25)
                        Say(
                            "knee folds aside",
                            Vector3.SignedAngle(Vector3.ProjectOnPlane(-ahead, t0), Vector3.ProjectOnPlane(now, t0), t0)
                                * (side == "L" ? 1 : -1),
                            -45,
                            45
                        );
                    var toes = From(shin, foot) * ahead;
                    Say("toes up", 90 - Vector3.Angle(toes, -s0), -75, 45);
                    if (Mathf.Abs(Mathf.DeltaAngle(0, 90 - Vector3.Angle(toes, -s0))) < 60)
                        Say(
                            "foot turns on the shin",
                            Vector3.SignedAngle(Vector3.ProjectOnPlane(ahead, s0), Vector3.ProjectOnPlane(toes, s0), s0),
                            -50,
                            50
                        );
                }
                var neck = From("chest", "head");
                Say("head turns", Twist(neck, Vector3.up), -90, 90);
                Say("head bends", Vector3.Angle(Vector3.up, neck * Vector3.up), -1, 75);
                var back = From("hips", "chest");
                Say("back turns", Twist(back, Vector3.up), -65, 65);
                Say("back bends", Vector3.Angle(Vector3.up, back * Vector3.up), -1, 85);
                foreach (
                    var (above, n) in new[]
                    {
                        ("chest", "armL"),
                        ("chest", "armR"),
                        ("armL", "foreL"),
                        ("armR", "foreR"),
                        ("foreL", "handL"),
                        ("foreR", "handR"),
                        ("hips", "thighL"),
                        ("hips", "thighR"),
                        ("thighL", "shinL"),
                        ("thighR", "shinR"),
                        ("hips", "chest"),
                        ("chest", "head"),
                    }
                )
                {
                    half =
                        n.EndsWith("L") ? "L"
                        : n.EndsWith("R") ? "R"
                        : "";
                    var q = From(above, n);
                    if (last.TryGetValue(n, out var old))
                        Say("jumps in a frame, " + n.TrimEnd('L', 'R'), Quaternion.Angle(old, q), -1, 75);
                    last[n] = q;
                }
            }
        }
    }
}
