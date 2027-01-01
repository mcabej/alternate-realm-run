using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Reads the models and pictures in Resources the way the game wants them, so nobody has to set them by hand.</summary>
    sealed class ArtImport : AssetPostprocessor
    {
        public override uint GetVersion() => 9; // one more, and everything is read again
        bool Ours(string folder) => assetPath.StartsWith("Assets/RealmRun/Resources/" + folder);

        const string Mirrored = "two-handed-horizontal-swing"; // is there a second time, from the other side

        // The clips. As a Humanoid they fit every character. The game says where he goes and which way he faces, so none of that may come out of a clip
        void OnPreprocessAnimation()
        {
            if (!Ours("Moves")) return; var m = (ModelImporter)assetImporter; var clips = new List<ModelImporterClipAnimation>(m.defaultClipAnimations); var twin = m.defaultClipAnimations.FirstOrDefault(c => c.takeName.EndsWith(Mirrored)); if (twin != null) { twin.mirror = true; clips.Add(twin); }
            clips.RemoveAll(c => c.takeName.EndsWith("T-pose")); // only there for Unity to measure the others against
            foreach (var c in clips)
            {
                c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) + (c.mirror ? " mirrored" : ""); c.loopTime = false; c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
            }
            m.clipAnimations = clips.ToArray();
        }

        void OnPreprocessModel()
        {
            if (Ours("Moves")) { var a = (ModelImporter)assetImporter; a.animationType = ModelImporterAnimationType.Human; a.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; a.importAnimation = true; a.animationCompression = ModelImporterAnimationCompression.Optimal; a.animationRotationError = 0.2f; a.materialImportMode = ModelImporterMaterialImportMode.None; a.importCameras = a.importLights = a.importBlendShapes = false; return; }
            if (!Ours("Models")) return; var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.None; m.importAnimation = false; m.importCameras = m.importLights = m.importBlendShapes = false; m.animationType = assetPath.EndsWith("Parts.fbx") ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic; m.avatarSetup = ModelImporterAvatarSetup.NoAvatar; m.optimizeGameObjects = false;
            m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None; m.isReadable = false; m.meshCompression = ModelImporterMeshCompression.Low; m.optimizeMeshPolygons = m.optimizeMeshVertices = true;
        }

        void OnPreprocessTexture()
        {
            var t = (TextureImporter)assetImporter; if (Ours("Icons")) { t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.alphaIsTransparency = t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.textureCompression = TextureImporterCompression.Uncompressed; return; }
            if (!Ours("Textures")) return; bool tiles = assetPath.EndsWith("Floor.png") || assetPath.EndsWith("Deck.png") || assetPath.EndsWith("Brick.png");
            t.textureType = TextureImporterType.Default; t.sRGBTexture = true; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.wrapMode = tiles ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.anisoLevel = tiles ? 8 : 1; t.filterMode = FilterMode.Trilinear; t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
