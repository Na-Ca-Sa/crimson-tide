using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

internal sealed partial class CrimsonTideLandscape
{
    private const string ScenePath = "Assets/Scenes/Map_Development.unity";
    private const string ArtPath = "Assets/MapDevelopmentLandscape";
    private const string RootName = "Landscape | Wetlands and Coast";
    private const int Seed = 26381;
    private const int Left = -112, Bottom = -144, Right = 176, Top = 120;
    private const int Chunk = 24, Ppu = 8, Pixels = Chunk * Ppu, Padding = 2;
    private static readonly Color LitSoil = C(76, 81, 62);
    private static readonly Color DarkSoil = C(36, 49, 39);
    private static readonly Color WetSoil = C(46, 56, 47);
    private static readonly Color MarshDark = C(22, 39, 40);
    private static readonly Color MarshLight = C(44, 62, 60);

    private readonly System.Random random = new System.Random(Seed);
    private readonly Vector2[] coast = Curve(155, 30, 135, 24, 117, 26, 104, 20, 94, 9, 86, -7, 85, -26, 80, -46,
        76, -65, 68, -79, 55, -85, 39, -90, 23, -92, 7, -98, -8, -104, -24, -106, -45, -111, -66, -114, -96, -117, -130, -126);
    private readonly Vector2[][] paths =
    {
        Curve(-64,-80,-67,-69,-64,-58,-58,-52,-46,-47,-36,-46,-28,-48,-20,-41,-17,-28,-15,-14,-16,-1,-16,12,-24,24,-18,36,-6,49,3,57,9,66,17,75,13,85,20,97,15,110),
        Curve(-22,-43,-11,-48,1,-49,12,-45,24,-43,33,-36,43,-34,54,-37,64,-39,71,-38),
        Curve(-59,-52,-63,-45,-67,-38,-70,-32),
        Curve(-18,-23,-12,-20,-7,-17,-4,-13)
    };
    private readonly Basin[] basins =
    {
        new Basin(-82,79,20,10,0.4f), new Basin(-57,94,25,10,-0.5f),
        new Basin(-57,70,16,14,0.3f), new Basin(-43,58,19,8,-0.2f),
        new Basin(-65,42,28,11,0.45f), new Basin(-40,32,13,9,0.7f),
        new Basin(-35,18,9,5,-0.1f), new Basin(-71,20,13,6,0.5f),
        new Basin(-13,77,16,13,-0.5f), new Basin(-6,95,15,7,0.2f),
        new Basin(35,93,17,12,-0.4f), new Basin(42,77,23,9,0.2f),
        new Basin(76,92,20,13,0.5f), new Basin(102,77,18,10,-0.7f),
        new Basin(119,57,16,13,0.5f), new Basin(74,65,17,10,-0.55f),
        new Basin(38,51,23,11,-0.65f), new Basin(56,36,20,12,0.5f),
        new Basin(80,45,17,11,-0.4f), new Basin(99,42,14,8,0.4f),
        new Basin(32,24,15,7,0.45f), new Basin(2,29,12,6,0.55f),
        new Basin(8,15,6,3,0.1f), new Basin(48,13,8,4,-0.6f),
        new Basin(70,20,13,9,0.3f)
    };
    private readonly Basin pondShape = new Basin(10,-4.7f,14.2f,11.8f,0.02f);
    private readonly Basin[] islands =
    {
        new Basin(-66,46,6,3,0.36f), new Basin(-47,67,5,3,-0.3f), new Basin(-15,77,4,2,0.2f),
        new Basin(38,78,8,3,0.23f), new Basin(75,67,5,3,-0.4f), new Basin(51,34,6,3,0.3f),
        new Basin(87,86,5,3,0.4f), new Basin(116,55,5,2,0.3f), new Basin(-78,81,5,3,0.4f)
    };

    private struct Basin
    {
        private readonly float x,y,a,b,cos,sin;
        public Basin(float x,float y,float a,float b,float angle)
        {
            this.x=x; this.y=y; this.a=a; this.b=b;
            cos=Mathf.Cos(angle); sin=Mathf.Sin(angle);
        }
        public float Distance(Vector2 point)
        {
            float dx=point.x-x, dy=point.y-y;
            float u=(dx*cos+dy*sin)/a, v=(-dx*sin+dy*cos)/b;
            return (Mathf.Sqrt(u*u+v*v)-1)*b;
        }
    }

    private struct Terrain
    {
        public float Shore, Beach, Path, Marsh, Wet, Pond, Perimeter;
    }
    private readonly Terrain[,] fields = new Terrain[Right-Left+1,Top-Bottom+1];
    private Tilemap ground, decoration, roads, sea, sand, pond, buildings, walls, houses;
    private Material unlit;
    private Transform root, waterRoot;
    private int seaAdded, seaRemoved, waterCells, sandCells, newTrees, newProps;
    private readonly List<Vector2> originalTrees = new List<Vector2>();

