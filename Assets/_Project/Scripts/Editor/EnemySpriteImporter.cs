using UnityEditor;
using UnityEngine;

namespace Shmup.EditorTools {
    /// <summary>
    /// Importa como sprites los PNG del nivel 2 (jefe alien, aliados y rayos)
    /// sin tener que ajustar cada textura a mano en el Inspector.
    /// </summary>
    public class EnemySpriteImporter : AssetPostprocessor {
        void OnPreprocessTexture() {
            string path = assetPath.Replace('\\', '/');
            bool isEnemySprite = path.Contains("/Resources/Enemies/");
            bool isLevelBackground = path.EndsWith("/Resources/ElAltoBackground.png");
            if (!isEnemySprite && !isLevelBackground) return;

            TextureImporter importer = assetImporter as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
        }
    }
}
