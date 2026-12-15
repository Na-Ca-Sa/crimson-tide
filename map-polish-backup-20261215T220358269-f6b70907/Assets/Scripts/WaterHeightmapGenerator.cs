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

    [Tooltip("Bake depth from the inland-facing coast of the L-shaped sea.")]
    public bool useSeaCoast;
    [Tooltip("Cell where the west-facing coast turns into the north-facing coast.")]
    public Vector2Int seaCoastCorner;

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

#if UNITY_EDITOR
        if (useSeaCoast)
        {
            BakeSeaHeightmap();
            return;
        }
#endif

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
        SaveHeightmap(tex, Path.Combine(saveFolderPath, fileName).Replace("\\", "/"));
#endif
        DestroyImmediate(tex);
    }

#if UNITY_EDITOR
    private void BakeSeaHeightmap()
    {
        string fullPath = Path.Combine(saveFolderPath, fileName).Replace("\\", "/");
        Texture assigned = waterMaterial.GetTexture("_HeightMap");
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(fullPath);
        if ((assigned != null && AssetDatabase.GetAssetPath(assigned) != fullPath) ||
            (File.Exists(fullPath) && (existing == null || existing != assigned)))
        {
            Debug.LogError("Sea heightmap output must belong to the assigned sea material: " + fullPath, this);
            return;
        }

        var water = new HashSet<Vector2Int>();
        Vector2Int min = new Vector2Int(int.MaxValue, int.MaxValue);
        Vector2Int max = new Vector2Int(int.MinValue, int.MinValue);
        foreach (Vector3Int cell in waterTilemap.cellBounds.allPositionsWithin)
        {
            if (cell.z != 0 || !waterTilemap.HasTile(cell))
                continue;

            var position = new Vector2Int(cell.x, cell.y);
            water.Add(position);
            min = Vector2Int.Min(min, position);
            max = Vector2Int.Max(max, position);
        }

        if (water.Count == 0)
        {
            Debug.LogWarning("Cannot bake a sea heightmap from an empty tilemap.", this);
            return;
        }

        var distances = new Dictionary<Vector2Int, int>();
        var queue = new Queue<Vector2Int>();

        // Trace only the coast toward land. The other sides are the open-ocean cutoff.
        for (int y = seaCoastCorner.y; y <= max.y; y++)
        {
            for (int x = seaCoastCorner.x; x <= max.x; x++)
            {
                var cell = new Vector2Int(x, y);
                if (!water.Contains(cell))
                    continue;

                if (!water.Contains(cell + Vector2Int.left))
                {
                    distances.Add(cell, 0);
                    queue.Enqueue(cell);
                }
                break;
            }
        }

        for (int x = min.x; x < seaCoastCorner.x && x <= max.x; x++)
        {
            for (int y = max.y; y >= min.y; y--)
            {
                var cell = new Vector2Int(x, y);
                if (!water.Contains(cell))
                    continue;

                distances.Add(cell, 0);
                queue.Enqueue(cell);
                break;
            }
        }

        if (queue.Count == 0)
        {
            Debug.LogError("No shoreline found for the sea heightmap. Check the coast corner cell.", this);
            return;
        }

        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            int nextDistance = distances[cell] + 1;
            if (nextDistance >= maxShoreDistance)
                continue;

            foreach (Vector2Int direction in directions)
            {
                Vector2Int neighbor = cell + direction;
                if (water.Contains(neighbor) && !distances.ContainsKey(neighbor))
                {
                    distances.Add(neighbor, nextDistance);
                    queue.Enqueue(neighbor);
                }
            }
        }

        // A square matches WaterShader's scalar world-to-texture scale.
        // One texel of padding keeps bilinear samples at the mesh edge within the image.
        Vector2Int origin = min - Vector2Int.one;
        Vector2Int size = max - min + Vector2Int.one;
        int dimension = Mathf.Max(size.x, size.y) + 2;
        var originCell = new Vector3Int(origin.x, origin.y, 0);
        Vector3 worldMin = waterTilemap.CellToWorld(originCell);
        Vector3 stepX = waterTilemap.CellToWorld(originCell + Vector3Int.right) - worldMin;
        Vector3 stepY = waterTilemap.CellToWorld(originCell + Vector3Int.up) - worldMin;
        if (stepX.x <= 0f || !Mathf.Approximately(stepX.x, stepY.y) ||
            !Mathf.Approximately(stepX.y, 0f) || !Mathf.Approximately(stepY.x, 0f))
        {
            Debug.LogError("The sea heightmap requires axis-aligned square cells in world XY.", this);
            return;
        }

        var pixels = new Color32[dimension * dimension];
        for (int y = 0; y < dimension; y++)
        {
            for (int x = 0; x < dimension; x++)
            {
                var cell = origin + new Vector2Int(x, y);
                int distance = maxShoreDistance;
                if (water.Contains(cell))
                {
                    if (distances.TryGetValue(cell, out int shoreDistance))
                        distance = shoreDistance;
                }
                else
                {
                    // Extend depth past tile edges so bilinear filtering cannot create a false shallow rim.
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (distances.TryGetValue(cell + new Vector2Int(dx, dy), out int nearby))
                                distance = Mathf.Min(distance, nearby);
                        }
                    }
                }

                byte depth = (byte)Mathf.RoundToInt(255f * distance / maxShoreDistance);
                pixels[y * dimension + x] = new Color32(depth, depth, depth, 255);
            }
        }

        var texture = new Texture2D(dimension, dimension, TextureFormat.RGBA32, false, true);
        texture.SetPixels32(pixels);
        texture.Apply();
        bool saved = SaveHeightmap(texture, fullPath);
        DestroyImmediate(texture);
        if (!saved)
            return;

        waterMaterial.SetVector("_CurrentWorldTexturePos", new Vector4(worldMin.x, worldMin.y, 0f, 0f));
        waterMaterial.SetFloat("_CurrentWorldTextureScale", 1f / (dimension * stepX.x));
        EditorUtility.SetDirty(waterMaterial);
        AssetDatabase.SaveAssetIfDirty(waterMaterial);
    }

    private bool SaveHeightmap(Texture2D tex, string fullPath)
    {
        if (!Directory.Exists(saveFolderPath))
        {
            Directory.CreateDirectory(saveFolderPath);
        }

        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(fullPath, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(fullPath) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            if (useSeaCoast)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
            importer.SaveAndReimport();
        }

        Texture2D savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(fullPath);
        if (savedTex == null)
        {
            Debug.LogError("Could not import heightmap: " + fullPath, this);
            return false;
        }

        waterMaterial.SetTexture("_HeightMap", savedTex);
        EditorUtility.SetDirty(waterMaterial);

        Debug.Log($"Đã xuất và gắn thành công {fullPath} (Kích thước: {tex.width}x{tex.height})!");
        return true;
    }
#endif
}