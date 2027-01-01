using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Reads the models, pictures and sounds in Resources the way the game wants them, so nobody has to set them by hand.</summary>
    sealed class ArtImport : AssetPostprocessor
    {
        public override uint GetVersion() => 20; // one more, and everything is read again

        bool Ours(string folder) => assetPath.StartsWith("Assets/RealmRun/Resources/" + folder);

        void OnPreprocessAnimation()
        {
            var m = (ModelImporter)assetImporter;
            if (Ours("Moves"))
                PeoplesClips(m);
            else if (Ours("Models"))
                m.clipAnimations = System.Array.ConvertAll(m.defaultClipAnimations, Named);
        }

        static ModelImporterClipAnimation Named(ModelImporterClipAnimation c)
        {
            c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
            c.loopTime = false;
            return c;
        }

        // As a Humanoid they fit every character. The game says where he goes and which way he faces, so none of that may come out of a clip
        static void PeoplesClips(ModelImporter m)
        {
            var clips = new List<ModelImporterClipAnimation>(m.defaultClipAnimations);
            clips.RemoveAll(c => c.takeName.EndsWith("T-pose")); // only there for Unity to measure the others against
            foreach (var c in clips)
            {
                Named(c);
                c.lockRootRotation =
                    c.lockRootHeightY =
                    c.lockRootPositionXZ =
                    c.keepOriginalOrientation =
                    c.keepOriginalPositionY =
                    c.keepOriginalPositionXZ =
                        true;
            }
            m.clipAnimations = clips.ToArray();
        }

        void OnPreprocessModel()
        {
            if (Ours("Moves"))
            {
                var a = (ModelImporter)assetImporter;
                a.animationType = ModelImporterAnimationType.Human;
                a.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                a.importAnimation = true;
                a.animationCompression = ModelImporterAnimationCompression.Optimal;
                a.animationRotationError = 0.2f;
                a.materialImportMode = ModelImporterMaterialImportMode.None;
                a.importCameras = a.importLights = a.importBlendShapes = false;
                return;
            }
            if (!Ours("Models"))
                return;
            var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            bool parts = Ours("Models/Parts/"); // they have no skeleton
            m.importAnimation = !parts; // a creature brings its own clips. People share theirs, so they have none
            m.animationCompression = ModelImporterAnimationCompression.Optimal;
            m.animationRotationError = 0.2f;
            m.importCameras = m.importLights = m.importBlendShapes = false;
            m.animationType = parts ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic;
            m.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            m.optimizeGameObjects = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
            m.isReadable = false;
            m.meshCompression = ModelImporterMeshCompression.Low;
            m.optimizeMeshPolygons = m.optimizeMeshVertices = true;
        }

        // Where a hilt lies in the fists of those who came without that in their skeleton (the line-up's are made in Art/Cast/hand.py): how far along the hand from the wrist, how deep in the palm, both in metres,
        // and how far the blade leans toward the fingers. Tried out on each of them with what he really holds
        static readonly Dictionary<string, (float along, float palm, float lean)> seats = new Dictionary<string, (float, float, float)>
        {
            ["Hero"] = (0.121f, 0.003f, 8),
            ["Grunt"] = (0.080f, 0.022f, 0),
            ["Shieldman"] = (0.070f, 0.020f, 0),
            ["Lancer"] = (0.048f, 0.022f, 0),
            ["Blade"] = (0.072f, 0.020f, 0),
            ["Twin"] = (0.085f, 0.022f, 0),
            ["Brute"] = (0.105f, 0.028f, 5),
            ["King"] = (0.100f, 0.022f, 0),
        };

        void OnPostprocessModel(GameObject body)
        {
            if (!Ours("Models"))
                return;
            var named = new Dictionary<string, Transform>();
            foreach (var b in body.GetComponentsInChildren<Transform>())
                named[b.name] = b;
            if (!named.ContainsKey("handR"))
                return;
            Rings(body, named);
            if (named.ContainsKey("hiltR"))
                return;
            var (far, deep, lean) = seats.TryGetValue(body.name, out var seat) ? seat : (0.08f, 0.02f, 0f);
            Vector3 left = named["thighL"].position - named["thighR"].position;
            left.y = 0;
            var forward = Vector3.Cross(Vector3.up, left.normalized);
            foreach (var s in "LR")
            {
                var hand = named["hand" + s];
                Vector3 along = (named["grip" + s].position - hand.position).normalized,
                    thumb = Vector3.ProjectOnPlane(forward, along).normalized,
                    palm = Vector3.Cross(along, thumb);
                if (Vector3.Dot(palm, named["hips"].position - hand.position) < 0)
                    palm = -palm;
                var hilt = new GameObject("hilt" + s).transform;
                hilt.SetParent(hand, false);
                hilt.position = hand.position + along * far + palm * deep;
                var tip = new GameObject("tip" + s).transform;
                tip.SetParent(hand, false);
                tip.position = hilt.position + (thumb * Mathf.Cos(lean * Mathf.Deg2Rad) + along * Mathf.Sin(lean * Mathf.Deg2Rad)) * 0.1f;
                if (seats.ContainsKey(body.name) && body.name != "Hero")
                    Curl(body, hand, hilt.position, along, palm);
            }
        }

        // How big he is round his middle, clothes and armour and all, at a few heights. Each ring is one spot that lies as far to the side as he is wide there and as far ahead as he is deep (Girth)
        static void Rings(GameObject body, Dictionary<string, Transform> named)
        {
            Vector3 left = named["thighL"].position - named["thighR"].position,
                low = named["hips"].position,
                high = named["neck"].position;
            left.y = 0;
            left.Normalize();
            var forward = Vector3.Cross(Vector3.up, left);
            var spots = new List<Vector3>(); // to the side, up from hips to neck, ahead
            foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var trunk = new HashSet<int>();
                foreach (var name in new[] { "hips", "spine", "chest" })
                    trunk.Add(System.Array.IndexOf(skin.bones, named[name]));
                var points = skin.sharedMesh.vertices;
                var on = skin.sharedMesh.boneWeights;
                for (int i = 0; i < points.Length; i++)
                    if (trunk.Contains(on[i].boneIndex0))
                    {
                        var p = skin.transform.TransformPoint(points[i]) - low;
                        float up = p.y / (high.y - low.y);
                        p -= (high - low) * up;
                        spots.Add(new Vector3(Mathf.Abs(Vector3.Dot(p, left)), up, Vector3.Dot(p, forward)));
                    }
            }
            string all = "";
            for (int i = 0; i < Girth.Rings; i++)
            {
                List<float> wide = new List<float>(),
                    deep = new List<float>();
                foreach (var p in spots)
                    if (Mathf.Abs(p.y - Girth.HeightOf(i)) < 0.12f)
                    {
                        if (Mathf.Abs(p.z) < 0.08f)
                            wide.Add(p.x);
                        if (p.x < 0.07f)
                            deep.Add(p.z);
                    }
                float Most(List<float> of, float none)
                {
                    of.Sort();
                    return of.Count < 4 ? none : Mathf.Max(0.05f, of[of.Count * 95 / 100]); // the odd buckle does not count
                }
                float side = Most(wide, 0.14f),
                    front = Most(deep, 0.11f);
                var ring = new GameObject("girth" + i).transform;
                ring.SetParent(named["chest"], false);
                ring.position = Vector3.Lerp(low, high, Girth.HeightOf(i)) + left * side + forward * front;
                all += $" {side * 100:0} x {front * 100:0}";
            }
            Debug.Log($"[Girth] {body.name}, from his belt to his chest in cm:{all}");
        }

        // They came with thumbs that stick straight out of their fists. This bends whatever reaches past the hilt on the palm's side back round it, over the fingers, the way a thumb lies on what he holds
        static void Curl(GameObject body, Transform hand, Vector3 hilt, Vector3 along, Vector3 palm)
        {
            const float from = 0.026f,
                round = 0.016f,
                most = 1.9f; // where the bend starts and how tight it is, in metres, and how far round it goes, in radians
            foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int bone = System.Array.IndexOf(skin.bones, hand);
                if (bone < 0)
                    continue;
                var mesh = skin.sharedMesh;
                var points = mesh.vertices;
                var normals = mesh.normals;
                var on = mesh.boneWeights;
                var place = skin.transform;
                var bent = new List<int>();
                float middle = 0;
                float Of(BoneWeight w) =>
                    (w.boneIndex0 == bone ? w.weight0 : 0)
                    + (w.boneIndex1 == bone ? w.weight1 : 0)
                    + (w.boneIndex2 == bone ? w.weight2 : 0)
                    + (w.boneIndex3 == bone ? w.weight3 : 0);
                for (int i = 0; i < points.Length; i++)
                    if (Of(on[i]) > 0.4f)
                    {
                        var p = place.TransformPoint(points[i]) - hilt;
                        if (Vector3.Dot(p, palm) > from)
                        {
                            bent.Add(i);
                            middle += Vector3.Dot(p, along);
                        }
                    }
                if (bent.Count < 3)
                {
                    Debug.Log($"[Thumb] {body.name} {hand.name}: none");
                    continue;
                }
                middle /= bent.Count;
                float reach = 0;
                var axis = Vector3.Cross(palm, -along);
                foreach (int i in bent)
                {
                    var p = place.TransformPoint(points[i]) - hilt;
                    float s = Vector3.Dot(p, palm) - from,
                        off = Vector3.Dot(p, along) - middle,
                        turn = Mathf.Min(s / round, most),
                        on2 = s - turn * round;
                    reach = Mathf.Max(reach, s);
                    var flat = p - palm * (s + from) - along * (off + middle);
                    float sin = Mathf.Sin(turn),
                        cos = Mathf.Cos(turn);
                    points[i] = place.InverseTransformPoint(
                        hilt
                            + flat
                            + palm * (from + (round + off) * sin + on2 * cos)
                            + along * (middle - round + (round + off) * cos - on2 * sin)
                    );
                    normals[i] = place.InverseTransformDirection(
                        Quaternion.AngleAxis(turn * Mathf.Rad2Deg, axis) * place.TransformDirection(normals[i])
                    );
                }
                mesh.vertices = points;
                mesh.normals = normals;
                Debug.Log(
                    $"[Thumb] {body.name} {hand.name}: {bent.Count} points, {reach * 100:0.0} cm past the fist, {middle * 100:0.0} cm in front of the hilt"
                );
            }
        }

        // Music is read from the disk as it plays, and short sounds are ready in memory so they start at once. In a browser Unity keeps all of it in memory and plays it to the sample, so it needs no settings of its own
        void OnPreprocessAudio()
        {
            bool music = Ours("Music"),
                loop = assetPath.Contains("/loop_");
            if (!music && !Ours("Sounds"))
                return;
            var a = (AudioImporter)assetImporter;
            a.loadInBackground = true;
            var s = a.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music || loop ? 0.55f : 0.7f;
            s.preloadAudioData = !music;
            s.loadType =
                music ? AudioClipLoadType.Streaming
                : loop ? AudioClipLoadType.CompressedInMemory
                : AudioClipLoadType.DecompressOnLoad;
            a.defaultSampleSettings = s;
        }

        void OnPreprocessTexture()
        {
            var t = (TextureImporter)assetImporter;
            if (Ours("Icons"))
            {
                t.textureType = TextureImporterType.Sprite;
                t.spriteImportMode = SpriteImportMode.Single;
                t.alphaIsTransparency = t.mipmapEnabled = true;
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Trilinear;
                t.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (!Ours("Textures"))
                return;
            bool tiles = Ours("Textures/Tiles/"); // they repeat
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = true;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = false;
            t.mipmapEnabled = true;
            t.wrapMode = tiles ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.anisoLevel = tiles ? 8 : 1;
            t.filterMode = FilterMode.Trilinear;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
