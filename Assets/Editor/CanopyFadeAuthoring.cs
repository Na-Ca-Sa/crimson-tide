using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CrimsonTide;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

internal static class CanopyFadeAuthoring
{
    private const string ScenePath = "Assets/Scenes/Map_Development.unity";
    private const string ForestSheet = "Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc.png";
    private const string SwampSheet = "Assets/Sprites/Swamp/Swamp_Trees.png";
    private const int Resolution = 24;
    private const float SmallForestCrownSpan = 2.35f;

    [MenuItem("Tools/Crimson Tide/Configure Canopy Fade")]
    public static void Configure()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open Map_Development in Edit Mode.");
        var roots = scene.GetRootGameObjects();
        var landscape = roots.Single(g => g.name == "Landscape | Wetlands and Coast");
        var tilemap = roots.SelectMany(g => g.GetComponentsInChildren<Tilemap>(true)).Single(t => t.name == "TM_Decoration");
        var existing = roots.SelectMany(g => g.GetComponentsInChildren<CanopyFadeController>(true)).ToArray();
        if (existing.Length > 1) throw new InvalidOperationException("Keep one CanopyFadeController in this scene.");

        var pixelSources = new Dictionary<string, Texture2D>();
        var footprints = new List<CanopyFadeController.Footprint>();
        var sprites = new Dictionary<Sprite, int>();
        var crowns = new List<CanopyFadeController.Crown>();
        int forest = 0, smallForest = 0, swamp = 0, tiled = 0;

        int FootprintFor(Sprite sprite)
        {
            if (sprites.TryGetValue(sprite, out int id)) return id;
            var shape = Bake(sprite, pixelSources);
            id = footprints.Count;
            footprints.Add(shape);
            sprites.Add(sprite, id);
            return id;
        }

        try
        {
            foreach (var renderer in landscape.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!renderer.enabled || !renderer.sprite || renderer.drawMode != SpriteDrawMode.Simple) continue;
                string path = AssetDatabase.GetAssetPath(renderer.sprite);
                bool wooded = path == ForestSheet && (renderer.name == "Canopy_Renderer" ||
                    renderer.transform.parent.name == "Forest and Swamp Canopy");
                bool understory = path == ForestSheet && renderer.transform.parent.name == "Forest_Understory";
                bool wetland = path == SwampSheet && IsLeafCanopy(renderer.sprite);
                if (!wooded && !understory && !wetland) continue;
                int shape = FootprintFor(renderer.sprite);
                float span = OpaqueSpan(footprints[shape], renderer.localToWorldMatrix);
                if (span < (wetland ? 2.5f : SmallForestCrownSpan)) continue;
                crowns.Add(new CanopyFadeController.Crown { Renderer = renderer, FootprintIndex = shape });
                if (wetland) swamp++;
                else if (span < 3.15f || understory) smallForest++;
                else forest++;
            }

