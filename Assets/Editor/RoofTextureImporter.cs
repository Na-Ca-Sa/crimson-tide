using UnityEditor;
using UnityEngine;

namespace CrimsonTide
{
    internal sealed class RoofTextureImporter : AssetPostprocessor
    {
        private void OnPostprocessTexture(Texture2D texture)
        {
            if (!assetPath.StartsWith("Assets/Sprites/Roofs/", System.StringComparison.Ordinal))
                return;

            // The exported roof interiors have alpha 251–254. Keep the softer
            // silhouette and let TilemapRoofFade control the in-game opacity.
            Color32[] pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a >= 250)
                    pixels[i].a = 255;
            }
            texture.SetPixels32(pixels);
        }
    }
}
