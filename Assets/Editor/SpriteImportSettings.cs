using UnityEditor;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Makes sure every texture under Assets/Sprites and Assets/UI is imported as a crisp, uncompressed UI sprite.
    /// Runs automatically through the <see cref="AssetPostprocessor"/> and can also be applied by hand
    /// (the scene builder calls <see cref="Apply"/> so it works even before the first automatic import).
    /// </summary>
    public sealed class SpriteImportSettings : AssetPostprocessor
    {
        private static bool IsGameSprite(string path)
        {
            return path.StartsWith("Assets/Sprites/") || path.StartsWith("Assets/UI/");
        }

        private void OnPreprocessTexture()
        {
            if (!IsGameSprite(assetPath)) return;
            Apply((TextureImporter)assetImporter, assetPath);
        }

        /// <summary>Applies the project's sprite settings. Returns true when something had to change.</summary>
        public static bool Apply(TextureImporter importer, string path)
        {
            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false; // UI never needs mip-maps and they blur 2D art
                changed = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed; // keeps the flat colours free of artefacts
                changed = true;
            }

            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            // 9-slice borders so the big panels can be stretched to any size without distorting their corners.
            Vector4 border = BorderFor(path);
            if (importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                changed = true;
            }

            return changed;
        }

        private static Vector4 BorderFor(string path)
        {
            if (path.EndsWith("panel_popup.png")) return new Vector4(70f, 70f, 70f, 70f);
            if (path.EndsWith("panel_info_bar.png")) return new Vector4(24f, 24f, 24f, 24f);
            return Vector4.zero;
        }
    }
}
