using System;
using System.Collections.Generic;
using Unity.VisualScripting.YamlDotNet.Core;
using Unity.VisualScripting.YamlDotNet.RepresentationModel;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

internal static class CrimsonTideSeaDepthStageOne
{
    private const string MenuPath = "Tools/Water/Bake Sea Depth Preview";
    private const string OfficialScene = "Assets/Scenes/Map.unity";
    private const string BackupScene = "backup-water-stage1-20261215T075419Z-209be078d2b24c3c9ac0ab83495216d3/Assets/Scenes/Map.unity";
    private const string StageFolder = "Assets/Sprites/Water/__SeaDepthFinal_20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6";
    private const string Diagnostics = "water-stage1-diagnostics/preview-final-20261215T095719Z_cc191264b47d44a5bc4fc97efa8677d6";
    private const string BaselineScene = "water-stage1-diagnostics/scene-control-20261215T083936Z_c1d3269dbc7c4a64abff74c1a85afa55/02-copy-after-unity-save.unity";
    private const string BaselineSceneSha256 = "febe9e859d46cb3bee29a71299fa43873b9c5a24e6b6f0b586de4a9862b40544";
    private const string BaselineReport = "water-stage1-diagnostics/unity-save-baseline-20261215T091248Z-297fb6a0cf544f899af31a96b868cd7f/unity-save-baseline.json";
    private const string BaselineReportSha256 = "d65ddf150976f35943925139f77070424e341329e8d57d606928e03b94663c79";
    private const string ComparisonScene = "Assets/Scenes/Map_Comparison_20261215T083936Z_c1d3269dbc7c4a64abff74c1a85afa55.unity";
    private const string PreviewScene = StageFolder + "/Map_Preview.unity";
    private const string SeaMaterialPath = StageFolder + "/SeaWaterMaterial.mat";
    private const string SeaHeightPath = StageFolder + "/SeaHeightMap.png";
    private const string WaterFolder = "Assets/Sprites/Water";
    private const string LakeMaterialPath = WaterFolder + "/WaterMaterialNew.mat";
    private const string LakeHeightPath = WaterFolder + "/GeneratedHeightMap.png";
    private const string HeightProperty = "_HeightMap";
    private const string OriginProperty = "_CurrentWorldTexturePos";
    private const string ScaleProperty = "_CurrentWorldTextureScale";
    private const int TextureSize = 146;
    private const ulong SeaRendererFileId = 2136305586;
    private const ulong ManagerFileId = 415143967;
    private static readonly Vector3Int OriginCell = new Vector3Int(9, -131, 0);
    private static readonly Vector2Int CoastCorner = new Vector2Int(87, -89);
    private static readonly Vector3Int[] Samples = {
        new Vector3Int(91, -30, 0), new Vector3Int(94, -30, 0), new Vector3Int(110, -30, 0),
        new Vector3Int(145, -70, 0), new Vector3Int(120, 13, 0), new Vector3Int(50, -87, 0),
        new Vector3Int(50, -130, 0)
    };

    [MenuItem("Tools/Water/Run Sea Depth YAML Comparison Tests")]
    private static void TestComparisonOnly()
    {
        var report = new SceneReport();
        try
        {
            Require(Hash(OfficialScene).SequenceEqual(Hash(BackupScene)),
                "Map no longer matches the independent backup.");
            RunComparisonTests(report);
            RunPreviewGateTests(report);
            RunMemoryPreviewTests(report);
            Require(Hash(OfficialScene).SequenceEqual(Hash(BackupScene)),
                "Map changed while running YAML comparison tests.");
            Debug.Log("[Sea Depth YAML Tests] PASS (" + report.simulations.Count + ")\n" +
                string.Join("\n", report.simulations));
        }
        catch (Exception error)
        {
            Debug.LogError("[Sea Depth YAML Tests] FAIL after " + report.simulations.Count +
                " checks.\n" + string.Join("\n", report.simulations) + "\n" + error);
        }
    }

    [MenuItem(MenuPath)]
    private static void BakePreview()
    {
        string stageGuid = null;
        Material seaMaterial = null;
        WaterHeightmapGenerator manager = null;
        TilemapRenderer seaRenderer = null;
        Material originalManagerMaterial = null;
        Material originalRendererMaterial = null;
        string originalFolder = null;
        string originalFileName = null;
        bool originalUseSeaCoast = false;
        Vector2Int originalCorner = default;
        bool previewOpened = false;
        string returnScene = ComparisonScene;
        var report = new SceneReport();
        string checkpoint = "preflight";

        try
        {
            Scene startingScene = SceneManager.GetActiveScene();
            Require(startingScene.path == ComparisonScene && startingScene.isLoaded && !startingScene.isDirty &&
                    SceneManager.sceneCount == 1 && !EditorApplication.isPlayingOrWillChangePlaymode &&
                    !EditorApplication.isCompiling && !EditorApplication.isUpdating,
                "The saved comparison scene must be the only loaded scene in Edit mode.");
            returnScene = startingScene.path;
            Require(HasSha256(BaselineScene, BaselineSceneSha256) && HasSha256(BaselineReport, BaselineReportSha256) &&
                    HasSha256(returnScene, BaselineSceneSha256),
                "The approved copy, Baseline report, or comparison scene has changed.");
            Require(string.Equals(Path.GetFullPath("."), Path.GetDirectoryName(Application.dataPath),
                        StringComparison.OrdinalIgnoreCase) &&
                    AssetDatabase.IsValidFolder(WaterFolder) && File.Exists(BackupScene),
                "The project root or independent backup is missing.");
            byte[] officialHash = Hash(OfficialScene);
            Require(officialHash.SequenceEqual(Hash(BackupScene)),
                "Map has changed since the independent backup.");
            Require(!Directory.Exists(StageFolder) && !File.Exists(StageFolder) &&
                    !File.Exists(StageFolder + ".meta") &&
                    string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(StageFolder)),
                "The preview path is already occupied.");

            string[] lakeFiles = { LakeMaterialPath, LakeMaterialPath + ".meta",
                LakeHeightPath, LakeHeightPath + ".meta" };
            byte[][] lakeHashes = lakeFiles.Select(Hash).ToArray();
            Material lakeMaterial = AssetDatabase.LoadAssetAtPath<Material>(LakeMaterialPath);
            Texture2D lakeHeight = AssetDatabase.LoadAssetAtPath<Texture2D>(LakeHeightPath);
            Require(lakeMaterial != null && lakeHeight != null && lakeMaterial.shader != null &&
                    AssetDatabase.GetAssetPath(lakeMaterial.shader) == WaterFolder + "/WaterShader.shadergraph" &&
                    lakeMaterial.HasProperty(HeightProperty) && lakeMaterial.HasProperty(OriginProperty) &&
                    lakeMaterial.HasProperty(ScaleProperty) && lakeMaterial.GetTexture(HeightProperty) == lakeHeight &&
                    lakeHeight.width == 29 && lakeHeight.height == 29 &&
                    lakeMaterial.GetVector(OriginProperty) == new Vector4(-4, -17, 0, 0) &&
                    Mathf.Approximately(lakeMaterial.GetFloat(ScaleProperty), 1f / 29f),
                "The lake material or its depth map does not match the preflight.");
            int lakeCrc = lakeMaterial.ComputeCRC();

            checkpoint = "simulation";
            RunComparisonTests(report);
            RunPreviewGateTests(report);
            RunMemoryPreviewTests(report);
            CopyEvidence("00-official.unity", OfficialScene);
            CopyEvidence("00-verified-baseline.unity", BaselineScene);
            string baselineYaml = ReadScene(BaselineScene);
            checkpoint = "copy";
            stageGuid = AssetDatabase.CreateFolder(WaterFolder, Path.GetFileName(StageFolder));
            Require(!string.IsNullOrEmpty(stageGuid) && AssetDatabase.GUIDToAssetPath(stageGuid) == StageFolder,
                "Could not create the uniquely owned preview folder.");
            VerifyOwnedPreviewFolder(stageGuid);
            RequireFreshPreviewAsset(PreviewScene, "Map_Preview.unity");
            File.Copy(BaselineScene, PreviewScene, false);
            CopyEvidence("01-copy.unity", PreviewScene);
            Require(HasSha256(PreviewScene, BaselineSceneSha256) &&
                    HasSha256(BaselineScene, BaselineSceneSha256), "Preview bytes differ from the approved source.");
            AssetDatabase.ImportAsset(PreviewScene, ImportAssetOptions.ForceSynchronousImport);
            Require(HasSha256(PreviewScene, BaselineSceneSha256), "Import changed preview bytes before opening.");
            CompareCheckpoint(report, "baseline-to-byte-copy", baselineYaml, ReadScene(PreviewScene), false, null);
            checkpoint = "open-copy";
            Scene preview = EditorSceneManager.OpenScene(PreviewScene, OpenSceneMode.Single);
            previewOpened = preview.path == PreviewScene && preview.isLoaded;
            Require(previewOpened, "Unity could not open Map_Preview.");
            VerifyActivePreview(preview);
            TilemapRenderer lakeRenderer = ValidateObjects(preview, lakeMaterial, out Tilemap sea,
                out seaRenderer, out manager);

            checkpoint = "opened-preview-memory";
            Require(HasSha256(PreviewScene, BaselineSceneSha256), "Opening Unity changed the unsaved preview file.");
            var beforeBake = CaptureTilemaps(preview, "02-opened");
            VerifyLoadedTilemaps(report, baselineYaml, beforeBake);
            checkpoint = "opened-preview-repeat";
            VerifySameTilemaps(report, "opened-memory-repeat", beforeBake, CaptureTilemaps(preview, "02-repeat"));
            checkpoint = "pre-bake-paths";
            VerifyActivePreview(preview);
            ValidateObjects(preview, lakeMaterial, out _, out _, out _);
            VerifyOwnedPreviewFolder(stageGuid);
            RequireFreshPreviewAsset(SeaMaterialPath, "SeaWaterMaterial.mat");
            RequireFreshPreviewAsset(SeaHeightPath, "SeaHeightMap.png");
            Require(Hash(OfficialScene).SequenceEqual(officialHash) && Hash(BackupScene).SequenceEqual(officialHash) &&
                    HasSha256(BaselineScene, BaselineSceneSha256) && HasSha256(BaselineReport, BaselineReportSha256) &&
                    lakeFiles.Select((path, index) => Hash(path).SequenceEqual(lakeHashes[index])).All(same => same),
                "The baseline, map, backup or lake assets changed before bake.");
            SaveEvidence("pre-bake-gate.txt", "PASS: active preview, serialized state and output paths verified.");

            checkpoint = "bake";
            originalManagerMaterial = manager.waterMaterial;
            originalRendererMaterial = seaRenderer.sharedMaterial;
            originalFolder = manager.saveFolderPath;
            originalFileName = manager.fileName;
            originalUseSeaCoast = manager.useSeaCoast;
            originalCorner = manager.seaCoastCorner;

            seaMaterial = new Material(lakeMaterial) { name = "SeaWaterMaterial" };
            seaMaterial.SetTexture(HeightProperty, null);
            AssetDatabase.CreateAsset(seaMaterial, SeaMaterialPath);
            manager.waterMaterial = seaMaterial;
            manager.saveFolderPath = StageFolder;
            manager.fileName = Path.GetFileName(SeaHeightPath);
            manager.useSeaCoast = true;
            manager.seaCoastCorner = CoastCorner;
            VerifyOwnedPreviewFolder(stageGuid);
            Require(manager.gameObject.scene.path == PreviewScene && manager.waterTilemap == sea &&
                    sea.gameObject.scene.path == PreviewScene && manager.waterMaterial == seaMaterial &&
                    seaMaterial != lakeMaterial && AssetDatabase.GetAssetPath(seaMaterial) == SeaMaterialPath &&
                    File.Exists(SeaMaterialPath + ".meta") && seaMaterial.GetTexture(HeightProperty) == null &&
                    manager.useSeaCoast && manager.maxShoreDistance == 6 && manager.seaCoastCorner == CoastCorner &&
                    manager.saveFolderPath == StageFolder && manager.fileName == "SeaHeightMap.png" &&
                    Path.Combine(manager.saveFolderPath, manager.fileName).Replace("\\", "/") == SeaHeightPath,
                "The manager or generator destination is not confined to the active preview.");
            RequireFreshPreviewAsset(SeaHeightPath, "SeaHeightMap.png");
            checkpoint = "pre-generator-memory";
            var immediatelyBeforeBake = CaptureTilemaps(preview, "02-pre-generator");
            VerifySameTilemaps(report, "opened-to-pre-generator", beforeBake, immediatelyBeforeBake);
            checkpoint = "bake";
            SaveEvidence("bake-attempt.txt", "Exactly one call to the sea heightmap generator on the preview.");
            manager.BakeHeightmapToPng();

            checkpoint = "after-generator-memory";
            VerifySameTilemaps(report, "generator-memory-delta", immediatelyBeforeBake, CaptureTilemaps(preview, "03-after-generator"));
            Vector3 origin = sea.CellToWorld(OriginCell);
            Texture2D depth = AssetDatabase.LoadAssetAtPath<Texture2D>(SeaHeightPath);
            TextureImporter importer = AssetImporter.GetAtPath(SeaHeightPath) as TextureImporter;
            Require(depth != null && importer != null && AssetDatabase.GetAssetPath(seaMaterial) == SeaMaterialPath &&
                    seaMaterial.GetTexture(HeightProperty) == depth &&
                    depth.width == TextureSize && depth.height == TextureSize &&
                    seaMaterial.GetVector(OriginProperty) == new Vector4(origin.x, origin.y, 0, 0) &&
                    Mathf.Approximately(seaMaterial.GetFloat(ScaleProperty), 1f / TextureSize),
                "The sea depth asset, dimensions, origin, scale, or material reference is incorrect.");
            Require(importer.textureType == TextureImporterType.Default && !importer.sRGBTexture &&
                    !importer.mipmapEnabled && importer.npotScale == TextureImporterNPOTScale.None &&
                    importer.filterMode == FilterMode.Bilinear &&
                    importer.wrapModeU == TextureWrapMode.Clamp && importer.wrapModeV == TextureWrapMode.Clamp &&
                    importer.textureCompression == TextureImporterCompression.Uncompressed &&
                    !GraphicsFormatUtility.IsCompressedFormat(depth.graphicsFormat),
                "The sea data texture does not meet the required import settings.");

            Require(AssetDatabase.GetAssetPath(depth) == SeaHeightPath &&
                    File.Exists(SeaHeightPath + ".meta"), "Height map or its importer metadata is outside the preview.");
            VerifyPixels(SeaHeightPath);
            SaveEvidence("depth-import.txt", $"PNG 146x146 RGBA8, imported format {depth.graphicsFormat}; " +
                $"Linear, Bilinear, Clamp, uncompressed; origin {origin}, scale {seaMaterial.GetFloat(ScaleProperty):R}.");
            var expected = new Material(lakeMaterial) { name = seaMaterial.name };
            try
            {
                expected.SetTexture(HeightProperty, depth);
                expected.SetVector(OriginProperty, new Vector4(origin.x, origin.y, 0, 0));
                expected.SetFloat(ScaleProperty, 1f / TextureSize);
                Require(seaMaterial.shader == lakeMaterial.shader && seaMaterial.ComputeCRC() == expected.ComputeCRC(),
                    "The sea material differs outside the three depth properties.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(expected);
            }

            seaRenderer.sharedMaterial = seaMaterial;
            Require(lakeRenderer.sharedMaterial == lakeMaterial && lakeMaterial.GetTexture(HeightProperty) == lakeHeight &&
                    lakeMaterial.ComputeCRC() == lakeCrc,
                "The preview lake no longer points to the original assets.");

            checkpoint = "after-material-memory";
            VerifySameTilemaps(report, "assignment-memory-delta", immediatelyBeforeBake, CaptureTilemaps(preview, "04-after-assignment"));
            Require(HasSha256(PreviewScene, BaselineSceneSha256),
                "The preview file was saved unexpectedly.");
            EditorSceneManager.MarkSceneDirty(preview);
            SaveEvidence("unsaved-preview.txt", "Only the assets have been saved. Scene state for review is in memory.");
            Require(Hash(OfficialScene).SequenceEqual(officialHash) && Hash(BackupScene).SequenceEqual(officialHash) &&
                    lakeFiles.Select((path, index) => Hash(path).SequenceEqual(lakeHashes[index])).All(same => same),
                "The official map, its independent backup, or the lake assets changed while baking.");

            report.result = "passed";
            WriteReport(report);
            Debug.Log("[Sea Depth Preview] PASS. Map_Preview is open in Edit mode with unsaved Scene changes. " +
                      "Sea texture 146x146, origin (9,-131), scale 1/146, linear, bilinear, clamp, uncompressed. " +
                      "Sample depths, material parity, Scene diff, original Scene and lake hashes verified.");
        }
        catch (Exception error)
        {
            report.result = "stopped at " + checkpoint;
            report.failure = error.ToString();
            try
            {
                if (File.Exists(PreviewScene))
                    CopyEvidence("99-before-rollback.unity", PreviewScene);
                WriteReport(report);
            }
            catch (Exception diagnosticError)
            {
                Debug.LogError("[Sea Depth Preview] Could not preserve evidence. Preview retained. " + diagnosticError);
                return;
            }
            try
            {
                if (manager != null && originalManagerMaterial != null)
                {
                    manager.waterMaterial = originalManagerMaterial;
                    manager.saveFolderPath = originalFolder;
                    manager.fileName = originalFileName;
                    manager.useSeaCoast = originalUseSeaCoast;
                    manager.seaCoastCorner = originalCorner;
                    seaRenderer.sharedMaterial = originalRendererMaterial;
                }

                if (previewOpened || SceneManager.GetActiveScene().path == PreviewScene)
                    EditorSceneManager.OpenScene(returnScene, OpenSceneMode.Single);

                if (!string.IsNullOrEmpty(stageGuid) &&
                    AssetDatabase.AssetPathToGUID(StageFolder) == stageGuid)
                {
                    Require(SceneManager.GetActiveScene().path != PreviewScene,
                        "The preview is still open, so its assets were retained.");
                    Require(AssetDatabase.DeleteAsset(StageFolder),
                        "Unity could not clean the owned preview folder.");
                }
            }
            catch (Exception rollbackError)
            {
                Debug.LogError("[Sea Depth Preview] Rollback requires review: " + rollbackError);
            }
            Debug.LogError("[Sea Depth Preview] FAIL: " + error);
        }
    }

