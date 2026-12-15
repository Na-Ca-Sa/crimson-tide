using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

internal sealed partial class CrimsonTideLandscape
{
    private const string ColliderRootName="Map_Colliders";
    private const string ColliderBackup="map-collider-backup-20261215T222733427-068fe49f/Map_Development.live-before-colliders.unity";
    private const string WallAtlas="Assets/Sprites/Buildings/Gemini_Generated_Image_5i7zea5i7zea5i7z.png";
    private const string DecorationAtlas="Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc.png";
    private readonly Dictionary<Sprite,Bounds> visibleCrowns=new Dictionary<Sprite,Bounds>();
    private readonly List<(Vector2 Point,float Radius)> placedTrunks=new List<(Vector2,float)>();
    private int roadClearanceAdjustments, overlapsSkipped;
    private Transform colliderRoot;

    [MenuItem("Tools/Crimson Tide/Stage Map Physics 2D")]
    public static void StageMapColliders()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(ColliderBackup))
            throw new InvalidOperationException("The reviewed scene and its live collider backup are required.");
        if(scene.GetRootGameObjects().Any(g=>g.name==ColliderRootName))
        {
            Debug.Log("Map_Colliders is already staged in this scene.");
            return;
        }
        var maps=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Tilemap>(true)).ToArray();
        Tilemap Find(string name)=>maps.Single(m=>m.name==name);
        var work=new CrimsonTideLandscape
        {
            root=scene.GetRootGameObjects().Single(g=>g.name==RootName).transform,
            decoration=Find("TM_Decoration"),
            sea=Find("TM_Sae")
        };
        var walls=Find("TM_Walls");
        var building=Find("TM_Building");
        var reserved=Find("TM_Collision");
        int mapLayer=LayerMask.NameToLayer("Map"),waterLayer=LayerMask.NameToLayer("Water");
        if(mapLayer<0||waterLayer<0||reserved.GetUsedTilesCount()!=0||
           walls.GetComponent<Collider2D>()||building.GetComponent<Collider2D>()||
           SceneManager.sceneCount!=1||!work.sea.enabled||Find("TM_Sae (1)").enabled)
            throw new InvalidOperationException("The reviewed tilemap and physics setup has changed.");
        var wet=new HashSet<Vector3Int>();
        foreach(var p in work.sea.cellBounds.allPositionsWithin)
            if(work.sea.HasTile(p))wet.Add(p);
        if(wet.Count!=22744)throw new InvalidOperationException("The sea footprint has changed.");

        for(int y=Bottom;y<=Top;y++)
        for(int x=Left;x<=Right;x++)
            work.fields[x-Left,y-Bottom]=work.Measure(new Vector2(x,y));
        var contours=work.TraceSea(wet);
        if(contours.Count!=1)throw new InvalidOperationException("The coastline must form one continuous loop.");

        int undo=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Stage map physics colliders");
        work.colliderRoot=Group(null,ColliderRootName);
        work.colliderRoot.gameObject.layer=mapLayer;
        try
        {
            var forest=Group(work.colliderRoot,"Forest_TrunkColliders");
            var swamp=Group(work.colliderRoot,"Swamp_TrunkColliders");
            var architecture=Group(work.colliderRoot,"Building_Colliders");
            var coast=Group(work.colliderRoot,"Sea_BoundaryColliders");
            forest.gameObject.layer=mapLayer;
            swamp.gameObject.layer=mapLayer;
            architecture.gameObject.layer=mapLayer;
            coast.gameObject.layer=waterLayer;
            work.BuildTrunks(forest,swamp,mapLayer);
            int shapes=work.BuildWallComposite(architecture,walls,building);
            var ocean=coast.gameObject.AddComponent<PolygonCollider2D>();
            ocean.pathCount=contours.Count;
            for(int i=0;i<contours.Count;i++)ocean.SetPath(i,contours[i]);
            Physics2D.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            FrameOverview();
            Debug.Log($"Map physics staged. Forest circles {forest.GetComponentsInChildren<CircleCollider2D>().Length}, swamp circles {swamp.GetComponentsInChildren<CircleCollider2D>().Length}; road clearance adjustments {work.roadClearanceAdjustments}, coincident trunks omitted {work.overlapsSkipped}. Building composite {shapes} source shapes. Sea {wet.Count} cells, closed polygon {contours[0].Length} vertices.");
            Undo.CollapseUndoOperations(undo);
        }
        catch
        {
            Undo.RevertAllDownToGroup(undo);
            throw;
        }
    }

    private void BuildTrunks(Transform forest,Transform swamp,int layer)
    {
        var renderers=root.GetComponentsInChildren<SpriteRenderer>(false);
        // Give explicit trunk anchors precedence where more than one canopy overlaps.
        foreach(var r in renderers.Where(r=>r.name=="Canopy_Renderer"&&r.sprite))
            MatureTree(forest,r,layer,r.transform.parent.position,false);
        foreach(var r in renderers.Where(r=>r.sprite))
        {
            if(r.name=="Canopy_Renderer")continue;
            string asset=AssetDatabase.GetAssetPath(r.sprite);
            if(asset==SwampSheet)
            {
                int id=SwampId(r.sprite);
                if(id==13)continue;
                if(id!=1&&id!=4&&id!=6&&id!=8&&id!=14)
                    throw new InvalidOperationException("Unexpected active swamp sprite "+r.sprite.name);
                MatureTree(swamp,r,layer,r.transform.position,id==14);
            }
            else if(asset==DecorationAtlas && r.transform.parent.name=="Forest and Swamp Canopy")
                MatureTree(forest,r,layer,r.transform.position,false);
        }
        BuildStumpColliders(forest,swamp,layer);

        foreach(var cell in decoration.cellBounds.allPositionsWithin)
        {
            var sprite=decoration.GetSprite(cell);
            if(!sprite||AssetDatabase.GetAssetPath(sprite)!=DecorationAtlas)continue;
            var b=VisibleBounds(sprite); var m=decoration.GetTransformMatrix(cell);
            Vector3 origin=decoration.GetCellCenterWorld(cell);
            float width=decoration.transform.TransformVector(m.MultiplyVector(Vector3.right*b.size.x)).magnitude;
            float height=decoration.transform.TransformVector(m.MultiplyVector(Vector3.up*b.size.y)).magnitude;
            float size=Mathf.Sqrt(width*height);
            if(size<4.1f)continue;
            Vector2 p=origin+decoration.transform.TransformVector(m.MultiplyPoint3x4(b.center));
            AddTrunk(p,TreeRadius(size,false),forest,layer,"Tile tree");
        }
    }

    [MenuItem("Tools/Crimson Tide/Refine Staged Walls and Stumps")]
    public static void RefineStagedColliders()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("The staged colliders in Map_Development are required.");
        var groups=scene.GetRootGameObjects().Single(g=>g.name==ColliderRootName).transform;
        var walls=groups.Find("Building_Colliders");
        var forest=groups.Find("Forest_TrunkColliders");
        var swamp=groups.Find("Swamp_TrunkColliders");
        var maps=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Tilemap>(true)).ToArray();
        var work=new CrimsonTideLandscape {root=scene.GetRootGameObjects().Single(g=>g.name==RootName).transform};
        var current=walls.GetComponents<Collider2D>().Where(c=>c is BoxCollider2D||c is PolygonCollider2D).ToArray();
        foreach(var old in current)Undo.DestroyObjectImmediate(old);
        work.BuildWallComposite(walls,maps.Single(t=>t.name=="TM_Walls"),maps.Single(t=>t.name=="TM_Building"));
        foreach(var c in groups.GetComponentsInChildren<CircleCollider2D>())work.placedTrunks.Add((c.transform.position,c.radius));
        work.BuildStumpColliders(forest,swamp,LayerMask.NameToLayer("Map"));
        Physics2D.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Walls refined. Solid stump cores: {groups.GetComponentsInChildren<CircleCollider2D>().Count(c=>c.name.StartsWith("Stump"))}.");
    }

    private void BuildStumpColliders(Transform forest,Transform swamp,int layer)
    {
        foreach(var r in root.GetComponentsInChildren<SpriteRenderer>(false).Where(r=>r.sprite&&r.sprite.name.StartsWith("stump_")))
        {
            var b=VisibleBounds(r.sprite);var m=r.localToWorldMatrix;
            float size=Mathf.Min(m.MultiplyVector(Vector3.right*b.size.x).magnitude,m.MultiplyVector(Vector3.up*b.size.y).magnitude);
            if(size<.86f)continue;
            var p=(Vector2)m.MultiplyPoint3x4(b.center);
            bool wet=p.y>24 && Measure(p).Wet>.46f;
            AddTrunk(p,Mathf.Clamp(size*.39f,.28f,.49f),wet?swamp:forest,layer,"Stump");
        }
    }
    private void MatureTree(Transform group,SpriteRenderer renderer,int layer,Vector2 anchor,bool bare)
    {
        var b=VisibleBounds(renderer.sprite);
        var m=renderer.localToWorldMatrix;
        float w=m.MultiplyVector(Vector3.right*b.size.x).magnitude,h=m.MultiplyVector(Vector3.up*b.size.y).magnitude;
        float size=Mathf.Sqrt(w*h);
        if(size<3.1f&&!bare)return;
        if(renderer.name!="Canopy_Renderer"&&group.name=="Forest_TrunkColliders")
        {
            var center=b.center;
            if(renderer.flipX)center.x=-center.x;
            if(renderer.flipY)center.y=-center.y;
            anchor=m.MultiplyPoint3x4(center);
        }
        AddTrunk(anchor,TreeRadius(size,bare),group,layer,bare?"Bare tree":"Trunk");
    }

    private static float TreeRadius(float visibleDiameter,bool bare)
    {
        if(bare)return Mathf.Clamp(visibleDiameter*.073f,.29f,.52f);
        return Mathf.Clamp(visibleDiameter*Mathf.Lerp(.075f,.102f,Smooth(3.8f,12.6f,visibleDiameter)),.25f,1.25f);
    }

    private void AddTrunk(Vector2 point,float radius,Transform group,int layer,string label)
    {
        float nearest=float.MaxValue;
        Vector2 nearestPoint=point;
        foreach(var line in paths)
        for(int i=1;i<line.Length;i++)
        {
            Vector2 from=line[i-1],delta=line[i]-from;
            float t=Mathf.Clamp01(Vector2.Dot(point-from,delta)/delta.sqrMagnitude);
            Vector2 q=from+delta*t; float distance=(point-q).sqrMagnitude;
            if(distance<nearest){nearest=distance;nearestPoint=q;}
        }

        float clearance=.64f;
        float gap=Mathf.Sqrt(nearest);
        if(gap<clearance+radius)
        {
            roadClearanceAdjustments++;
            // Preserve the visible center whenever possible; modest offsets stay inside
            // the trunk area hidden under the crown. The trail keeps a clear core.
            float reduction=Mathf.Min(radius*.32f,.32f);
            radius-=reduction;
            float shift=clearance+radius-gap;
            if(shift>0&&gap>.015f)point+=(point-nearestPoint)/gap*Mathf.Min(.55f,shift);
            else if(shift>0){overlapsSkipped++;return;}
            float max=Vector2.Distance(point,nearestPoint)-clearance;
            if(max<.19f){overlapsSkipped++;return;}
            radius=Mathf.Min(radius,max);
        }
        bool hasCanopy = label == "Trunk" || label == "Tile tree";
        if (hasCanopy && radius < .30f) return;
        if(placedTrunks.Any(other=>(point-other.Point).sqrMagnitude<Mathf.Pow(Mathf.Min(.59f,(radius+other.Radius)*.50f),2)))
        {overlapsSkipped++;return;}
        var go=new GameObject($"{label} | {point.x:0.0}, {point.y:0.0}",typeof(CircleCollider2D));
        go.layer=layer;go.transform.SetParent(group,false);go.transform.position=point;
        if (hasCanopy) go.tag = "CanopyTrunk";
        Undo.RegisterCreatedObjectUndo(go,"Add trunk obstacle");
        go.GetComponent<CircleCollider2D>().radius=radius;
        placedTrunks.Add((point,radius));
    }

    private Bounds VisibleBounds(Sprite sprite)
    {
        if(visibleCrowns.TryGetValue(sprite,out var b))return b;
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
        try
        {
            string path=AssetDatabase.GetAssetPath(sprite);
            if(!source.LoadImage(File.ReadAllBytes(path)))throw new InvalidOperationException("Could not read the sprite alpha: "+path);
            Rect rect=sprite.rect;
            var crop=source.GetPixels((int)rect.x,(int)rect.y,(int)rect.width,(int)rect.height);
            int w=(int)rect.width,h=(int)rect.height,total=0;
            var xWeights=new int[w];var yWeights=new int[h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                if(crop[y*w+x].a<.38f)continue;
                xWeights[x]++;yWeights[y]++;total++;
            }
            if(total==0)throw new InvalidOperationException("Blank collider sprite "+sprite.name);
            Vector2 lo=new Vector2(Quantile(xWeights,total,.018f),Quantile(yWeights,total,.018f));
            Vector2 hi=new Vector2(Quantile(xWeights,total,.982f)+1,Quantile(yWeights,total,.982f)+1);
            b=new Bounds(((lo+hi)*.5f-sprite.pivot)/sprite.pixelsPerUnit,(hi-lo)/sprite.pixelsPerUnit);
            visibleCrowns.Add(sprite,b);
            return b;
        }
        finally {Object.DestroyImmediate(source);}
    }

    private static int Quantile(int[] hist,int total,float fraction)
    {
        int goal=Mathf.CeilToInt(total*fraction),sum=0;
        for(int i=0;i<hist.Length;i++){sum+=hist[i];if(sum>=goal)return i;}
        return hist.Length-1;
    }
}

