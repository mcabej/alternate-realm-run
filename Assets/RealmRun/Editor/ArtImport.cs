using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Reads the models, pictures and sounds in Resources the way the game wants them, so nobody has to set them by hand.</summary>
    sealed class ArtImport : AssetPostprocessor
    {
        public override uint GetVersion() => 10; // one more, and everything is read again

        bool Ours(string folder) => assetPath.StartsWith("Assets/RealmRun/Resources/" + folder);

        const string Mirrored = "two-handed-horizontal-swing"; // is there a second time, from the other side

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
            c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) + (c.mirror ? " mirrored" : "");
            c.loopTime = false;
            return c;
        }

        // As a Humanoid they fit every character. The game says where he goes and which way he faces, so none of that may come out of a clip
        static void PeoplesClips(ModelImporter m)
        {
            var clips = new List<ModelImporterClipAnimation>(m.defaultClipAnimations);
            var twin = m.defaultClipAnimations.FirstOrDefault(c => c.takeName.EndsWith(Mirrored));
            if (twin != null)
            {
                twin.mirror = true;
                clips.Add(twin);
            }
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
            m.importAnimation = true; // a creature brings its own clips. People share theirs, so they have none
            m.animationCompression = ModelImporterAnimationCompression.Optimal;
            m.animationRotationError = 0.2f;
            m.importCameras = m.importLights = m.importBlendShapes = false;
            m.animationType = assetPath.EndsWith("Parts.fbx") ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic;
            m.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            m.optimizeGameObjects = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
            m.isReadable = false;
            m.meshCompression = ModelImporterMeshCompression.Low;
            m.optimizeMeshPolygons = m.optimizeMeshVertices = true;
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
