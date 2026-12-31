using UnityEditor;
using UnityEngine;

namespace RealmRun
{
    /// <summary>Reads the models and pictures in Resources the way the game wants them, so nobody has to set them by hand.</summary>
    sealed class ArtImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3; // one more, and everything is read again
        bool Ours(string folder) => assetPath.StartsWith("Assets/RealmRun/Resources/" + folder);

        void OnPreprocessModel()
        {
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
