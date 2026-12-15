using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Tilemaps;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class WaterHeightmapGenerator : MonoBehaviour
{
    [Header("1. Gán Tilemap & Material")]
    public Tilemap waterTilemap;      // Kéo Tilemap nước (TM_LakeWa) vào đây
    public Material waterMaterial;    // Kéo WaterMaterialNew vào đây

    [Header("2. Cấu hình độ sâu vùng nước nông")]
    [Range(1, 30)]
    public int maxShoreDistance = 8;  // Độ rộng vùng nước nông chuyển màu từ bờ ra (tính bằng số ô gạch)

    [Header("3. Đường dẫn lưu file ảnh")]
    public string saveFolderPath = "Assets/Sprites/Water";
    public string fileName = "GeneratedHeightMap.png";

    [ContextMenu("Tạo và Lưu Ảnh Nông Sâu")]
    public void BakeHeightmapToPng()
    {
        if (waterTilemap == null || waterMaterial == null)
        {
            Debug.LogWarning("Chưa gán Water Tilemap hoặc Water Material!");
            return;
        }

        waterTilemap.CompressBounds();
        BoundsInt bounds = waterTilemap.cellBounds;
        int maxDim = Mathf.Max(bounds.size.x, bounds.size.y);
        if (maxDim <= 0)
        {
            Debug.LogWarning("Tilemap nước đang trống, chưa có ô gạch nào!");
            return;
        }

        // Bước 1: Tính khoảng cách từ bờ (ô không có nước) vào giữa hồ bằng thuật toán BFS
        int[,] dist = new int[maxDim, maxDim];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        for (int x = 0; x < maxDim; x++)
        {
            for (int y = 0; y < maxDim; y++)
            {
                Vector3Int cellPos = new Vector3Int(bounds.xMin + x, bounds.yMin + y, 0);
                if (!waterTilemap.HasTile(cellPos))
                {
                    dist[x, y] = 0;
                    queue.Enqueue(new Vector2Int(x, y));
                }
                else
                {
                    dist[x, y] = int.MaxValue;
                }
            }
        }

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (queue.Count > 0)
        {
            Vector2Int curr = queue.Dequeue();
            foreach (var d in dirs)
            {
                int nx = curr.x + d.x;
                int ny = curr.y + d.y;
                if (nx >= 0 && nx < maxDim && ny >= 0 && ny < maxDim)
                {
                    if (dist[nx, ny] > dist[curr.x, curr.y] + 1)
                    {
                        dist[nx, ny] = dist[curr.x, curr.y] + 1;
                        queue.Enqueue(new Vector2Int(nx, ny));
                    }
                }
            }
        }

        // Bước 2: Vẽ ảnh trắng đen: Sát bờ = 0 (đen/nông), Xa bờ = 1 (trắng/sâu)
        Texture2D tex = new Texture2D(maxDim, maxDim, TextureFormat.RGBA32, false);
        for (int x = 0; x < maxDim; x++)
        {
            for (int y = 0; y < maxDim; y++)
            {
                float depth = Mathf.Clamp01((float)dist[x, y] / maxShoreDistance);
                tex.SetPixel(x, y, new Color(depth, depth, depth, 1f));
            }
        }
        tex.Apply();

        // Bước 3: Cập nhật tọa độ và tỷ lệ vào Material
        Vector3 worldMin = waterTilemap.CellToWorld(bounds.min);
        float worldSquareSize = waterTilemap.CellToWorld(new Vector3Int(bounds.xMin + maxDim, bounds.yMin + maxDim, 0)).x - worldMin.x;

        waterMaterial.SetVector("_CurrentWorldTexturePos", new Vector4(worldMin.x, worldMin.y, 0, 0));
        waterMaterial.SetFloat("_CurrentWorldTextureScale", 1f / worldSquareSize);

#if UNITY_EDITOR
        // Bước 4: Lưu thành file PNG cố định trong dự án và gán vào Material
        if (!Directory.Exists(saveFolderPath))
        {
            Directory.CreateDirectory(saveFolderPath);
        }

        string fullPath = Path.Combine(saveFolderPath, fileName).Replace("\\", "/");
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        AssetDatabase.Refresh();

        TextureImporter importer = AssetImporter.GetAtPath(fullPath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        Texture2D savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(fullPath);
        waterMaterial.SetTexture("_HeightMap", savedTex);
        EditorUtility.SetDirty(waterMaterial);

        Debug.Log($"Đã xuất và gắn thành công {fullPath} (Kích thước: {maxDim}x{maxDim})!");
#endif
    }
}