    [MenuItem("Tools/Crimson Tide/Build Wetlands and Coast")]
    public static void Build()
    {
        var scene=SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path!=ScenePath || scene.isDirty ||
            scene.GetRootGameObjects().Any(go=>go.name==RootName))
            throw new InvalidOperationException("Open the clean Map_Development scene before building the landscape.");
        var landscape=new CrimsonTideLandscape();
        landscape.Prepare(scene);
        landscape.Blockout();
        landscape.PaintLandscape();
        landscape.PlaceVegetation();
        EditorSceneManager.MarkSceneDirty(scene);
        FrameOverview();
        Debug.Log($"Wetlands and coast staged. Sea cells {landscape.waterCells}, added {landscape.seaAdded}, removed {landscape.seaRemoved}. Shallow sand {landscape.sandCells}, new canopies {landscape.newTrees}, other props {landscape.newProps}.");
    }

    private void Prepare(Scene scene)
    {
        Tilemap Find(string name) => scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<Tilemap>(true)).Single(t=>t.name==name);
        ground=Find("TM_Terrian"); decoration=Find("TM_Decoration"); roads=Find("TM_Roads");
        sea=Find("TM_Sae"); sand=Find("TM_Snda"); pond=Find("TM_LkeWa");
        buildings=Find("TM_Building"); houses=Find("TM_BaseHouse"); walls=Find("TM_Walls");
        if (sea.layoutGrid.cellSize!=new Vector3(1,1,0) || ground.layoutGrid.cellSize!=sea.layoutGrid.cellSize ||
            Vector3.Distance(sea.GetCellCenterWorld(Vector3Int.zero),new Vector3(.5f,.5f))>.01f ||
            sea.GetComponent<TilemapRenderer>().sharedMaterial.name!="SeaWaterMaterial")
            throw new InvalidOperationException("Landscape coordinates and the approved sea material are required.");
        unlit=AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        if (!unlit) throw new InvalidOperationException("The URP sprite material could not be found.");
        foreach(var p in decoration.cellBounds.allPositionsWithin)
            if(decoration.GetSprite(p) is Sprite sp && sp.name.StartsWith("Bộ sprite"))
                originalTrees.Add(decoration.GetCellCenterWorld(p));
        for(int y=Bottom;y<=Top;y++)
        for(int x=Left;x<=Right;x++)
            fields[x-Left,y-Bottom]=Measure(new Vector2(x,y));
        if (!AssetDatabase.IsValidFolder(ArtPath)) AssetDatabase.CreateFolder("Assets",Path.GetFileName(ArtPath));
        root=Group(null,RootName);
        waterRoot=Group(sea.layoutGrid.transform,"Landscape | Intertidal");
    }

    private Terrain Measure(Vector2 p)
    {
        float side;
        float shore=Distance(p,coast,out side)*side + (N(p,.49f)-.5f)*1.35f+(N(p,.15f)-.5f)*2.2f;
        float beach=shore-(16+(N(p,.028f)-.5f)*13+(N(p,.12f)-.5f)*6);
        beach+=Smooth(5,29,p.y)*13 + Smooth(-60,-5,-p.x)*3;
        float path=100;
        for(int i=0;i<paths.Length;i++)
        {
            float width=(i==0?1.7f:i==1?1.42f:.94f)+(N(p,.10f)-.45f)*1.6f+(N(p,.62f)-.5f)*.4f;
            path=Mathf.Min(path,Distance(p,paths[i],out _)-width);
        }
        float basin=100;
        foreach(var candidate in basins) basin=Mathf.Min(basin,candidate.Distance(p));
        basin+=1.45f+(N(p,.22f)-.5f)*5+(N(p,.08f)-.5f)*7+(N(p,.55f)-.5f)*1.7f;
        foreach(var island in islands) basin=Mathf.Max(basin,-island.Distance(p)+(N(p,.33f)-.5f)*1.8f);
        basin=Mathf.Max(basin,1.45f-path);
        basin=Mathf.Max(basin,3-shore);
        float wet=Smooth(6,38,p.y+(N(p,.047f)-.5f)*26)*.75f+.24f*(1-Smooth(-1,8,basin));
        float lake=pondShape.Distance(p)+(N(p,.31f)-.5f)*2.1f+(N(p,.13f)-.5f)*2.2f;
        float perimeter=Mathf.Min(p.x-Left-3,Top-p.y-5)+(N(p,.14f)-.5f)*11;
        return new Terrain {Shore=shore,Beach=beach,Path=path,Marsh=basin,Wet=wet,Pond=lake,Perimeter=perimeter};
    }

    private Terrain Sample(float x,float y)
    {
        int ix=Mathf.Clamp(Mathf.FloorToInt(x)-Left,0,Right-Left-1), iy=Mathf.Clamp(Mathf.FloorToInt(y)-Bottom,0,Top-Bottom-1);
        float u=Mathf.Clamp01(x-Left-ix), v=Mathf.Clamp01(y-Bottom-iy);
        Terrain a=fields[ix,iy], b=fields[ix+1,iy], c=fields[ix,iy+1], d=fields[ix+1,iy+1];
        return new Terrain {
            Shore=Blend(a.Shore,b.Shore,c.Shore,d.Shore,u,v), Beach=Blend(a.Beach,b.Beach,c.Beach,d.Beach,u,v),
            Path=Blend(a.Path,b.Path,c.Path,d.Path,u,v), Marsh=Blend(a.Marsh,b.Marsh,c.Marsh,d.Marsh,u,v),
            Wet=Blend(a.Wet,b.Wet,c.Wet,d.Wet,u,v), Pond=Blend(a.Pond,b.Pond,c.Pond,d.Pond,u,v),
            Perimeter=Blend(a.Perimeter,b.Perimeter,c.Perimeter,d.Perimeter,u,v)
        };
    }

    private void Blockout()
    {
        TileBase seaTile=sea.GetTile(new Vector3Int(124,-70,0));
        TileBase sandTile=sand.GetUsedTilesCount()>0?sand.GetTile(new Vector3Int(88,-54,0)):null;
        if (!sandTile) sandTile=AssetDatabase.FindAssets("BeachSandTexture t:Tile",new[]{"Assets/Sprites/Sand"})
            .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Tile>).FirstOrDefault();
        if (!seaTile || !sandTile) throw new InvalidOperationException("Sea and sand palette tiles are required.");
        var oldSea=new HashSet<Vector3Int>();
        foreach(var p in sea.cellBounds.allPositionsWithin) if(sea.HasTile(p)) oldSea.Add(p);
        var seaChanges=new List<Vector3Int>(); var seaTiles=new List<TileBase>();
        int coastMaxX=Right-1;
        for(int y=Bottom+5;y<36;y++)
        for(int x=-110;x<=coastMaxX;x++)
        {
            var cell=new Vector3Int(x,y,0);
            Terrain f=Sample(x+.5f,y+.5f);
            bool water=f.Shore<.63f && x>Left+2;
            bool current=oldSea.Remove(cell);
            if(water) waterCells++;
            if(current==water) continue;
            seaChanges.Add(cell); seaTiles.Add(water?seaTile:null);
            if(water) seaAdded++; else seaRemoved++;
        }
        foreach(var p in oldSea) { seaChanges.Add(p); seaTiles.Add(null); seaRemoved++; }
        Undo.RegisterCompleteObjectUndo(sea,"Reshape sea footprint");
        sea.SetTiles(seaChanges.ToArray(),seaTiles.ToArray());
        sea.CompressBounds();

        // The existing beach Tile is eight cells across. Place one per eight-cell patch
        // under shallow water and use the independent painted surface for its curved edge.
        Tilemap shallow=new GameObject("TM_ShallowSand",typeof(Tilemap),typeof(TilemapRenderer)).GetComponent<Tilemap>();
        Undo.RegisterCreatedObjectUndo(shallow.gameObject,"Add shallow sand");
        shallow.transform.SetParent(waterRoot,false);
        var renderer=shallow.GetComponent<TilemapRenderer>();
        renderer.sharedMaterial=sand.GetComponent<TilemapRenderer>().sharedMaterial;
        renderer.sortingLayerID=sea.GetComponent<TilemapRenderer>().sortingLayerID;
        renderer.sortingOrder=-3; shallow.color=C(103,104,89);
        var sandPoints=new List<Vector3Int>();
        for(int y=Bottom+6;y<40;y+=8)
        for(int x=-105;x<Right;x+=8)
        {
            var cell=new Vector3Int(x,y,0);
            var f=Sample(x+.5f,y+.5f);
            if (f.Shore>-13 && f.Beach<5 && f.Shore<14) sandPoints.Add(cell);
        }
        sandCells=sandPoints.Count;
        shallow.SetTiles(sandPoints.ToArray(),Enumerable.Repeat(sandTile,sandCells).ToArray());

        SetVisible(sand,false); SetVisible(roads,false);
        Undo.RecordObject(ground,"Blend original ground with landscape soil");
        ground.color=new Color(.75f,.78f,.76f,.14f);
        Undo.RecordObject(decoration,"Grade original vegetation");
        decoration.color=C(170,165,176);
        AddGroundTiles();
    }

    private void AddGroundTiles()
    {
        var parent=Group(ground.layoutGrid.transform,"Landscape | Terrain Tilemaps");
        var infill=NewTilemap(parent,"TM_ForestAndMud_Infill",-2,C(85,109,93));
        var pools=NewTilemap(parent,"TM_MarshPools",-2,C(26,45,42));
        var grass=ground.GetTile(ground.WorldToCell(new Vector3(-1,32,0)));
        var water=pond.GetTile(new Vector3Int(8,-4,0));
        if(!grass || !water) throw new InvalidOperationException("Terrain and pond palette tiles are required.");
        var positions=new List<Vector3Int>();
        var wetPositions=new List<Vector3Int>();
        for(int y=Bottom;y<Top;y++)
        for(int x=Left;x<Right;x++)
        {
            var p=new Vector3Int(x,y,0);
            var f=Sample(x+.5f,y+.5f);
            if(f.Shore<.4f || f.Perimeter<1.1f) continue;
            if(f.Marsh<-.9f) wetPositions.Add(p);
            else if(!ground.HasTile(ground.WorldToCell(new Vector3(x+.5f,y+.5f,0)))) positions.Add(p);
        }
        infill.SetTiles(positions.ToArray(),Enumerable.Repeat(grass,positions.Count).ToArray());
        pools.SetTiles(wetPositions.ToArray(),Enumerable.Repeat(water,wetPositions.Count).ToArray());
    }

    private Tilemap NewTilemap(Transform parent,string name,int order,Color tint)
    {
        var go=new GameObject(name,typeof(Tilemap),typeof(TilemapRenderer));
        go.transform.SetParent(parent,false);
        var map=go.GetComponent<Tilemap>();
        var renderer=go.GetComponent<TilemapRenderer>();
        renderer.sharedMaterial=unlit;
        renderer.sortingOrder=order;
        map.color=tint;
        return map;
    }

    private static void SetVisible(Tilemap map,bool visible)
    {
        var r=map.GetComponent<TilemapRenderer>();
        Undo.RecordObject(r,"Update landscape visibility");
        r.enabled=visible;
    }

    private static Transform Group(Transform parent,string name)
    {
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        Undo.RegisterCreatedObjectUndo(go,"Build landscape");
        return go.transform;
    }

    private static Vector2[] Curve(params float[] coordinates)
    {
        var points=new Vector2[coordinates.Length/2];
        for(int i=0;i<points.Length;i++) points[i]=new Vector2(coordinates[2*i],coordinates[2*i+1]);
        var samples=new List<Vector2>();
        for(int i=0;i<points.Length-1;i++)
        {
            Vector2 a=points[Mathf.Max(0,i-1)], b=points[i], c=points[i+1], d=points[Mathf.Min(i+2,points.Length-1)];
            int steps=Mathf.Max(3,Mathf.CeilToInt(Vector2.Distance(b,c)/2.6f));
            for(int j=0;j<steps;j++)
            {
                float t=j/(float)steps;
                samples.Add(.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*(t*t)+(-a+3*b-3*c+d)*(t*t*t)));
            }
        }
        samples.Add(points[points.Length-1]);
        return samples.ToArray();
    }

    private static float Distance(Vector2 p,Vector2[] line,out float side)
    {
        float best=float.MaxValue; side=1;
        for(int i=1;i<line.Length;i++)
        {
            Vector2 a=line[i-1], d=line[i]-a, o=p-a;
            float u=Mathf.Clamp01((o.x*d.x+o.y*d.y)/(d.x*d.x+d.y*d.y));
            float dx=o.x-d.x*u,dy=o.y-d.y*u, sq=dx*dx+dy*dy;
            if(sq>=best) continue;
            best=sq; side=d.y*o.x-d.x*o.y>=0?1:-1;
        }
        return Mathf.Sqrt(best);
    }

    private static float Smooth(float a,float b,float n) { float t=Mathf.Clamp01((n-a)/(b-a)); return t*t*(3-2*t); }
    private static float N(Vector2 p,float f) => Mathf.PerlinNoise(p.x*f+47.16f,p.y*f+67.59f);
    private static float Blend(float a,float b,float c,float d,float u,float v) => Mathf.Lerp(Mathf.Lerp(a,b,u),Mathf.Lerp(c,d,u),v);
    private static Color C(int r,int g,int b) => new Color32((byte)r,(byte)g,(byte)b,255);
    private static Color Alpha(Color c,float a) { c.a=Mathf.Clamp01(a); return c; }
    private static float Hash(int x,int y)
    {
        unchecked
        {
            uint h=(uint)(x*374761393+y*668265263+Seed);
            h=(h^(h>>13))*1274126177;
            return ((h^(h>>16))&65535)/65535f;
        }
    }
    private float R(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());

    public static void FrameOverview()
    {
        var view=SceneView.lastActiveSceneView;
        if(!view) return;
        view.in2DMode=true;
        view.drawGizmos=false;
        view.pivot=new Vector3(28,-4,0); view.orthographic=true; view.size=119;
        view.Repaint();
    }
}