            foreach (var cell in tilemap.cellBounds.allPositionsWithin)
            {
                var sprite = tilemap.GetSprite(cell);
                if (!sprite || AssetDatabase.GetAssetPath(sprite) != ForestSheet) continue;
                int shape = FootprintFor(sprite);
                if (OpaqueSpan(footprints[shape], tilemap.transform.localToWorldMatrix * tilemap.GetTransformMatrix(cell)) < 3.7f)
                    continue;
                crowns.Add(new CanopyFadeController.Crown { Tilemap = tilemap, Cell = cell, FootprintIndex = shape });
                tiled++;
            }
        }
        finally
        {
            foreach (var texture in pixelSources.Values) Object.DestroyImmediate(texture);
        }

        if (forest == 0 || swamp == 0 || tiled == 0) throw new InvalidOperationException("The reviewed canopy groups were not all found.");
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configure canopy fade");
        CanopyFadeController controller;
        if (existing.Length == 1) controller = existing[0];
        else
        {
            var go = new GameObject("Canopy Fade");
            Undo.RegisterCreatedObjectUndo(go, "Add canopy fade controller");
            controller = Undo.AddComponent<CanopyFadeController>(go);
        }

        var state = new SerializedObject(controller);
        var shapeArray = state.FindProperty("footprints");
        shapeArray.arraySize = footprints.Count;
        for (int i = 0; i < footprints.Count; i++)
        {
            var input = footprints[i];
            var output = shapeArray.GetArrayElementAtIndex(i);
            output.FindPropertyRelative("Sprite").objectReferenceValue = input.Sprite;
            output.FindPropertyRelative("Min").vector2Value = input.Min;
            output.FindPropertyRelative("Max").vector2Value = input.Max;
            var rows = output.FindPropertyRelative("OpaqueRows");
            rows.arraySize = Resolution;
            for (int row = 0; row < Resolution; row++) rows.GetArrayElementAtIndex(row).intValue = input.OpaqueRows[row];
        }
        var crownArray = state.FindProperty("crowns");
        crownArray.arraySize = crowns.Count;
        for (int i = 0; i < crowns.Count; i++)
        {
            var input = crowns[i];
            var output = crownArray.GetArrayElementAtIndex(i);
            output.FindPropertyRelative("Renderer").objectReferenceValue = input.Renderer;
            output.FindPropertyRelative("Tilemap").objectReferenceValue = input.Tilemap;
            output.FindPropertyRelative("Cell").vector3IntValue = input.Cell;
            output.FindPropertyRelative("FootprintIndex").intValue = input.FootprintIndex;
        }
        state.ApplyModifiedProperties();
        Undo.CollapseUndoOperations(undo);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Canopy Fade staged: {forest} woodland renderers, {smallForest} small woodland renderers, {swamp} wetland renderers, {tiled} individual decoration tiles; {footprints.Count} shared alpha masks.");
    }

    private static bool IsLeafCanopy(Sprite sprite)
    {
        return sprite.name == "SwampTree_01" || sprite.name == "SwampTree_04" ||
               sprite.name == "SwampTree_06" || sprite.name == "SwampTree_08" || sprite.name == "SwampTree_13";
    }

    private static float OpaqueSpan(CanopyFadeController.Footprint f, Matrix4x4 transform)
    {
        Vector2 size = f.Max - f.Min;
        return Mathf.Min(transform.MultiplyVector(Vector2.right * size.x).magnitude,
            transform.MultiplyVector(Vector2.up * size.y).magnitude);
    }

    private static CanopyFadeController.Footprint Bake(Sprite sprite, Dictionary<string, Texture2D> sources)
    {
        string path = AssetDatabase.GetAssetPath(sprite);
        if (!sources.TryGetValue(path, out var texture))
        {
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path))) throw new InvalidOperationException("Invalid sprite source " + path);
            sources.Add(path, texture);
        }
        Rect r = sprite.rect;
        if (r.xMin < 0 || r.yMin < 0 || r.xMax > texture.width || r.yMax > texture.height)
            throw new InvalidOperationException("The sprite rect does not match its source: " + sprite.name);
        var pixels = texture.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
        int w = (int)r.width, h = (int)r.height;
        int minX = w, minY = h, maxX = 0, maxY = 0;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            if (pixels[y * w + x].a < .33f) continue;
            minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y);
            maxX = Mathf.Max(maxX, x + 1); maxY = Mathf.Max(maxY, y + 1);
        }
        if (maxX <= minX || maxY <= minY) throw new InvalidOperationException("Empty canopy mask: " + sprite.name);
        var rows = new int[Resolution];
        for (int y = 0; y < Resolution; y++)
        for (int x = 0; x < Resolution; x++)
        {
            int solid = 0;
            for (int v = 0; v < 4; v++)
            for (int u = 0; u < 4; u++)
            {
                int px = minX + Mathf.FloorToInt((x + (u + .5f) / 4f) * (maxX - minX) / Resolution);
                int py = minY + Mathf.FloorToInt((y + (v + .5f) / 4f) * (maxY - minY) / Resolution);
                if (pixels[py * w + px].a >= .33f) solid++;
            }
            if (solid >= 5) rows[y] |= 1 << x;
        }
        return new CanopyFadeController.Footprint
        {
            Sprite = sprite,
            Min = (new Vector2(minX, minY) - sprite.pivot) / sprite.pixelsPerUnit,
            Max = (new Vector2(maxX, maxY) - sprite.pivot) / sprite.pixelsPerUnit,
            OpaqueRows = rows
        };
    }
}

[CustomEditor(typeof(CanopyFadeController))]
internal sealed class CanopyFadeInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var controller = (CanopyFadeController)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Registered crowns", controller.AuthoredCrownCount.ToString());
        EditorGUILayout.HelpBox("Assign a player feet Transform in this scene, or call SetTarget from the spawner. The controller does not search for a player.", MessageType.Info);
    }
}
