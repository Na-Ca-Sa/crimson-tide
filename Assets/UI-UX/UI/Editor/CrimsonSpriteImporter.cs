// Put under Assets/CrimsonTide/Editor/. Applies pixel-art import settings to everything in Assets/CrimsonTide/.
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public class CrimsonSpriteImporter : AssetPostprocessor
{
    const string Root = "Assets/CrimsonTide/";
    const float PixelsPerUnit = 48f;

    [System.Serializable] class Entry { public string name; public int[] border_LBRT; }
    [System.Serializable] class AtlasData { public Entry[] sprites; }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);

        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.maxTextureSize = 8192;   // largest sheet is about 5800 px wide

        if (assetPath.Contains("/Sprites/"))
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = Border(Path.GetFileNameWithoutExtension(assetPath));
        }
    }

    static Vector4 Border(string spriteName)
    {
        string json = Root + "Atlas/crimson_tide_atlas.json";
        if (!File.Exists(json)) return Vector4.zero;
        foreach (var e in JsonUtility.FromJson<AtlasData>(File.ReadAllText(json)).sprites)
            if (e.name == spriteName && e.border_LBRT != null && e.border_LBRT.Length == 4)
                return new Vector4(e.border_LBRT[0], e.border_LBRT[1], e.border_LBRT[2], e.border_LBRT[3]);
        return Vector4.zero;
    }
}
#endif