    private static bool HasSha256(string path, string expected)
    {
        return File.Exists(path) && BitConverter.ToString(Hash(path)).Replace("-", "").ToLowerInvariant() == expected;
    }

    private static void VerifyOwnedPreviewFolder(string stageGuid)
    {
        Require(AssetDatabase.AssetPathToGUID(StageFolder) == stageGuid && !string.IsNullOrEmpty(stageGuid),
            "Preview folder identity changed.");
        for (var dir = new DirectoryInfo(StageFolder); dir != null; dir = dir.Parent)
        {
            Require((dir.Attributes & FileAttributes.ReparsePoint) == 0,
                "Preview folder path traverses a reparse point.");
            if (string.Equals(dir.FullName, Path.GetFullPath(Application.dataPath), StringComparison.OrdinalIgnoreCase))
                return;
        }
        throw new InvalidOperationException("Preview folder is outside Assets.");
    }

    private static bool IsOwnedPreviewPath(string path, string name)
    {
        return (name == "Map_Preview.unity" || name == "SeaWaterMaterial.mat" || name == "SeaHeightMap.png") &&
            path == StageFolder + "/" + name;
    }

    private static void RequireFreshPreviewAsset(string path, string name)
    {
        Require(IsOwnedPreviewPath(path, name) && !File.Exists(path) && !Directory.Exists(path) &&
                !File.Exists(path + ".meta") && !Directory.Exists(path + ".meta") &&
                string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)),
            "Preview destination is outside the run folder or already exists: " + path);
    }

    private static bool IsReadyPreview(string path, string activePath, int sceneCount, bool loaded, bool dirty)
    {
        return path == PreviewScene && activePath == PreviewScene && sceneCount == 1 && loaded && !dirty;
    }

    private static void VerifyActivePreview(Scene preview)
    {
        Require(IsReadyPreview(preview.path, SceneManager.GetActiveScene().path, SceneManager.sceneCount,
                    preview.isLoaded, preview.isDirty) && !EditorApplication.isPlayingOrWillChangePlaymode &&
                !EditorApplication.isCompiling && !EditorApplication.isUpdating,
            "Only the clean preview scene may be active before the bake.");
    }

    private static void RunPreviewGateTests(SceneReport report)
    {
        Require(HasSha256(BaselineScene, BaselineSceneSha256), "Simulation failed: baseline SHA-256");
        report.simulations.Add("preview baseline SHA-256: PASS");
        Require(!HasSha256(OfficialScene, BaselineSceneSha256), "Simulation failed: official is not the baseline seed");
        report.simulations.Add("preview rejects the official scene as seed: PASS");
        Require(IsOwnedPreviewPath(PreviewScene, "Map_Preview.unity") &&
                IsOwnedPreviewPath(SeaHeightPath, "SeaHeightMap.png") &&
                IsOwnedPreviewPath(SeaMaterialPath, "SeaWaterMaterial.mat"),
            "Simulation failed: output ownership");
        report.simulations.Add("preview owns scene, material and texture destinations: PASS");
        Require(!IsOwnedPreviewPath(LakeHeightPath, "SeaHeightMap.png") &&
                !IsOwnedPreviewPath(LakeMaterialPath, "SeaWaterMaterial.mat") &&
                !IsOwnedPreviewPath(StageFolder + "/../SeaHeightMap.png", "SeaHeightMap.png"),
            "Simulation failed: shared or escaped outputs");
        report.simulations.Add("preview rejects shared and escaped paths: PASS");
        Require(IsReadyPreview(PreviewScene, PreviewScene, 1, true, false) &&
                !IsReadyPreview(PreviewScene, OfficialScene, 1, true, false) &&
                !IsReadyPreview(PreviewScene, PreviewScene, 2, true, false) &&
                !IsReadyPreview(PreviewScene, PreviewScene, 1, true, true) &&
                !IsReadyPreview(PreviewScene, PreviewScene, 1, false, false),
            "Simulation failed: scene guard conditions");
        report.simulations.Add("preview rejects official, multiple, dirty and unloaded scenes: PASS");
    }

    private sealed class MemoryTilemap
    {
        public string name;
        public string tilemap;
        public string transform;
        public string ownerId;
        public string transformId;
        public string parentId;
        public string[] childIds;
        public int tilemapHideFlags;
        public int transformHideFlags;
        public bool prefabInstance;
    }

    private static string MemoryObjectId(UnityEngine.Object obj)
    {
        return obj == null ? "0" : GlobalObjectId.GetGlobalObjectIdSlow(obj).targetObjectId.ToString();
    }

    private static Dictionary<string, MemoryTilemap> CaptureTilemaps(Scene preview, string checkpoint)
    {
        Require(preview.path == PreviewScene && preview.isLoaded && SceneManager.sceneCount == 1 &&
                SceneManager.GetActiveScene().path == PreviewScene && !EditorApplication.isPlayingOrWillChangePlaymode &&
                HasSha256(PreviewScene, BaselineSceneSha256),
            "Memory capture must read the only active, unsaved preview scene in Edit mode.");
        var snapshots = new Dictionary<string, MemoryTilemap>(StringComparer.Ordinal);
        foreach (var tilemap in preview.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Tilemap>(true)))
        {
            string id = GlobalObjectId.GetGlobalObjectIdSlow(tilemap).targetObjectId.ToString();
            Require(id != "0" && tilemap.gameObject.scene == preview, "Unidentified preview Tilemap.");
            var transform = tilemap.transform;
            var snap = new MemoryTilemap { name = tilemap.name, tilemap = EditorJsonUtility.ToJson(tilemap),
                transform = EditorJsonUtility.ToJson(transform), ownerId = MemoryObjectId(tilemap.gameObject),
                transformId = MemoryObjectId(transform), parentId = MemoryObjectId(transform.parent),
                childIds = Enumerable.Range(0, transform.childCount).Select(i => MemoryObjectId(transform.GetChild(i))).ToArray(),
                tilemapHideFlags = (int)tilemap.hideFlags, transformHideFlags = (int)transform.hideFlags,
                prefabInstance = PrefabUtility.IsPartOfPrefabInstance(tilemap.gameObject) };
            Require(!string.IsNullOrEmpty(snap.tilemap) && snap.tilemap != "{}" &&
                    !string.IsNullOrEmpty(snap.transform) && snap.transform != "{}",
                "Unity could not export complete in-memory Tilemap and Transform data for " + tilemap.name);
            snapshots.Add(id, snap);
            SaveEvidence($"{checkpoint}-{id}.tilemap.json", snap.tilemap);
            SaveEvidence($"{checkpoint}-{id}.transform.json", snap.transform);
        }
        Require(snapshots.Count > 0, "No Tilemaps in the current preview.");
        return snapshots;
    }

    private static YamlMappingNode ReadMemoryTilemap(string json)
    {
        var stream = new YamlStream();
        using (var reader = new StringReader(json))
            stream.Load(reader);
        Require(stream.Documents.Count == 1, "Expected exactly one serialized in-memory Tilemap mapping.");
        var root = Map(stream.Documents[0].RootNode);
        // The older synthetic regression fixtures are unwrapped; Unity's actual export is wrapped.
        return Get(root, "Tilemap") is YamlMappingNode tilemap ? tilemap : root;
    }

    private static List<YamlNode> ReadCellSequence(YamlMappingNode map, string field)
    {
        YamlNode n = Get(map, field);
        if (n is YamlSequenceNode sequence)
            return sequence.Children.ToList();
        // Unity YAML writes an empty native map as {}, while its JSON can use [].
        if (n is YamlMappingNode empty && empty.Children.Count == 0 && (field == "m_AnimatedTiles" || field == "m_Tiles"))
            return new List<YamlNode>();
        throw new InvalidDataException("Unity did not expose the complete " + field + " cell sequence.");
    }

    private static Vector3Int ReadMemoryCell(YamlNode item)
    {
        var xyz = Map(Get(Map(item), "first"));
        Require(HasPlainInt32Fields(xyz, "x", "y", "z") ||
                (xyz.Children.Count == 3 && IsPlainNode(xyz) &&
                 xyz.Children.All(pair => pair.Key is YamlScalarNode key &&
                    (key.Style == ScalarStyle.DoubleQuoted || key.Style == ScalarStyle.Plain) &&
                    IsPlainNode(key) && new[] { "x", "y", "z" }.Contains(key.Value) &&
                    pair.Value is YamlScalarNode value && IsPlainScalar(value, value.Value) &&
                    int.TryParse(value.Value, System.Globalization.NumberStyles.AllowLeadingSign,
                        System.Globalization.CultureInfo.InvariantCulture, out _))),
            "Unexpected Tilemap coordinate shape in the in-memory capture.");
        return new Vector3Int(int.Parse(Text(Get(xyz, "x")), System.Globalization.CultureInfo.InvariantCulture),
            int.Parse(Text(Get(xyz, "y")), System.Globalization.CultureInfo.InvariantCulture),
            int.Parse(Text(Get(xyz, "z")), System.Globalization.CultureInfo.InvariantCulture));
    }

    private static uint ReadSpeedBits(YamlNode value)
    {
        Require(value is YamlScalarNode, "Unity did not expose the authored m_AnimationSpeed.");
        var scalar = (YamlScalarNode)value;
        Require(IsPlainScalar(scalar, scalar.Value), "m_AnimationSpeed must be a plain numerical scalar.");
        Require(float.TryParse(scalar.Value, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float speed) &&
                !float.IsNaN(speed) && !float.IsInfinity(speed), "Unable to read precise finite m_AnimationSpeed.");
        return BitConverter.ToUInt32(BitConverter.GetBytes(speed), 0);
    }

    private static bool KnownPreviewSpeedPair(uint before, uint after)
    {
        return (before == 0x40200000 && after == 0x40200001) ||
               (before == 0x40200001 && after == 0x40200000);
    }

    private static void VerifyLoadedTilemaps(SceneReport report, string baselineYaml,
        Dictionary<string, MemoryTilemap> snapshots)
    {
        var liveCalibration = new HashSet<uint>();
        var references = new Dictionary<string, string>(StringComparer.Ordinal);
        var result = new Checkpoint { name = "approved-source-to-opened-memory" };
        report.comparisons.Add(result);
        var docs = ReadDocuments(baselineYaml);
        var tilemapDocs = docs.records.Values.Where(doc => doc.classId == "1839735485").ToArray();
        Require(tilemapDocs.Length == snapshots.Count && tilemapDocs.All(doc => snapshots.ContainsKey(doc.id)),
            "Opening the preview changed the set of Tilemap component IDs.");

        foreach (SceneDocument doc in tilemapDocs)
        {
            MemoryTilemap snap = snapshots[doc.id];
            string owner = docs.FindPath(doc.owner);
            var disk = Map(Get(Map(ParseBody(doc)), "Tilemap"));
            var live = ReadWrappedMemoryObject(snap.tilemap, "Tilemap");
            Require(snap.name == docs.names[doc.owner] && snap.ownerId == doc.owner && !snap.prefabInstance,
                "Unexpected Tilemap owner or prefab state for " + owner);
            ValidateAndRemoveSceneEnvelope(disk, snap.ownerId, snap.tilemapHideFlags);
            VerifyObjectArraySchema(live, "m_TileAssetArray", typeof(TileBase), references);
            VerifyObjectArraySchema(live, "m_TileSpriteArray", typeof(Sprite), references);
            // Calibrate the actual captured JSON reader against independent known Float32 encodings.
            var a = ReadCellSequence(disk, "m_AnimatedTiles");
            var b = ReadCellSequence(live, "m_AnimatedTiles");
            Require(a.Count == b.Count, "Animated cell count changed for " + owner);
            for (int i = 0; i < a.Count; i++)
            {
                Require(ReadMemoryCell(a[i]) == ReadMemoryCell(b[i]), "Animated cell coordinate or order changed for " + owner);
                ObserveKnownLiveSpeed(Get(Map(Get(Map(b[i]), "second")), "m_AnimationSpeed"), liveCalibration);
            }
            CompareSnapshotFields(result, doc, owner, "$/Tilemap", disk, live);

            Require(docs.objectTransforms.TryGetValue(doc.owner, out string tid) && tid == snap.transformId &&
                    docs.parents[tid] == snap.parentId, "Tilemap transform identity or parent changed for " + owner);
            SceneDocument transform = docs.records[tid];
            var diskTransform = Map(Get(Map(ParseBody(transform)), "Transform"));
            ValidateAndRemoveSceneEnvelope(diskTransform, snap.ownerId, snap.transformHideFlags);
            var children = Get(diskTransform, "m_Children") as YamlSequenceNode;
            Require(children != null && children.Children.Select(node => Text(Get(Map(node), "fileID"))).SequenceEqual(snap.childIds) &&
                    Text(Get(Map(Get(diskTransform, "m_Father")), "fileID")) == snap.parentId,
                "Tilemap transform child order or parent changed for " + owner);
            diskTransform.Children.Remove(new YamlScalarNode("m_Children"));
            diskTransform.Children.Remove(new YamlScalarNode("m_Father"));
            CompareSnapshotFields(result, transform, owner, "$/Transform", diskTransform,
                ReadWrappedMemoryObject(snap.transform, "Transform"));
        }

        bool calibrated = liveCalibration.Contains(0x40200000) && liveCalibration.Contains(0x40200001);
        SaveEvidence("live-float32-calibration.txt", "Exact Float32 encodings proved on captured JSON: " +
            $"0x40200000={liveCalibration.Contains(0x40200000)}, 0x40200001={liveCalibration.Contains(0x40200001)}.\n");
        SaveEvidence("live-object-reference-schema.txt", string.Join("\n", references.Select(pair => pair.Key + " " + pair.Value)) + "\n");
        bool eligible = result.differences.All(diff => diff.classification == "preview-opening-speed" ||
                                                        diff.classification == "preview-null-reference-representation");
        bool speedChanged = result.differences.Any(diff => diff.classification == "preview-opening-speed");
        result.result = !eligible ? "strict fail; blocked" :
            speedChanged ? "strict fail; eligible for unsaved-preview memory checkpoint" :
            result.differences.Count > 0 ? "equivalent reference representations" : "strict pass";
        Require(calibrated, "The captured JSON did not demonstrate both exact Float32 sample values.");
        Require(references.ContainsKey("m_TileAssetArray") && references.ContainsKey("m_TileSpriteArray"),
            "The TileBase or Sprite object-reference schema could not be proven.");
        Require(eligible, "Opening the preview changed data outside the approved speed pair and null reference encoding.");
    }

    private static void ObserveKnownLiveSpeed(YamlNode token, HashSet<uint> observed)
    {
        // Calibration constants are independent of the source cell or its prior value.
        string literal = Text(token);
        uint expected;
        switch (literal)
        {
            case "2.5":
                expected = 0x40200000;
                break;
            case "2.5000002":
            case "2.500000238418579":
                expected = 0x40200001;
                break;
            default:
                return;
        }

        Require(ReadSpeedBits(token) == expected, "The captured JSON Float32 calibration lost a bit.");
        observed.Add(expected);
    }

    private static void VerifyObjectArraySchema(YamlMappingNode tilemap, string field, Type expectedType,
        Dictionary<string, string> verified)
    {
        if (verified.ContainsKey(field))
            return;

        // Prove the native field represents this Unity Object type using an actual non-null PPtr in the capture.
        foreach (YamlNode row in ReadCellSequence(tilemap, field))
        {
            if (!(Get(Map(row), "m_Data") is YamlMappingNode target) || target.Children.Count != 3)
                continue;
            string guid = Text(Get(target, "guid"));
            if (!long.TryParse(Text(Get(target, "fileID")), out long fileId) || fileId == 0)
                continue;
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
                continue;

            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset != null && expectedType.IsInstanceOfType(asset) &&
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string assetGuid, out long assetFileId) &&
                    assetGuid == guid && assetFileId == fileId)
                {
                    verified.Add(field, $"{expectedType.FullName}: {guid}/{fileId} ({path})");
                    return;
                }
            }
        }
    }

    private static bool IsZeroObjectReference(YamlMappingNode map, string key)
    {
        if (!IsPlainNode(map) || map.Children.Count != 1)
            return false;

        var pair = map.Children.Single();
        return pair.Key is YamlScalarNode scalar && IsPlainNode(scalar) && scalar.Value == key &&
            (scalar.Style == ScalarStyle.Plain || scalar.Style == ScalarStyle.DoubleQuoted) &&
            IsPlainScalar(pair.Value, "0");
    }

    private static bool IsPreviewNullReference(SceneDocument doc, string path,
        YamlMappingNode disk, YamlMappingNode live)
    {
        return doc.classId == "1839735485" &&
            Regex.IsMatch(path, @"^\$/Tilemap/(?:m_TileAssetArray|m_TileSpriteArray)\[[0-9]+\]/m_Data$") &&
            IsZeroObjectReference(disk, "fileID") && IsZeroObjectReference(live, "instanceID");
    }

    private static YamlMappingNode ReadWrappedMemoryObject(string json, string type)
    {
        var stream = new YamlStream();
        using (var reader = new StringReader(json))
            stream.Load(reader);
        Require(stream.Documents.Count == 1, "Expected one wrapped Unity JSON object.");
        var root = Map(stream.Documents[0].RootNode);
        Require(root.Children.Count == 1 && Get(root, type) is YamlMappingNode,
            "Unexpected Unity JSON wrapper for " + type);
        return Map(Get(root, type));
    }

    private static void ValidateAndRemoveSceneEnvelope(YamlMappingNode disk, string ownerId, int hideFlags)
    {
        Require(Text(Get(disk, "m_ObjectHideFlags")) == hideFlags.ToString(System.Globalization.CultureInfo.InvariantCulture) &&
                Text(Get(Map(Get(disk, "m_GameObject")), "fileID")) == ownerId,
            "Serialized owner or hide flags differ from the live component.");
        foreach (string key in new[] { "m_CorrespondingSourceObject", "m_PrefabInstance", "m_PrefabAsset" })
        {
            var reference = Map(Get(disk, key));
            Require(reference.Children.Count == 1 && Text(Get(reference, "fileID")) == "0",
                "Non-empty prefab reference in " + key);
            disk.Children.Remove(new YamlScalarNode(key));
        }
        disk.Children.Remove(new YamlScalarNode("m_GameObject"));
        disk.Children.Remove(new YamlScalarNode("m_ObjectHideFlags"));
    }

    private static bool IsSnapshotFloat(string path)
    {
        return path == "$/Tilemap/m_AnimationFrameRate" ||
               System.Text.RegularExpressions.Regex.IsMatch(path,
                   @"^\$/Tilemap/(?:m_Color/[rgba]|m_TileAnchor/[xyz]|m_TileOrientationMatrix/e[0-3][0-3]|" +
                   @"m_TileColorArray\[\d+\]/m_Data/[rgba]|m_TileMatrixArray\[\d+\]/m_Data/e[0-3][0-3]|" +
                   @"m_AnimatedTiles\[\d+\]/second/(?:m_AnimationSpeed|m_AnimationTimeOffset))$") ||
               System.Text.RegularExpressions.Regex.IsMatch(path,
                   @"^\$/Transform/m_Local(?:Rotation|Position|Scale|EulerAnglesHint)/[xyzw]$");
    }

    private static Dictionary<string, YamlNode> SnapshotFields(YamlMappingNode map)
    {
        return map.Children.ToDictionary(pair => {
            Require(pair.Key is YamlScalarNode key && IsPlainNode(key) && !string.IsNullOrEmpty(key.Value),
                "Unexpected field key in a Tilemap snapshot.");
            return Text(pair.Key);
        }, pair => pair.Value, StringComparer.Ordinal);
    }

    private static void CompareSnapshotFields(Checkpoint result, SceneDocument doc, string owner, string path,
        YamlNode disk, YamlNode live, string cell = null)
    {
        string diagnosticPath = cell == null ? path : $"{path}, cell {cell}";
        if (disk == null || live == null || !IsPlainNode(disk) || !IsPlainNode(live))
        {
            AddNode(result, doc, owner, diagnosticPath, disk, live, "data");
            return;
        }

        if (disk is YamlMappingNode dm && live is YamlMappingNode lm)
        {
            if (IsPreviewNullReference(doc, path, dm, lm))
            {
                Add(result, doc, owner, diagnosticPath, "{fileID: 0}", "{instanceID: 0}",
                    "preview-null-reference-representation");
                return;
            }

            var d = SnapshotFields(dm);
            var l = SnapshotFields(lm);
            foreach (string key in d.Keys.Concat(l.Keys).Distinct(StringComparer.Ordinal))
            {
                d.TryGetValue(key, out YamlNode dv);
                l.TryGetValue(key, out YamlNode lv);
                CompareSnapshotFields(result, doc, owner, path + "/" + key, dv, lv, cell);
            }
            return;
        }

        if (disk is YamlMappingNode empty && empty.Children.Count == 0 &&
            live is YamlSequenceNode emptyArray && emptyArray.Children.Count == 0 &&
            (path == "$/Tilemap/m_AnimatedTiles" || path == "$/Tilemap/m_Tiles"))
            return;

        if (disk is YamlSequenceNode ds && live is YamlSequenceNode ls)
        {
            for (int i = 0; i < Math.Max(ds.Children.Count, ls.Children.Count); i++)
            {
                YamlNode a = i < ds.Children.Count ? ds.Children[i] : null;
                YamlNode b = i < ls.Children.Count ? ls.Children[i] : null;
                string coordinate = path == "$/Tilemap/m_AnimatedTiles" && a != null
                    ? ReadMemoryCell(a).ToString() : cell;
                CompareSnapshotFields(result, doc, owner, path + "[" + i + "]", a, b, coordinate);
            }
            return;
        }

        if (disk is YamlScalarNode dscalar && live is YamlScalarNode lscalar)
        {
            if (path == "$/Tilemap/m_Enabled" || path == "$/Transform/m_ConstrainProportionsScale")
            {
                if (dscalar.Style == ScalarStyle.Plain && lscalar.Style == ScalarStyle.Plain &&
                    ((dscalar.Value == "1" && lscalar.Value == "true") ||
                     (dscalar.Value == "0" && lscalar.Value == "false")))
                    return;
            }
            else if (path.EndsWith("/serializedVersion", StringComparison.Ordinal) &&
                     dscalar.Style == ScalarStyle.Plain && lscalar.Style == ScalarStyle.DoubleQuoted &&
                     dscalar.Value == lscalar.Value && int.TryParse(dscalar.Value, out _))
                return;
            else if (path.EndsWith("/guid", StringComparison.Ordinal) && dscalar.Value == lscalar.Value &&
                     dscalar.Style == ScalarStyle.Plain && lscalar.Style == ScalarStyle.DoubleQuoted &&
                     System.Text.RegularExpressions.Regex.IsMatch(dscalar.Value, "^[0-9a-f]{32}$"))
                return;
            else if (dscalar.Style == lscalar.Style && dscalar.Value == lscalar.Value)
                return;
            else if (IsSnapshotFloat(path))
            {
                uint before = ReadSpeedBits(dscalar), after = ReadSpeedBits(lscalar);
                if (before == after)
                    return;
                bool approved = path.EndsWith("/second/m_AnimationSpeed", StringComparison.Ordinal) &&
                    KnownPreviewSpeedPair(before, after);
                Add(result, doc, owner, diagnosticPath, $"{Text(dscalar)} (0x{before:X8})",
                    $"{Text(lscalar)} (0x{after:X8})", approved ? "preview-opening-speed" : "data");
                return;
            }
        }
        AddNode(result, doc, owner, diagnosticPath, disk, live, "data");
    }

    private static void VerifySameTilemaps(SceneReport report, string name,
        Dictionary<string, MemoryTilemap> before, Dictionary<string, MemoryTilemap> after)
    {
        var result = new Checkpoint { name = name };
        report.comparisons.Add(result);
        foreach (string id in before.Keys.Concat(after.Keys).Distinct())
        {
            before.TryGetValue(id, out MemoryTilemap a);
            after.TryGetValue(id, out MemoryTilemap b);
            if (a != null && b != null && a.name == b.name && a.tilemap == b.tilemap && a.transform == b.transform &&
                a.ownerId == b.ownerId && a.transformId == b.transformId && a.parentId == b.parentId &&
                a.tilemapHideFlags == b.tilemapHideFlags && a.transformHideFlags == b.transformHideFlags &&
                a.prefabInstance == b.prefabInstance &&
                (a.childIds ?? Array.Empty<string>()).SequenceEqual(b.childIds ?? Array.Empty<string>()))
                continue;

            var doc = new SceneDocument { id = id, classId = "1839735485", component = "Tilemap" };
            if (a == null || b == null)
            {
                Add(result, doc, (a ?? b).name, "$component", a?.name, b?.name, "data");
                continue;
            }

            if (a.tilemap != b.tilemap)
            {
                var left = ReadCellSequence(ReadMemoryTilemap(a.tilemap), "m_AnimatedTiles");
                var right = ReadCellSequence(ReadMemoryTilemap(b.tilemap), "m_AnimatedTiles");
                for (int i = 0; i < Math.Min(left.Count, right.Count); i++)
                {
                    Vector3Int cell = ReadMemoryCell(left[i]);
                    if (cell != ReadMemoryCell(right[i]))
                        continue;
                    YamlNode oldSpeed = Get(Map(Get(Map(left[i]), "second")), "m_AnimationSpeed");
                    YamlNode newSpeed = Get(Map(Get(Map(right[i]), "second")), "m_AnimationSpeed");
                    uint oldBits = ReadSpeedBits(oldSpeed);
                    uint newBits = ReadSpeedBits(newSpeed);
                    if (oldBits != newBits)
                        Add(result, doc, a.name, $"$/Tilemap/m_AnimatedTiles[{i}]/second/m_AnimationSpeed, cell {cell}",
                            $"{Text(oldSpeed)} (0x{oldBits:X8})", $"{Text(newSpeed)} (0x{newBits:X8})", "data");
                }
                Add(result, doc, a.name, "$/Tilemap", "previous raw snapshot", "different raw snapshot", "data");
            }
            if (a.transform != b.transform)
                Add(result, doc, a.name, "$/Transform", "previous raw snapshot", "different raw snapshot", "data");
            if (a.name != b.name)
                Add(result, doc, a.name, "$name", a.name, b.name, "data");
        }
        result.result = result.differences.Count == 0 ? "equivalent within scope" : "different";
        Require(result.differences.Count == 0, "Tilemap memory changed during " + name);
    }

    private static void RunMemoryPreviewTests(SceneReport report)
    {
        const string json = "{\"m_AnimatedTiles\":[{\"first\":{\"x\":2,\"y\":-3,\"z\":0},\"second\":{\"m_AnimationSpeed\":2.5}}," +
            "{\"first\":{\"x\":3,\"y\":-3,\"z\":0},\"second\":{\"m_AnimationSpeed\":2.5000002}}]}";
        var entries = ReadCellSequence(ReadMemoryTilemap(json), "m_AnimatedTiles");
        Require(ReadSpeedBits(Get(Map(Get(Map(entries[0]), "second")), "m_AnimationSpeed")) == 0x40200000 &&
                ReadSpeedBits(Get(Map(Get(Map(entries[1]), "second")), "m_AnimationSpeed")) == 0x40200001,
            "Simulation failed: memory reader loses a Float32 bit.");
        report.simulations.Add("memory reader preserves both Float32 bit patterns: PASS");
        Require(ReadMemoryCell(entries[0]) == new Vector3Int(2, -3, 0) &&
                ReadMemoryCell(entries[1]) == new Vector3Int(3, -3, 0),
            "Simulation failed: memory reader changed the Tilemap coordinates.");
        report.simulations.Add("memory reader preserves cell coordinates and order: PASS");

        var snapshots = new Dictionary<string, MemoryTilemap> {
            { "91", new MemoryTilemap { name = "Test", tilemap = json, transform = "{}" } }
        };
        var comparison = new SceneReport();
        VerifySameTilemaps(comparison, "simulation-identical-memory", snapshots, snapshots);
        report.simulations.Add("memory guard accepts identical snapshots: PASS");

        var altered = new Dictionary<string, MemoryTilemap> {
            { "91", new MemoryTilemap { name = "Test", tilemap = json.Replace(":2.5000002", ":2.5"), transform = "{}" } }
        };
        bool rejected = false;
        var oneBit = new SceneReport();
        try
        {
            VerifySameTilemaps(oneBit, "simulation-changed-memory", snapshots, altered);
        }
        catch (InvalidOperationException)
        {
            rejected = oneBit.comparisons.Single().differences.Any(diff =>
                diff.field.Contains("m_AnimationSpeed") &&
                diff.before.EndsWith("(0x40200001)", StringComparison.Ordinal) &&
                diff.after.EndsWith("(0x40200000)", StringComparison.Ordinal));
        }
        Require(rejected, "Simulation failed: a single Float32 bit was not diagnosed.");
        report.simulations.Add("memory guard rejects a one-bit Float32 change: PASS");

        string wrapped = "{\"Tilemap\":" + json + "}";
        var live = ReadWrappedMemoryObject(wrapped, "Tilemap");
        var liveRows = ReadCellSequence(live, "m_AnimatedTiles");
        Require(liveRows.Count == 2 && ReadMemoryCell(liveRows[0]) == new Vector3Int(2, -3, 0) &&
                ReadSpeedBits(Get(Map(Get(Map(liveRows[1]), "second")), "m_AnimationSpeed")) == 0x40200001,
            "Simulation failed: real Unity Tilemap wrapper.");
        report.simulations.Add("live Unity Tilemap JSON wrapper preserves cells and Float32 bits: PASS");

        var doc = new SceneDocument { id = "91", classId = "1839735485", component = "Tilemap" };
        var delta = new Checkpoint();
        CompareSnapshotFields(delta, doc, "Test", "$/Tilemap", live,
            ReadWrappedMemoryObject(wrapped.Replace(":2.5000002", ":2.5"), "Tilemap"));
        Require(delta.differences.Count == 1 && delta.differences[0].classification == "preview-opening-speed" &&
                delta.differences[0].before.EndsWith("(0x40200001)") && delta.differences[0].after.EndsWith("(0x40200000)"),
            "Simulation failed: authorized opening speed must be reported as a bit difference.");
        report.simulations.Add("approved opening Float32 change remains an explicit strict difference: PASS");

        var blocked = new Checkpoint();
        CompareSnapshotFields(blocked, doc, "Test", "$/Tilemap", live,
            ReadWrappedMemoryObject(wrapped.Replace(":2.5000002", ":3.0").Replace("\"x\":2", "\"x\":4"), "Tilemap"));
        Require(blocked.differences.Count == 2 && blocked.differences.All(d => d.classification == "data"),
            "Simulation failed: unapproved opening speed or coordinate change was accepted.");
        report.simulations.Add("unapproved opening Float32 and coordinate changes block bake: PASS");

        var stable = new Dictionary<string, MemoryTilemap> {
            { "91", new MemoryTilemap { name = "Test", tilemap = wrapped, transform = "{}" } }
        };
        VerifySameTilemaps(new SceneReport(), "simulation-stable-wrapped-memory", stable, stable);
        report.simulations.Add("consecutive matching wrapped snapshots pass the stability gate: PASS");

        var emptyYaml = ReadWrappedMemoryObject("{\"Tilemap\":{\"m_Tiles\":{},\"m_AnimatedTiles\":{}}}", "Tilemap");
        var emptyJson = ReadWrappedMemoryObject("{\"Tilemap\":{\"m_Tiles\":[],\"m_AnimatedTiles\":[]}}", "Tilemap");
        var emptyResult = new Checkpoint();
        CompareSnapshotFields(emptyResult, doc, "Test", "$/Tilemap", emptyYaml, emptyJson);
        Require(emptyResult.differences.Count == 0 &&
                ReadCellSequence(emptyYaml, "m_Tiles").Count == 0 && ReadCellSequence(emptyYaml, "m_AnimatedTiles").Count == 0,
            "Simulation failed: known empty Tilemap container representations.");
        report.simulations.Add("empty tile and animation maps match Unity empty arrays: PASS");

        var observed = new HashSet<uint>();
        var calibration = ReadWrappedMemoryObject(
            "{\"Tilemap\":{\"m_AnimatedTiles\":[{\"second\":{\"m_AnimationSpeed\":2.5}}," +
            "{\"second\":{\"m_AnimationSpeed\":2.500000238418579}}]}}", "Tilemap");
        foreach (YamlNode row in ReadCellSequence(calibration, "m_AnimatedTiles"))
            ObserveKnownLiveSpeed(Get(Map(Get(Map(row), "second")), "m_AnimationSpeed"), observed);
        Require(observed.SetEquals(new uint[] { 0x40200000, 0x40200001 }),
            "Simulation failed: actual JSON renderings of both Float32 samples must calibrate independently.");
        report.simulations.Add("live Float32 calibration does not require a source cell to keep its speed: PASS");

        const string nullPath = "$/Tilemap/m_TileAssetArray[0]/m_Data";
        YamlMappingNode absentDisk = ReadWrappedMemoryObject("{\"Tilemap\":{\"fileID\":0}}", "Tilemap");
        YamlMappingNode absentLive = ReadWrappedMemoryObject("{\"Tilemap\":{\"instanceID\":0}}", "Tilemap");
        var referenceResult = new Checkpoint();
        CompareSnapshotFields(referenceResult, doc, "Test", nullPath, absentDisk, absentLive);
        Require(referenceResult.differences.Count == 1 && referenceResult.differences[0].classification ==
                "preview-null-reference-representation", "Simulation failed: known typed null reference encoding.");
        report.simulations.Add("known TileBase null Object reference encoding: PASS");

        Require(IsPreviewNullReference(doc, "$/Tilemap/m_TileSpriteArray[3]/m_Data", absentDisk, absentLive) &&
                !IsPreviewNullReference(doc, "$/Tilemap/m_TileColorArray[3]/m_Data", absentDisk, absentLive) &&
                !IsPreviewNullReference(new SceneDocument { classId = "114" }, nullPath, absentDisk, absentLive),
            "Simulation failed: null reference path or Unity class scope.");
        report.simulations.Add("null equivalence is limited to known TileBase and Sprite paths: PASS");

        foreach (string nonNull in new[] { "{\"instanceID\":4}", "{\"instanceID\":\"0\"}", "{\"instanceID\":0,\"guid\":\"abc\"}" })
        {
            var other = ReadWrappedMemoryObject("{\"Tilemap\":" + nonNull + "}", "Tilemap");
            Require(!IsPreviewNullReference(doc, nullPath, absentDisk, other),
                "Simulation failed: invalid, non-null, or differently typed live reference was accepted.");
        }
        var differentDisk = ReadWrappedMemoryObject("{\"Tilemap\":{\"fileID\":560583496}}", "Tilemap");
        Require(!IsPreviewNullReference(doc, nullPath, differentDisk, absentLive),
            "Simulation failed: a non-null serialized reference was accepted.");
        report.simulations.Add("nonzero and malformed Object references remain strict: PASS");
    }

    private static TilemapRenderer ValidateObjects(Scene scene, Material lakeMaterial,
        out Tilemap sea, out TilemapRenderer seaRenderer, out WaterHeightmapGenerator manager)
    {
        GameObject grid = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Water_Grid");
        Require(grid != null && grid.activeInHierarchy && grid.GetComponent<Grid>() != null,
            "Water_Grid is missing or inactive.");
        sea = FindComponent<Tilemap>(grid, "TM_Sae");
        seaRenderer = FindComponent<TilemapRenderer>(grid, "TM_Sae");
        TilemapRenderer lakeRenderer = FindComponent<TilemapRenderer>(grid, "TM_LkeWa");
        manager = FindComponent<WaterHeightmapGenerator>(grid, "WaterManager");
        Require(seaRenderer.enabled && lakeRenderer.enabled && manager.enabled &&
                seaRenderer.sharedMaterial == lakeMaterial && lakeRenderer.sharedMaterial == lakeMaterial &&
                manager.waterTilemap == sea && manager.waterMaterial == lakeMaterial &&
                manager.maxShoreDistance == 6 && !manager.useSeaCoast && manager.seaCoastCorner == Vector2Int.zero &&
                manager.saveFolderPath == WaterFolder && manager.fileName == Path.GetFileName(LakeHeightPath),
            "The WaterManager or tilemap configuration has changed.");
        Require(GlobalObjectId.GetGlobalObjectIdSlow(seaRenderer).targetObjectId == SeaRendererFileId &&
                GlobalObjectId.GetGlobalObjectIdSlow(manager).targetObjectId == ManagerFileId,
            "The local file IDs of the intended components have changed.");

        Vector3 origin = sea.CellToWorld(OriginCell);
        Require(origin == new Vector3(9, -131, 0) &&
                sea.CellToWorld(OriginCell + Vector3Int.right) - origin == Vector3.right &&
                sea.CellToWorld(OriginCell + Vector3Int.up) - origin == Vector3.up &&
                Samples.All(sea.HasTile), "The sea grid or tested shoreline cells have changed.");
        return lakeRenderer;
    }

    private static T FindComponent<T>(GameObject root, string childName) where T : Component
    {
        Transform child = root.transform.Find(childName);
        Require(child != null && child.gameObject.activeInHierarchy, "Missing active object: " + childName);
        T component = child.GetComponent<T>();
        Require(component != null, "Missing " + typeof(T).Name + " on " + childName);
        return component;
    }

    private static void VerifyPixels(string path)
    {
        var pixels = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        try
        {
            byte[] png = File.ReadAllBytes(path);
            Require(png.Length > 29 && png.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) &&
                    png[24] == 8 && png[25] == 6, "Expected a PNG with 8-bit RGBA data.");
            Require(ImageConversion.LoadImage(pixels, png) &&
                    pixels.width == TextureSize && pixels.height == TextureSize,
                "The PNG could not be read at the expected dimensions.");
            Color32[] data = pixels.GetPixels32();
            Require(data.All(pixel => pixel.r == pixel.g && pixel.g == pixel.b && pixel.a == 255),
                "Depth should be encoded in grayscale RGB with opaque alpha.");
            var histogram = data.GroupBy(pixel => pixel.r).OrderBy(group => group.Key)
                .ToDictionary(group => group.Key, group => group.Count());
            int[] expectedLevels = Enumerable.Range(0, 7).Select(level => Mathf.RoundToInt(255f * level / 6)).ToArray();
            Require(data.Length == TextureSize * TextureSize &&
                    histogram.Keys.Select(value => (int)value).OrderBy(value => value).SequenceEqual(expectedLevels),
                "The heightmap is empty, uniform, or its depth levels do not match the sea bake.");
            SaveEvidence("depth-pixel-distribution.txt", string.Join("\n", histogram.Select(level =>
                level.Key + ": " + level.Value)) + "\n");
            byte[] sampled = Samples.Select(cell =>
                data[(cell.y - OriginCell.y) * TextureSize + cell.x - OriginCell.x].r).ToArray();
            Require(sampled.SequenceEqual(new byte[] { 0, 128, 255, 255, 255, 0, 255 }),
                "The depth direction or open-ocean edges do not match the accepted sample cells.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }

    private static byte[] Hash(string path)
    {
        using (SHA256 algorithm = SHA256.Create())
        using (FileStream stream = File.OpenRead(path))
            return algorithm.ComputeHash(stream);
    }

    [Serializable]
    private sealed class SceneReport
    {
        public string result = "running";
        public string failure;
        public List<string> simulations = new List<string>();
        public List<Checkpoint> comparisons = new List<Checkpoint>();
    }

    [Serializable]
    private sealed class Checkpoint
    {
        public string name;
        public string result = "running";
        public List<Difference> differences = new List<Difference>();
    }

    [Serializable]
    private sealed class Difference
    {
        public string classification;
        public string gameObject;
        public string component;
        public string unityClassId;
        public string localFileId;
        public string field;
        public string beforeType;
        public string afterType;
        public string before;
        public string after;
    }

    private sealed class SceneDocument
    {
        public string id;
        public string classId;
        public string headerSuffix;
        public string body;
        public string component;
        public string owner;
    }

    private sealed class DocumentSet
    {
        public string header;
        public List<string> order = new List<string>();
        public Dictionary<string, SceneDocument> records = new Dictionary<string, SceneDocument>();
        public Dictionary<string, string> names = new Dictionary<string, string>();
        public Dictionary<string, string> transforms = new Dictionary<string, string>();
        public Dictionary<string, string> parents = new Dictionary<string, string>();
        public Dictionary<string, string> objectTransforms = new Dictionary<string, string>();

        public string FindPath(string owner)
        {
            if (!names.TryGetValue(owner, out string name))
                return owner == "" ? "(scene or unowned)" : "GameObject #" + owner;
            var parts = new List<string> { name };
            var seen = new HashSet<string>();
            while (objectTransforms.TryGetValue(owner, out string transform) && seen.Add(transform) &&
                   parents.TryGetValue(transform, out string parent) &&
                   transforms.TryGetValue(parent, out owner) && names.TryGetValue(owner, out name))
                parts.Add(name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }

    private static string ReadScene(string path)
    {
        return File.ReadAllText(path);
    }

    private static void CopyEvidence(string fileName, string source)
    {
        File.Copy(source, Path.Combine(Diagnostics, fileName), false);
    }

    private static void SaveEvidence(string fileName, string content)
    {
        string path = Path.Combine(Diagnostics, fileName);
        using (var stream = new FileStream(path, FileMode.CreateNew))
        using (var writer = new StreamWriter(stream))
            writer.Write(content);
    }

    private static void WriteReport(SceneReport report)
    {
        SaveEvidence("report.json", JsonUtility.ToJson(report, true));
        var summary = new System.Text.StringBuilder(report.result).AppendLine();
        foreach (string test in report.simulations)
            summary.AppendLine("Simulation: " + test);
        foreach (Checkpoint comparison in report.comparisons)
        {
            summary.AppendLine(comparison.name + ": " + comparison.result);
            foreach (Difference diff in comparison.differences)
                summary.AppendLine($"{diff.classification}: {diff.gameObject} | {diff.component} " +
                    $"[{diff.unityClassId}/{diff.localFileId}] {diff.field}: " +
                    $"{diff.beforeType} {diff.before} -> {diff.afterType} {diff.after}");
        }
        if (!string.IsNullOrEmpty(report.failure))
            summary.AppendLine(report.failure);
        SaveEvidence("summary.txt", summary.ToString());
    }

    private static DocumentSet ReadDocuments(string yaml)
    {
        string text = yaml.Replace("\r\n", "\n");
        MatchCollection headers = Regex.Matches(text, @"(?m)^--- !u!(\d+) &(-?\d+)( stripped)?[ \t]*\n");
        Require(headers.Count > 0 && Regex.Matches(text, @"(?m)^---(?: |$)").Count == headers.Count,
            "A Unity YAML document header could not be parsed.");
        var set = new DocumentSet { header = text.Substring(0, headers[0].Index) };
        for (int i = 0; i < headers.Count; i++)
        {
            Match header = headers[i];
            int start = header.Index + header.Length;
            int end = i + 1 < headers.Count ? headers[i + 1].Index : text.Length;
            string body = text.Substring(start, end - start);
            string component = Regex.Match(body, @"\A([^:\n]+):").Groups[1].Value;
            Require(component.Length != 0, "Cannot identify Unity YAML component " + header.Groups[2].Value);
            string id = header.Groups[2].Value;
            string owner = header.Groups[1].Value == "1" ? id : FindId(body, "m_GameObject");
            if (component == "MonoBehaviour")
            {
                string script = Regex.Match(body, @"(?m)^  m_EditorClassIdentifier: *([^\n]*)").Groups[1].Value;
                if (string.IsNullOrWhiteSpace(script))
                    script = Regex.Match(body, @"(?m)^  m_Script: *([^\n]*)").Groups[1].Value;
                component += " " + script.Trim();
            }
            set.records.Add(id, new SceneDocument { id = id, classId = header.Groups[1].Value,
                headerSuffix = header.Groups[3].Value, body = body, component = component, owner = owner });
            set.order.Add(id);
            if (header.Groups[1].Value == "1")
                set.names.Add(id, Regex.Match(body, @"(?m)^  m_Name: *([^\n]*)").Groups[1].Value);
            if (header.Groups[1].Value == "4" || header.Groups[1].Value == "224")
            {
                set.transforms.Add(id, owner);
                set.parents.Add(id, FindId(body, "m_Father"));
                if (owner.Length != 0)
                    set.objectTransforms.Add(owner, id);
            }
        }
        return set;
    }

    private static string FindId(string body, string key)
    {
        return Regex.Match(body, @"(?m)^  " + key + @": *\{fileID: *(-?\d+)\}").Groups[1].Value;
    }

    private static YamlNode ParseBody(SceneDocument doc)
    {
        var stream = new YamlStream();
        try
        {
            using (var reader = new StringReader(doc.body))
                stream.Load(reader);
            Require(stream.Documents.Count == 1, "Expected exactly one Unity YAML object.");
            return stream.Documents[0].RootNode;
        }
        catch (Exception error)
        {
            throw new InvalidDataException("Cannot parse " + doc.component + " #" + doc.id, error);
        }
    }

    private static void CompareCheckpoint(SceneReport report, string label,
        string before, string after, bool baked, string seaGuid)
    {
        var result = new Checkpoint { name = label };
        report.comparisons.Add(result);
        try
        {
            CompareScenes(result, before, after, baked, seaGuid);
            result.result = result.differences.Any(delta =>
                delta.classification != "representation" && delta.classification != "authorized")
                ? "different" : "equivalent within scope";
        }
        catch (Exception error)
        {
            result.result = "unclassified";
            result.differences.Add(new Difference { classification = "unclassified", field = "$",
                after = error.ToString() });
        }
        Require(result.result == "equivalent within scope", "Scene comparison stopped at " + label);
    }

    private static void CompareScenes(Checkpoint result, string before, string after, bool baked, string seaGuid)
    {
        DocumentSet left = ReadDocuments(before), right = ReadDocuments(after);
        if (before != after && before.Replace("\r\n", "\n") == after.Replace("\r\n", "\n"))
            result.differences.Add(new Difference { classification = "representation", field = "$lineEndings",
                before = "line endings in source", after = "line endings in copy" });
        if (left.header != right.header)
            result.differences.Add(new Difference { classification = "unclassified", field = "$yamlDirectives",
                before = left.header, after = right.header });
        foreach (string id in left.order.Concat(right.order).Distinct())
        {
            left.records.TryGetValue(id, out SceneDocument a);
            right.records.TryGetValue(id, out SceneDocument b);
            SceneDocument doc = a ?? b;
            string owner = (a != null ? left : right).FindPath(doc.owner);
            if (a == null || b == null)
            {
                Add(result, doc, owner, "$component", a?.component, b?.component,
                    a == null ? "component-added-or-remapped" : "component-removed-or-remapped");
                continue;
            }
            if (a.classId != b.classId || a.headerSuffix != b.headerSuffix)
            {
                Add(result, doc, owner, "$yamlObjectHeader", a.classId + a.headerSuffix,
                    b.classId + b.headerSuffix, "unclassified");
                continue;
            }
            bool target = baked && (id == SeaRendererFileId.ToString() || id == ManagerFileId.ToString());
            if (a.body == b.body && !target)
                continue;
            int first = result.differences.Count;
            YamlNode an = ParseBody(a), bn = ParseBody(b);
            if (target)
                ValidateAndMask(result, doc, owner, an, bn, seaGuid);
            else if (id == ManagerFileId.ToString())
                AlignKnownManagerDefaults(result, doc, owner, an, bn);
            CompareNode(result, doc, owner, "$", an, bn);
            if (first == result.differences.Count && a.body != b.body)
                Add(result, doc, owner, "$yaml", "serialized form", "same typed fields and references",
                    "representation");
        }
        if (left.order.Count == right.order.Count && left.records.Keys.All(right.records.ContainsKey) &&
            !left.order.SequenceEqual(right.order))
            result.differences.Add(new Difference { classification = "representation", field = "$documentOrder",
                before = string.Join(",", left.order), after = string.Join(",", right.order) });
    }

    private static YamlMappingNode Map(YamlNode n)
    {
        Require(n is YamlMappingNode, "Expected a mapping node.");
        return (YamlMappingNode)n;
    }

    private static YamlNode Get(YamlMappingNode node, string key)
    {
        node.Children.TryGetValue(new YamlScalarNode(key), out YamlNode value);
        return value;
    }

    private static string Text(YamlNode node)
    {
        Require(node is YamlScalarNode, "Expected a scalar node.");
        return ((YamlScalarNode)node).Value;
    }

    private static void Expect(YamlMappingNode node, string key, string value)
    {
        var scalar = Get(node, key) as YamlScalarNode;
        string expectedKind = key == "guid" || key == "fileName" || key == "saveFolderPath"
            ? "string" : "integer";
        Require(scalar != null && string.IsNullOrEmpty(scalar.Anchor) && string.IsNullOrEmpty(scalar.Tag) &&
                scalar.Value == value && (ScalarKind(scalar) == expectedKind ||
                (expectedKind == "string" && ScalarKind(scalar) == "unity-plain")),
            "Unexpected value or type for " + key);
    }

    private static void AlignKnownManagerDefaults(Checkpoint result, SceneDocument doc, string owner,
        YamlNode before, YamlNode after)
    {
        if (!IsWaterHeightmapGenerator(before) || !IsWaterHeightmapGenerator(after))
            return;

        var left = Map(Get(Map(before), "MonoBehaviour"));
        var right = Map(Get(Map(after), "MonoBehaviour"));
        YamlNode leftCoast = Get(left, "useSeaCoast"), rightCoast = Get(right, "useSeaCoast");
        if ((leftCoast == null) != (rightCoast == null) && IsPlainScalar(leftCoast ?? rightCoast, "0"))
        {
            Add(result, doc, owner, "$/MonoBehaviour/useSeaCoast",
                leftCoast == null ? "(implicit 0)" : "0", rightCoast == null ? "(implicit 0)" : "0",
                "representation");
            (leftCoast == null ? right : left).Children.Remove(new YamlScalarNode("useSeaCoast"));
        }

        YamlNode leftCorner = Get(left, "seaCoastCorner"), rightCorner = Get(right, "seaCoastCorner");
        if ((leftCorner == null) != (rightCorner == null) &&
            (leftCorner ?? rightCorner) is YamlMappingNode corner &&
            HasPlainInt32Fields(corner, "x", "y") &&
            IsPlainScalar(Get(corner, "x"), "0") && IsPlainScalar(Get(corner, "y"), "0"))
        {
            Add(result, doc, owner, "$/MonoBehaviour/seaCoastCorner",
                leftCorner == null ? "(implicit {x: 0, y: 0})" : "{x: 0, y: 0}",
                rightCorner == null ? "(implicit {x: 0, y: 0})" : "{x: 0, y: 0}", "representation");
            (leftCorner == null ? right : left).Children.Remove(new YamlScalarNode("seaCoastCorner"));
        }
    }

    private static bool IsWaterHeightmapGenerator(YamlNode root)
    {
        return root is YamlMappingNode mapping && IsPlainNode(mapping) &&
            Get(mapping, "MonoBehaviour") is YamlMappingNode manager && IsPlainNode(manager) &&
            IsPlainScalar(Get(manager, "m_EditorClassIdentifier"), "Assembly-CSharp::WaterHeightmapGenerator") &&
            Get(manager, "m_Script") is YamlMappingNode script && IsPlainNode(script) &&
            script.Children.Count == 3 &&
            script.Children.Keys.All(key => key is YamlScalarNode scalar && IsPlainScalar(key, scalar.Value)) &&
            IsPlainScalar(Get(script, "fileID"), "11500000") &&
            IsPlainScalar(Get(script, "guid"), "73161122ca3d9914b9396066dcae7305") &&
            IsPlainScalar(Get(script, "type"), "3");
    }

    private static bool IsPlainNode(YamlNode node)
    {
        return string.IsNullOrEmpty(node.Tag) && string.IsNullOrEmpty(node.Anchor);
    }

    private static bool IsPlainScalar(YamlNode node, string value)
    {
        return node is YamlScalarNode scalar && IsPlainNode(scalar) &&
            scalar.Style == ScalarStyle.Plain && scalar.Value == value;
    }

    private static void ValidateReference(YamlNode n, string guid)
    {
        var reference = Map(n);
        Require(reference.Children.Count == 3, "Unexpected material reference shape.");
        Expect(reference, "fileID", "2100000");
        Expect(reference, "guid", guid);
        Expect(reference, "type", "2");
    }

    private static void ValidateAndMask(Checkpoint result, SceneDocument doc, string owner,
        YamlNode before, YamlNode after, string seaGuid)
    {
        string lakeGuid = AssetDatabase.AssetPathToGUID(LakeMaterialPath);
        if (doc.id == SeaRendererFileId.ToString())
        {
            var a = Get(Map(Get(Map(before), "TilemapRenderer")), "m_Materials") as YamlSequenceNode;
            var b = Get(Map(Get(Map(after), "TilemapRenderer")), "m_Materials") as YamlSequenceNode;
            Require(a != null && b != null && a.Children.Count > 0 && a.Children.Count == b.Children.Count,
                "The material list shape changed.");
            ValidateReference(a.Children[0], lakeGuid);
            ValidateReference(b.Children[0], seaGuid);
            Add(result, doc, owner, "$/TilemapRenderer/m_Materials[0]", lakeGuid, seaGuid, "authorized");
            b.Children[0] = a.Children[0];
            return;
        }

        var left = Map(Get(Map(before), "MonoBehaviour"));
        var right = Map(Get(Map(after), "MonoBehaviour"));
        ValidateReference(Get(left, "waterMaterial"), lakeGuid);
        ValidateReference(Get(right, "waterMaterial"), seaGuid);
        Expect(left, "fileName", Path.GetFileName(LakeHeightPath));
        Expect(left, "saveFolderPath", WaterFolder);
        Expect(right, "fileName", Path.GetFileName(SeaHeightPath));
        Expect(right, "saveFolderPath", StageFolder);
        Expect(right, "useSeaCoast", "1");
        var corner = Map(Get(right, "seaCoastCorner"));
        Require(corner.Children.Count == 2, "Unexpected sea coast corner shape.");
        Expect(corner, "x", CoastCorner.x.ToString());
        Expect(corner, "y", CoastCorner.y.ToString());
        foreach (string key in new[] { "waterMaterial", "fileName", "saveFolderPath", "useSeaCoast", "seaCoastCorner" })
        {
            var n = new YamlScalarNode(key);
            Add(result, doc, owner, "$/MonoBehaviour/" + key, Show(Get(left, key)),
                Show(Get(right, key)), "authorized");
            left.Children.Remove(n);
            right.Children.Remove(n);
        }
    }

    private static Dictionary<string, YamlNode> Keys(
        SceneDocument doc, string path, YamlMappingNode mapping)
    {
        var keys = new Dictionary<string, YamlNode>(StringComparer.Ordinal);
        foreach (var pair in mapping.Children)
        {
            var key = pair.Key as YamlScalarNode;
            Require(key != null && string.IsNullOrEmpty(key.Anchor) && string.IsNullOrEmpty(key.Tag) &&
                    key.Value != null, "Unsupported mapping key in " + doc.component + " " + path);
            Require(IsOrdinaryFieldName(key.Value) ||
                    (key.Value == "y" && key.Style == ScalarStyle.Plain &&
                        HasVerifiedCoordinateShape(doc, path, mapping)),
                "Unsupported or ambiguous mapping key '" + key.Value + "' (" + key.Style +
                ") in " + doc.component + " #" + doc.id + " " + path);
            keys.Add(key.Value, pair.Value);
        }

        return keys;
    }

    private static bool IsOrdinaryFieldName(string name)
    {
        // A field name is independent of the YAML style used for scalar values.
        return Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z0-9_]*$") &&
            !Regex.IsMatch(name, @"^(true|false|yes|no|on|off|y|n|null)$", RegexOptions.IgnoreCase);
    }

    private static bool HasVerifiedCoordinateShape(SceneDocument doc, string path, YamlMappingNode mapping)
    {
        if (IsTilemapCellPath(doc, path))
            return HasPlainInt32Fields(mapping, "x", "y", "z");

        string shape = VerifiedCoordinateShape(doc, path);
        if (shape == null)
            return false;

        string[] expected = shape.Split(',');
        return mapping.Children.Count == expected.Length && mapping.Children.All(pair =>
            pair.Key is YamlScalarNode key && key.Style == ScalarStyle.Plain &&
            string.IsNullOrEmpty(key.Tag) && string.IsNullOrEmpty(key.Anchor) &&
            expected.Contains(key.Value, StringComparer.Ordinal) &&
            pair.Value is YamlScalarNode number && number.Style == ScalarStyle.Plain &&
            string.IsNullOrEmpty(number.Tag) && string.IsNullOrEmpty(number.Anchor) &&
            Regex.IsMatch(number.Value ?? "", @"^[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?$"));
    }

    private static string VerifiedCoordinateShape(SceneDocument doc, string path)
    {
        switch (path)
        {
            case "$/Transform/m_LocalPosition":
            case "$/Transform/m_LocalScale":
            case "$/Transform/m_LocalEulerAnglesHint":
                return doc.classId == "4" ? "x,y,z" : null;
            case "$/Transform/m_LocalRotation":
                return doc.classId == "4" ? "x,y,z,w" : null;
            case "$/Camera/m_Curvature":
            case "$/Camera/m_SensorSize":
            case "$/Camera/m_LensShift":
                return doc.classId == "20" ? "x,y" : null;
            case "$/Camera/m_NormalizedViewPortRect":
                return doc.classId == "20" ? "serializedVersion,x,y,width,height" : null;
            case "$/Grid/m_CellSize":
            case "$/Grid/m_CellGap":
                return doc.classId == "156049354" ? "x,y,z" : null;
            case "$/TilemapRenderer/m_ChunkSize":
            case "$/TilemapRenderer/m_ChunkCullingBounds":
                return doc.classId == "483693784" ? "x,y,z" : null;
            case "$/Tilemap/m_Origin":
            case "$/Tilemap/m_Size":
            case "$/Tilemap/m_TileAnchor":
                return doc.classId == "1839735485" ? "x,y,z" : null;
        }

        if (IsVerifiedMonoBehaviour(doc, "519420030", "a79441f348de89743a2939f4d699eac1") &&
            (path == "$/MonoBehaviour/m_ScreenSizeOverride" || path == "$/MonoBehaviour/m_ScreenCoordScaleBias"))
            return "x,y,z,w";

        if (IsVerifiedMonoBehaviour(doc, "619394801", "073797afb82c5a1438f328866b10b3f0"))
        {
            if (path == "$/MonoBehaviour/m_LocalBounds/m_Center" ||
                path == "$/MonoBehaviour/m_LocalBounds/m_Extent" ||
                Regex.IsMatch(path, @"^\$/MonoBehaviour/m_ShapePath\[\d+\]$"))
                return "x,y,z";
            if (path == "$/MonoBehaviour/m_ShapeLightFalloffOffset")
                return "x,y";
        }
        return null;
    }

    private static bool IsTilemapCellPath(SceneDocument doc, string path)
    {
        return doc.classId == "1839735485" && path.EndsWith("/first", StringComparison.Ordinal) &&
            Regex.IsMatch(path, @"^\$/Tilemap/(?:m_Tiles|m_AnimatedTiles)\[[0-9]+\]/first$");
    }

    private static bool HasPlainInt32Fields(YamlMappingNode mapping, params string[] fields)
    {
        return IsPlainNode(mapping) && mapping.Children.Count == fields.Length &&
            mapping.Children.All(pair =>
                pair.Key is YamlScalarNode key && IsPlainScalar(key, key.Value) &&
                fields.Contains(key.Value, StringComparer.Ordinal) &&
                pair.Value is YamlScalarNode scalar && IsPlainScalar(scalar, scalar.Value) &&
                Regex.IsMatch(scalar.Value ?? "", @"^[+-]?(?:0|[1-9][0-9]*)$") &&
                int.TryParse(scalar.Value, System.Globalization.NumberStyles.AllowLeadingSign,
                    System.Globalization.CultureInfo.InvariantCulture, out _));
    }

    private static bool IsVerifiedMonoBehaviour(SceneDocument doc, string localId, string scriptGuid)
    {
        return doc.classId == "114" && doc.id == localId &&
            Regex.IsMatch(doc.body, @"(?m)^  m_Script: \{fileID: 11500000, guid: " +
                scriptGuid + @", type: 3\}$");
    }

    private static void CompareNode(Checkpoint result, SceneDocument doc, string owner, string path,
        YamlNode a, YamlNode b)
    {
        if (a == null || b == null)
        {
            AddNode(result, doc, owner, path, a, b, "data");
            return;
        }
        if (IsTilemapCellPath(doc, path))
            Require(a is YamlMappingNode cellA && b is YamlMappingNode cellB &&
                    HasPlainInt32Fields(cellA, "x", "y", "z") && HasPlainInt32Fields(cellB, "x", "y", "z"),
                "Invalid Unity Tilemap coordinate in #" + doc.id + " " + path);
        if (a is YamlScalarNode first && b is YamlScalarNode second &&
            string.IsNullOrEmpty(first.Anchor) && string.IsNullOrEmpty(second.Anchor) &&
            first.Tag == second.Tag && first.Value == second.Value && first.Style == second.Style)
            return;
        if (!string.IsNullOrEmpty(a.Anchor) || !string.IsNullOrEmpty(b.Anchor))
        {
            AddNode(result, doc, owner, path, a, b, "unclassified-anchor");
            return;
        }
        if (a.NodeType != b.NodeType || a.Tag != b.Tag)
        {
            AddNode(result, doc, owner, path, a, b, "data");
            return;
        }
        if (a is YamlMappingNode am && b is YamlMappingNode bm)
        {
            var left = Keys(doc, path, am);
            var right = Keys(doc, path, bm);
            foreach (string key in left.Keys.Concat(right.Keys).Distinct(StringComparer.Ordinal))
            {
                left.TryGetValue(key, out YamlNode an);
                right.TryGetValue(key, out YamlNode bn);
                CompareNode(result, doc, owner, path + "/" + key.Replace("~", "~0").Replace("/", "~1"), an, bn);
            }
        }
        else if (a is YamlSequenceNode sa && b is YamlSequenceNode sb)
        {
            for (int i = 0; i < Math.Max(sa.Children.Count, sb.Children.Count); i++)
                CompareNode(result, doc, owner, path + "[" + i + "]",
                    i < sa.Children.Count ? sa.Children[i] : null, i < sb.Children.Count ? sb.Children[i] : null);
        }
        else if (a is YamlScalarNode x && b is YamlScalarNode y)
        {
            if (x.Value == y.Value && ScalarKind(x) == ScalarKind(y))
            {
                if (x.Style != y.Style && ScalarKind(x) != "string")
                    AddNode(result, doc, owner, path, a, b, "unclassified-scalar-style");
                else if (x.Style != y.Style)
                    AddNode(result, doc, owner, path, a, b, "representation");
            }
            else
                AddNode(result, doc, owner, path, a, b, "data");
        }
        else
            AddNode(result, doc, owner, path, a, b, "unclassified-node");
    }

    private static string ScalarKind(YamlScalarNode scalar)
    {
        string value = scalar.Value ?? "";
        if (scalar.Style != ScalarStyle.Plain && scalar.Style != ScalarStyle.Any)
            return "string";
        if (Regex.IsMatch(value, @"^[+-]?(?:0|[1-9]\d*)$"))
            return "integer";
        if (Regex.IsMatch(value, @"^[+-]?(?:\d+\.\d*|\.\d+)(?:[eE][+-]?\d+)?$"))
            return "decimal";
        if (Regex.IsMatch(value, @"^(true|false|yes|no|on|off|y|n)$", RegexOptions.IgnoreCase))
            return "boolean";
        if (Regex.IsMatch(value, @"^(null|~)?$", RegexOptions.IgnoreCase))
            return "null";
        if (Regex.IsMatch(value, @"^[A-Za-z_][A-Za-z0-9_./ -]*$"))
            return "string";
        return "unity-plain";
    }

    private static string Show(YamlNode node)
    {
        if (node == null)
            return "(missing)";
        if (node is YamlMappingNode m)
        {
            string[] keys = m.Children.Keys.OfType<YamlScalarNode>().Select(x => x.Value).ToArray();
            if (keys.Length <= 4 && m.Children.All(x => x.Value is YamlScalarNode))
                return "{" + string.Join(", ", m.Children.Select(x => Text(x.Key) + ": " + Text(x.Value))) + "}";
            return "mapping (" + m.Children.Count + " keys)";
        }
        if (node is YamlSequenceNode s)
            return "sequence (" + s.Children.Count + " items)";
        return node is YamlScalarNode text ? text.Value : node.NodeType.ToString();
    }

    private static string Kind(YamlNode node)
    {
        return node == null ? "missing" : node is YamlScalarNode s ? ScalarKind(s) : node.NodeType.ToString();
    }

    private static void AddNode(Checkpoint result, SceneDocument doc, string owner, string path,
        YamlNode a, YamlNode b, string classification)
    {
        Add(result, doc, owner, path, Show(a), Show(b), classification);
        Difference delta = result.differences.Last();
        delta.beforeType = Kind(a);
        delta.afterType = Kind(b);
    }

    private static void Add(Checkpoint result, SceneDocument doc, string owner, string path,
        string before, string after, string classification)
    {
        result.differences.Add(new Difference { classification = classification, gameObject = owner,
            component = doc.component, unityClassId = doc.classId, localFileId = doc.id,
            field = path, before = before, after = after });
    }

    private static void RunComparisonTests(SceneReport report)
    {
        const string yaml = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
            "--- !u!1 &10\nGameObject:\n  m_Name: Test\n" +
            "--- !u!4 &11\nTransform:\n  m_GameObject: {fileID: 10}\n  m_Father: {fileID: 0}\n" +
            "  m_LocalPosition: {x: 1, y: 2, z: 0}\n" +
            "--- !u!483693784 &12\nTilemapRenderer:\n  m_GameObject: {fileID: 10}\n" +
            "  m_SortingOrder: 2\n  m_Materials:\n  - {fileID: 2100000, guid: abc1, type: 2}\n" +
            "--- !u!1839735485 &13\nTilemap:\n  m_GameObject: {fileID: 10}\n  m_Tiles:\n" +
            "  - first: {x: 1, y: 2, z: 0}\n    second: {m_TileIndex: 4}\n" +
            "  - first: {x: 2, y: 2, z: 0}\n    second: {m_TileIndex: 9}\n";
        Probe(report, "mapping order keeps the same data", yaml,
            yaml.Replace("{x: 1, y: 2, z: 0}", "{z: 0, y: 2, x: 1}"), false, "$yaml");
        Probe(report, "document order keeps the same data", yaml,
            yaml.Substring(0, yaml.IndexOf("--- !u!1", StringComparison.Ordinal)) +
            yaml.Substring(yaml.IndexOf("--- !u!4", StringComparison.Ordinal)) +
            "--- !u!1 &10\nGameObject:\n  m_Name: Test\n", false, "$documentOrder");
        Probe(report, "sorting order", yaml, yaml.Replace("m_SortingOrder: 2", "m_SortingOrder: 3"), true, "/m_SortingOrder");
        Probe(report, "tile index", yaml, yaml.Replace("m_TileIndex: 4", "m_TileIndex: 5"), true, "/m_TileIndex");
        Probe(report, "tile list order", yaml,
            yaml.Replace("  - first: {x: 1, y: 2, z: 0}\n    second: {m_TileIndex: 4}\n" +
                "  - first: {x: 2, y: 2, z: 0}\n    second: {m_TileIndex: 9}\n",
                "  - first: {x: 2, y: 2, z: 0}\n    second: {m_TileIndex: 9}\n" +
                "  - first: {x: 1, y: 2, z: 0}\n    second: {m_TileIndex: 4}\n"), true, "/m_Tiles[0]");
        Probe(report, "transform position", yaml,
            yaml.Replace("m_LocalPosition: {x: 1", "m_LocalPosition: {x: 3"), true, "/m_LocalPosition/x");
        Probe(report, "external material reference", yaml, yaml.Replace("guid: abc1", "guid: abc2"), true, "/m_Materials[0]/guid");
        Probe(report, "internal object reference", yaml, yaml.Replace("m_Father: {fileID: 0}", "m_Father: {fileID: 11}"),
            true, "/m_Father/fileID");
        Probe(report, "scalar type change", yaml, yaml.Replace("m_SortingOrder: 2", "m_SortingOrder: '2'"), true, "/m_SortingOrder");
        Probe(report, "component removal", yaml, yaml.Substring(0, yaml.IndexOf("--- !u!1839735485", StringComparison.Ordinal)),
            true, "$component");
        bool rejected = false;
        try
        {
            CompareScenes(new Checkpoint(), yaml, yaml.Replace("m_SortingOrder: 2", "m_SortingOrder: ["), false, null);
        }
        catch (InvalidDataException)
        {
            rejected = true;
        }
        Require(rejected, "Simulation failed: malformed YAML must stop the comparison.");
        report.simulations.Add("malformed YAML stops comparison: PASS");

        RunYamlKeyTests(report, yaml);
        RunAnimatedTileTests(report);
        RunWaterManagerDefaultTests(report);
    }

    private static void RunYamlKeyTests(SceneReport report, string yaml)
    {
        const string axis = "m_LocalPosition: {x: 1, y: 2, z: 0}";
        const string axisPath = "$/Transform/m_LocalPosition";
        Probe(report, "verified axes preserve mapping meaning", yaml,
            yaml.Replace(axis, "m_LocalPosition: {y: 2, z: 0, x: 1}"), false, "$yaml");
        Probe(report, "verified y value", yaml,
            yaml.Replace(axis, "m_LocalPosition: {x: 1, y: 7, z: 0}"), true, axisPath + "/y");
        ProbeRejected(report, "quoted y changes key interpretation", yaml,
            yaml.Replace(axis, "m_LocalPosition: {x: 1, 'y': 2, z: 0}"), "mapping key 'y'");
        ProbeRejected(report, "y outside a verified path",
            yaml.Replace(axis, "unknownPosition: {x: 1, y: 2, z: 0}"),
            yaml.Replace(axis, "unknownPosition: {x: 1, y: 3, z: 0}"), "mapping key 'y'");
        ProbeRejected(report, "y in a shape with an unknown extra key", yaml,
            yaml.Replace(axis, "m_LocalPosition: {x: 1, y: 2, z: 0, extra: 4}"), "mapping key 'y'");
        ProbeRejected(report, "verified y cannot change its value type to quoted text", yaml,
            yaml.Replace(axis, "m_LocalPosition: {x: 1, y: '2', z: 0}"), "mapping key 'y'");
        ProbeRejected(report, "renaming y to existing z is a duplicate", yaml,
            yaml.Replace(axis, "m_LocalPosition: {x: 1, z: 2, z: 0}"), "Cannot parse Transform #11");
        Probe(report, "renaming y to a different field remains a data change", yaml,
            yaml.Replace(axis, "m_LocalPosition: {x: 1, extra: 2, z: 0}"), true, axisPath + "/y");
        foreach (string key in new[] { "1", "0x10", "true", "null", "~", "n", "2026-12-15", "'true'" })
            ProbeRejected(report, "reject ambiguous key " + key, yaml,
                yaml.Replace(axis, "m_LocalPosition: {x: 1, " + key + ": 2, z: 0}"), "mapping key");
        ProbeRejected(report, "duplicate y cannot silently discard a value", yaml,
            yaml.Replace(axis, "m_LocalPosition: {x: 1, y: 2, y: 3, z: 0}"), "Cannot parse Transform #11");

        const string fixtures =
            "--- !u!20 &20\nCamera:\n  m_LensShift: {x: 0, y: 0}\n" +
            "  m_NormalizedViewPortRect: {serializedVersion: 2, x: 0, y: 0, width: 1, height: 1}\n" +
            "--- !u!4 &21\nTransform:\n  m_LocalRotation: {x: -0, y: -0, z: -0, w: 1}\n" +
            "--- !u!156049354 &22\nGrid:\n  m_CellSize: {x: 1, y: 1, z: 0}\n" +
            "--- !u!114 &619394801\nMonoBehaviour:\n" +
            "  m_Script: {fileID: 11500000, guid: 073797afb82c5a1438f328866b10b3f0, type: 3}\n" +
            "  m_LocalBounds:\n    m_Center: {x: 0, y: -0.00000011920929, z: 0}\n" +
            "  m_ShapePath:\n  - {x: -0.5, y: -0.5, z: 0}\n";
        string actualShapes = yaml + fixtures;
        Probe(report, "Vector2 key order", actualShapes,
            actualShapes.Replace("m_LensShift: {x: 0, y: 0}", "m_LensShift: {y: 0, x: 0}"), false, "$yaml");
        Probe(report, "Rect y value", actualShapes, actualShapes.Replace("y: 0, width:", "y: 1, width:"),
            true, "/m_NormalizedViewPortRect/y");
        Probe(report, "Quaternion signs stay ordered by field and value", actualShapes,
            actualShapes.Replace("y: -0, z: -0, w: 1", "y: -0, z: -0, w: 0"), true, "/m_LocalRotation/w");
        Probe(report, "Grid Vector3 y value", actualShapes,
            actualShapes.Replace("m_CellSize: {x: 1, y: 1", "m_CellSize: {x: 1, y: 2"), true, "/m_CellSize/y");
        Probe(report, "Bounds center y value", actualShapes,
            actualShapes.Replace("y: -0.00000011920929", "y: 0"), true, "/m_LocalBounds/m_Center/y");
        Probe(report, "Light2D shape vector sequence", actualShapes,
            actualShapes.Replace("x: -0.5, y: -0.5", "x: -0.5, y: -0.25"), true, "/m_ShapePath[0]/y");
        string unknownLight = actualShapes.Replace("&619394801", "&919394801");
        ProbeRejected(report, "unverified MonoBehaviour cannot claim Light2D paths", unknownLight,
            unknownLight.Replace("y: -0.00000011920929", "y: 0"), "mapping key 'y'");
    }

    private static void RunAnimatedTileTests(SceneReport report)
    {
        const string cell = "{x: 1, y: 2, z: -3}";
        const string sprite = "{fileID: 23, guid: abcdef01, type: 3}";
        const string otherSprite = "{fileID: 24, guid: abcdef02, type: 3}";
        const string spriteLine = "      - " + sprite + "\n";
        const string otherSpriteLine = "      - " + otherSprite + "\n";
        const string item = "  - first: " + cell + "\n    second:\n" +
            "      serializedVersion: 2\n      m_AnimatedSprites:\n" + spriteLine + otherSpriteLine +
            "      m_AnimationSpeed: 2.5\n      m_AnimationTimeOffset: 0\n      m_Flags: 0\n";
        string otherItem = item.Replace(cell, "{x: 5, y: 2, z: -3}");
        const string header = "--- !u!1839735485 &13\nTilemap:\n  m_GameObject: {fileID: 10}\n" +
            "  m_AnimationFrameRate: 1\n  m_AnimatedTiles:\n";
        string yaml = header + item;
        const string coordinate = "/m_AnimatedTiles[0]/first";
        var identical = new Checkpoint();
        CompareScenes(identical, yaml, yaml, false, null);
        Require(identical.differences.Count == 0, "Simulation failed: identical animated tile mapping");
        report.simulations.Add("identical animated tile mapping: PASS");

        Probe(report, "animated tile mapping key order", yaml,
            yaml.Replace(cell, "{z: -3, x: 1, y: 2}"), false, "$yaml");
        Probe(report, "animated tile coordinate x", yaml, yaml.Replace(cell, "{x: 9, y: 2, z: -3}"), true, coordinate + "/x");
        Probe(report, "animated tile coordinate y", yaml, yaml.Replace(cell, "{x: 1, y: 9, z: -3}"), true, coordinate + "/y");
        Probe(report, "animated tile coordinate z", yaml, yaml.Replace(cell, "{x: 1, y: 2, z: 9}"), true, coordinate + "/z");
        Probe(report, "animated tile coordinates accept both Int32 limits", yaml,
            yaml.Replace(cell, "{x: -2147483648, y: 2147483647, z: -3}"), true, coordinate);
        const string invalid = "Invalid Unity Tilemap coordinate";
        ProbeRejected(report, "animated tile missing coordinate", yaml, yaml.Replace(cell, "{x: 1, z: -3}"), invalid);
        ProbeRejected(report, "animated tile duplicate coordinate", yaml,
            yaml.Replace(cell, "{x: 1, y: 2, y: 4, z: -3}"), "Cannot parse Tilemap #13");
        ProbeRejected(report, "animated tile extra coordinate", yaml,
            yaml.Replace(cell, "{x: 1, y: 2, z: -3, extra: 4}"), invalid);
        ProbeRejected(report, "animated tile quoted coordinate", yaml,
            yaml.Replace(cell, "{x: '1', y: 2, z: -3}"), invalid);
        ProbeRejected(report, "animated tile decimal coordinate", yaml,
            yaml.Replace(cell, "{x: 1, y: 2.0, z: -3}"), invalid);
        ProbeRejected(report, "animated tile coordinate outside Int32", yaml,
            yaml.Replace(cell, "{x: 2147483648, y: 2, z: -3}"), invalid);
        ProbeRejected(report, "animated tile mapping tag", yaml, yaml.Replace(cell, "!unsupported " + cell), invalid);
        ProbeRejected(report, "animated tile mapping anchor", yaml, yaml.Replace(cell, "&cell " + cell), invalid);
        ProbeRejected(report, "animated shape outside allowed path",
            yaml.Replace("m_AnimatedTiles:", "otherTiles:"),
            yaml.Replace("m_AnimatedTiles:", "otherTiles:").Replace(cell, "{x: 9, y: 2, z: -3}"),
            "mapping key 'y'");
        ProbeRejected(report, "animated shape outside Tilemap class",
            yaml.Replace("!u!1839735485", "!u!114"),
            yaml.Replace("!u!1839735485", "!u!114").Replace(cell, "{x: 9, y: 2, z: -3}"),
            "mapping key 'y'");

        const string refs = "/m_AnimatedTiles[0]/second/m_AnimatedSprites";
        Probe(report, "animated Sprite fileID", yaml, yaml.Replace("fileID: 23", "fileID: 25"), true, refs + "[0]/fileID");
        Probe(report, "animated Sprite guid", yaml, yaml.Replace("abcdef01", "abcdef03"), true, refs + "[0]/guid");
        Probe(report, "animated Sprite type", yaml, yaml.Replace(sprite, sprite.Replace("type: 3", "type: 2")),
            true, refs + "[0]/type");
        Probe(report, "animated Sprite order", yaml,
            yaml.Replace(spriteLine + otherSpriteLine, otherSpriteLine + spriteLine), true, refs + "[0]");
        Probe(report, "animated tile entry order", yaml + otherItem, header + otherItem + item, true, coordinate);
        Probe(report, "animated Sprite added", yaml, yaml.Replace(otherSpriteLine, otherSpriteLine + spriteLine), true, refs + "[2]");
        Probe(report, "animated Sprite removed", yaml, yaml.Replace(otherSpriteLine, ""), true, refs + "[1]");
        Probe(report, "animated tile added", yaml, yaml + otherItem, true, "/m_AnimatedTiles[1]");
        Probe(report, "animated tile removed", yaml + otherItem, yaml, true, "/m_AnimatedTiles[1]");
        string raised = yaml.Replace("m_AnimationSpeed: 2.5", "m_AnimationSpeed: 2.5000002");
        const string speed = "/m_AnimatedTiles[0]/second/m_AnimationSpeed";
        Probe(report, "Float32 animation speed 2.5 to 2.5000002", yaml, raised, true, speed);
        Probe(report, "Float32 animation speed 2.5000002 to 2.5", raised, yaml, true, speed);
        Probe(report, "animated time offset", yaml, yaml.Replace("m_AnimationTimeOffset: 0", "m_AnimationTimeOffset: 1"),
            true, "/m_AnimationTimeOffset");
        Probe(report, "animated flags", yaml, yaml.Replace("m_Flags: 0", "m_Flags: 1"), true, "/m_Flags");
        Probe(report, "tilemap animation frame rate", yaml, yaml.Replace("m_AnimationFrameRate: 1", "m_AnimationFrameRate: 2"),
            true, "/m_AnimationFrameRate");
    }

    private static void RunWaterManagerDefaultTests(SceneReport report)
    {
        const string guid = "73161122ca3d9914b9396066dcae7305";
        const string manager = "--- !u!114 &415143967\nMonoBehaviour:\n" +
            "  m_Script: {fileID: 11500000, guid: " + guid + ", type: 3}\n" +
            "  m_EditorClassIdentifier: Assembly-CSharp::WaterHeightmapGenerator\n";
        const string defaults = "  useSeaCoast: 0\n  seaCoastCorner: {x: 0, y: 0}\n";
        Probe(report, "verified WaterManager implicit false", manager, manager + defaults, false, "/useSeaCoast");
        Probe(report, "verified WaterManager implicit zero corner", manager, manager + defaults, false, "/seaCoastCorner");
        Probe(report, "WaterManager true is not its implicit default", manager,
            manager + defaults.Replace("useSeaCoast: 0", "useSeaCoast: 1"), true, "/useSeaCoast");
        Probe(report, "WaterManager nonzero corner is not its implicit default", manager,
            manager + defaults.Replace("x: 0, y: 0", "x: 0, y: 1"), true, "/seaCoastCorner");
        Probe(report, "WaterManager quoted false is not its implicit default", manager,
            manager + defaults.Replace("useSeaCoast: 0", "useSeaCoast: '0'"), true, "/useSeaCoast");
        Probe(report, "WaterManager quoted zero corner is not its implicit default", manager,
            manager + defaults.Replace("x: 0, y: 0", "x: 0, y: '0'"), true, "/seaCoastCorner");
        string wrongGuid = manager.Replace(guid, "00112233445566778899aabbccddeeff");
        Probe(report, "different script GUID cannot claim WaterManager defaults",
            wrongGuid, wrongGuid + defaults, true, "/seaCoastCorner");
        string wrongId = manager.Replace("&415143967", "&415143968");
        Probe(report, "different component ID cannot claim WaterManager defaults",
            wrongId, wrongId + defaults, true, "/useSeaCoast");
        string wrongClass = manager.Replace("::WaterHeightmapGenerator", "::DifferentComponent");
        Probe(report, "different editor class cannot claim WaterManager defaults",
            wrongClass, wrongClass + defaults, true, "/useSeaCoast");
    }

    private static void ProbeRejected(SceneReport report, string name, string before, string after,
        string expected)
    {
        var result = new Checkpoint();
        bool rejected = false;
        try
        {
            CompareScenes(result, before, after, false, null);
        }
        catch (Exception error) when (error is InvalidOperationException || error is InvalidDataException)
        {
            rejected = error.Message.Contains(expected);
        }
        Require(rejected, "Simulation failed: " + name);
        report.simulations.Add(name + ": PASS");
    }

    private static void Probe(SceneReport report, string name, string before, string after, bool data, string path)
    {
        var result = new Checkpoint();
        CompareScenes(result, before, after, false, null);
        Require(result.differences.Any(x => x.field.Contains(path) &&
                    (data ? x.classification != "representation" : x.classification == "representation")) &&
                data == result.differences.Any(x => x.classification != "representation"),
            "Simulation failed: " + name);
        report.simulations.Add(name + ": PASS");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
