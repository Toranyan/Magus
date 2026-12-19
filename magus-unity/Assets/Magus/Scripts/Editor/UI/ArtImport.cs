using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace magus.editor
{
    /// <summary>
    /// Import settings and generated assets the builder commands share: sprites from
    /// tools/art/hud_art.py (200 pixels per unit, so one mockup pixel is one canvas unit),
    /// tiling textures, the HUD's two fonts and their ink-outlined materials.
    /// </summary>
    public static class ArtImport
    {
        public const string UiArt = "Assets/Magus/Art/UI/";
        public const string FontFolder = "Assets/Magus/Art/UI/Fonts/";

        public static Sprite Sprite(string name, int borderPixels = 0)
        {
            string path = UiArt + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new System.IO.FileNotFoundException($"{path} is missing. Run python tools/art/hud_art.py.");
            }
            var border = new Vector4(borderPixels, borderPixels, borderPixels, borderPixels);
            if (importer.textureType != TextureImporterType.Sprite || importer.spritePixelsPerUnit != 200f
                || importer.spriteBorder != border || importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 200f;
                importer.spriteBorder = border;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>A plain texture: tiling ground textures (repeat) or world decals (clamp).</summary>
        public static Texture2D Texture(string path, bool repeat)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new System.IO.FileNotFoundException($"{path} is missing. Run the tools/art scripts.");
            }
            var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (importer.textureType != TextureImporterType.Default || importer.wrapMode != wrap || !importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Default;
                importer.wrapMode = wrap;
                importer.mipmapEnabled = true;
                importer.alphaIsTransparency = !repeat;
                importer.anisoLevel = repeat ? 4 : 1;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A dynamic SDF font asset made from a TTF, with enough padding for a thick outline.</summary>
        public static TMP_FontAsset Font(string assetName, string ttfPath)
        {
            string path = FontFolder + assetName + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null)
            {
                return existing;
            }
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                throw new System.IO.FileNotFoundException(ttfPath);
            }
            EnsureFolder(FontFolder);
            var asset = TMP_FontAsset.CreateFontAsset(font, 72, 12, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = assetName;
            AssetDatabase.CreateAsset(asset, path);
            var atlas = asset.atlasTextures[0];
            atlas.name = assetName + " Atlas";
            AssetDatabase.AddObjectToAsset(atlas, asset);
            asset.material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>The font's material with an ink outline and a small drop below, for text over the game.</summary>
        public static Material InkMaterial(TMP_FontAsset font, string name, float outline, Color ink)
        {
            string path = FontFolder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.CopyPropertiesFromMaterial(font.material);
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", outline);
            material.SetColor("_OutlineColor", ink);
            material.SetFloat("_FaceDilate", outline * 0.5f);
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", ink);
            material.SetFloat("_UnderlayOffsetX", 0f);
            material.SetFloat("_UnderlayOffsetY", -0.55f);
            material.SetFloat("_UnderlayDilate", outline * 2f);
            material.SetFloat("_UnderlaySoftness", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Material ShaderMaterial(string path, string shaderName)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new System.Exception($"Shader '{shaderName}' not found: check the Console for shader errors.");
            }
            if (material == null)
            {
                EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/') + "/");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        public static void EnsureFolder(string folder)
        {
            folder = folder.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }
            int slash = folder.LastIndexOf('/');
            EnsureFolder(folder.Substring(0, slash));
            AssetDatabase.CreateFolder(folder.Substring(0, slash), folder.Substring(slash + 1));
        }
    }
}
