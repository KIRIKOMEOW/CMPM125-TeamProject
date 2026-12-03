using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Keep point sampling, geometry and the emissive overlay registered across reimports.
internal sealed class Sprites48Importer : AssetPostprocessor
{
    private const string ManifestPath = "Tools/ArtPipeline/assets.json";
    private const string SpriteRoot = "Assets/Art/Sprites48/";
    private static DateTime cachedTimestamp;
    private static Manifest manifest;

    [Serializable]
    private class Manifest
    {
        public Entry[] assets = Array.Empty<Entry>();
    }

    [Serializable]
    private class Entry
    {
        public string output = "";
        public float[] pivot = Array.Empty<float>();
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(SpriteRoot, StringComparison.Ordinal))
            return;

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        bool strip = assetPath.StartsWith(SpriteRoot + "Anim/", StringComparison.Ordinal);
        importer.spriteImportMode = strip ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 48;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = assetPath.StartsWith(SpriteRoot + "Environment/", StringComparison.Ordinal)
            ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = FindPivot(assetPath.Replace("_emissive.png", ".png"));
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsShape = false;
        importer.SetTextureSettings(settings);
        if (strip) AnimationPass2.Slice(importer);
    }

    private static Vector2 FindPivot(string path)
    {
        DateTime modified = File.GetLastWriteTimeUtc(ManifestPath);
        if (manifest == null || modified != cachedTimestamp)
        {
            manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            cachedTimestamp = modified;
        }

        foreach (Entry entry in manifest.assets)
            if (entry.output == path && entry.pivot.Length == 2)
                return new Vector2(entry.pivot[0], entry.pivot[1]);

        return new Vector2(0.5f, 0.5f);
    }
}
