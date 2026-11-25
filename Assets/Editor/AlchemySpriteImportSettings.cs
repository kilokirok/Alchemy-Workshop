using System.IO;
using UnityEditor;
using UnityEngine;

namespace AlchemyWorkshop
{
    [InitializeOnLoad]
    public class AlchemySpriteImportSettings : AssetPostprocessor
    {
        static AlchemySpriteImportSettings()
        {
            EditorApplication.delayCall += EnsureImportedAsSprites;
        }

        static void EnsureImportedAsSprites()
        {
            const string preference = "AlchemyWorkshop.SpriteResourcesImported.v3";
            if (EditorPrefs.GetBool(preference, false)) return;
            foreach (string folder in new[] { "Assets/Sprites" })
            {
                if (!Directory.Exists(folder)) continue;
                foreach (string path in Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories))
                    AssetDatabase.ImportAsset(path.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            }
            EditorPrefs.SetBool(preference, true);
        }

        void OnPreprocessTexture()
        {
            bool runtimeImage = assetPath.StartsWith("Assets/Sprites/Resources/Alchemy/");
            bool projectArt = assetPath.StartsWith("Assets/Sprites/");
            if (!runtimeImage && !projectArt) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            bool fullScreenBackground = assetPath.Contains("/Backgrounds/");
            importer.maxTextureSize = runtimeImage && !fullScreenBackground ? 1024 : 2048;
        }
    }
}
