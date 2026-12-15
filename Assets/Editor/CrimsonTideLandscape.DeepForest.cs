using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

internal sealed partial class CrimsonTideLandscape
{
    private const string CanopyReviewName = "Landscape | Deep Forest Review";
    private float forestRise;
    private Transform canopyReview;

    [MenuItem("Tools/Crimson Tide/Stage Deep Forest Review")]
    public static void StageDeepForest()
    {
        var scene=SceneManager.GetActiveScene();
        var existing=scene.GetRootGameObjects().SingleOrDefault(o=>o.name==RootName);
        if(scene.path!=ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode ||
           !existing || !existing.transform.Find(SwampPassName) || existing.transform.Find(CanopyReviewName))
            throw new InvalidOperationException("Open the clean reviewed Map_Development before staging this pass.");
        var pass=new CrimsonTideLandscape();
        pass.root=existing.transform;
        pass.decoration=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Tilemap>(true))
            .Single(t=>t.name=="TM_Decoration");
        pass.unlit=AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        if(!pass.unlit) throw new InvalidOperationException("Sprite-Unlit-Default is required.");
        for(int y=Bottom;y<=Top;y++)
        for(int x=Left;x<=Right;x++)
            pass.fields[x-Left,y-Bottom]=pass.Measure(new Vector2(x,y));
        pass.BalanceTerrain();
        pass.canopyReview=Group(pass.root,CanopyReviewName);
        pass.StageWoodlandGround(scene);
        pass.EditExistingVegetation();
        pass.BuildCanopyGroups();
        EditorSceneManager.MarkSceneDirty(scene);
        FrameOverview();
        Debug.Log("Deep Forest Review staged in memory. Layout approval is required before saving the scene.");
    }

    private float OriginalFrontier(Vector2 p)
    {
        return 18+8*Mathf.Sin(p.x*.059f+.65f)+5*Mathf.Sin(p.x*.109f+2.8f);
    }

    private float NewFrontier(Vector2 p)
    {
        float headlands=8*Mathf.Exp(-Mathf.Pow((p.x+55)/26,2))
                       +11*Mathf.Exp(-Mathf.Pow((p.x-65)/30,2))
                       -7*Mathf.Exp(-Mathf.Pow((p.x+9)/14,2));
        return OriginalFrontier(p)*.71f+forestRise+headlands+(N(p,.054f)-.5f)*8;
    }

    private float BeachWiden(Vector2 p)
    {
        float shape= 6.1f + 2.25f*Mathf.Sin(p.x*.065f-p.y*.10f) + 1.72f*(N(p,.077f)-.5f);
        float limit=1-Smooth(9,23,p.y);
        return shape*limit;
    }

    private float NewBeach(Vector2 p,Terrain f) => f.Beach-BeachWiden(p);
    private bool BeachLane(Vector2 p,Terrain f) => p.y<23 && f.Shore>-.85f && NewBeach(p,f)<=1.2f;
    private float ForestWeight(Vector2 p)
    {
        return Smooth(-3.5f,6.5f,NewFrontier(p)-p.y+(N(p,.157f)-.5f)*3.7f);
    }

    private float Reclaimed(Vector2 p,Terrain f)
    {
        if(p.y<4 || f.Pond<1.4f) return 0;
        return ForestWeight(p)*Smooth(-3.5f,5,NewBeach(p,f))*(1-Smooth(1.5f,5.6f,f.Marsh));
    }

    private bool VillageFootprint(Vector2 p) => p.x>-91 && p.x<-43 && p.y> -90 && p.y< -18;

    private void BalanceTerrain()
    {
        // Sample both designs on the same 1 m lattice. Village, beach, sea and the
        // central pond are excluded before the woodland and marsh ratios are compared.
        var land=new List<Vector2>();
        int forestBefore=0,beforeCount=0,sandBefore=0,sandAfter=0;
        for(int y=Bottom;y<Top;y++)
        for(int x=Left;x<Right;x++)
        {
            var p=new Vector2(x+.5f,y+.5f);
            Terrain f=Sample(p.x,p.y);
            if(f.Shore<0 || f.Perimeter<1 || VillageFootprint(p) || f.Pond<0) continue;
            bool wasSand=f.Beach<0 && p.y<23, isSand=NewBeach(p,f)<0 && p.y<23;
            if(wasSand) sandBefore++;
            else {beforeCount++; if(p.y<OriginalFrontier(p)) forestBefore++;}
            if(isSand) sandAfter++; else land.Add(p);
        }
        float low=-8,high=60;
        for(int i=0;i<14;i++)
        {
            forestRise=(low+high)*.5f;
            if(land.Count(p=>p.y<NewFrontier(p)) < land.Count*.575f) low=forestRise;
            else high=forestRise;
        }
        int forestAfter=land.Count(p=>p.y<NewFrontier(p));
        Debug.Log($"Biome sample (1 m cells): forest {forestBefore}/{beforeCount} → {forestAfter}/{land.Count}; marsh {beforeCount-forestBefore} → {land.Count-forestAfter}; beach {sandBefore} → {sandAfter}. Woodland frontier rise {forestRise:F1}.");
    }

    private void StageWoodlandGround(Scene scene)
    {
        var maps=scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<Tilemap>(true)).ToArray();
        var marshMap=maps.Single(m=>m.name=="TM_MarshPools");
        var forestMap=maps.Single(m=>m.name=="TM_ForestAndMud_Infill");
        var forestTile=maps.Single(m=>m.name=="TM_Terrian");
        var dry=forestTile.GetTile(forestTile.WorldToCell(new Vector3(1,30,0)));
        if(!dry) throw new InvalidOperationException("The terrain palette requires an existing woodland tile.");
        var reclaimed=NewTilemap(forestMap.transform.parent,"TM_ReclaimedWoodland",-2,C(76,92,77));
        Undo.RegisterCreatedObjectUndo(reclaimed.gameObject,"Add reclaim woodland tilemap");
        var oldCells=new List<Vector3Int>();
        var newCells=new List<Vector3Int>();
        foreach(var cell in marshMap.cellBounds.allPositionsWithin)
        {
            if(!marshMap.HasTile(cell)) continue;
            var p=(Vector2)marshMap.GetCellCenterWorld(cell);
            var f=Sample(p.x,p.y);
            if(Reclaimed(p,f)<.52f) continue;
            oldCells.Add(cell);
            newCells.Add(reclaimed.WorldToCell(p));
        }
        Undo.RegisterCompleteObjectUndo(marshMap,"Reclaim southern marsh cells");
        marshMap.SetTiles(oldCells.ToArray(),new TileBase[oldCells.Count]);
        reclaimed.SetTiles(newCells.ToArray(),Enumerable.Repeat(dry,newCells.Count).ToArray());

        var marshArt=root.Find("Marsh Pools and Banks");
        var oldTrails=root.Find("Dirt Trails");
        if(!marshArt||!oldTrails) throw new InvalidOperationException("The existing marsh and trail artwork are required.");
        foreach(var r in marshArt.GetComponentsInChildren<SpriteRenderer>())
        {
            Undo.RecordObject(r,"Place reclaimed soil above the former wetland");
            r.sortingOrder=2;
        }
        SetActiveReview(oldTrails.gameObject,false);
        PaintDeepGround();
        Debug.Log($"Woodland reclaim: {newCells.Count} former marsh tiles reassigned to forest soil.");
    }

    private void PaintDeepGround()
    {
        var reclaimArt=new List<Painting>();var sandArt=new List<Painting>();var trailsArt=new List<Painting>();
        var groups=new[]{reclaimArt,sandArt,trailsArt};
        int size=Pixels+2*Padding;
        for(int y=Bottom;y<Top;y+=Chunk)
        for(int x=Left;x<Right;x+=Chunk)
        {
            var layers=new[]{new Color32[size*size],new Color32[size*size],new Color32[size*size]};
            var counts=new int[3];
            for(int j=0;j<size;j++)
            for(int i=0;i<size;i++)
            {
                float wx=x+(i-Padding+.5f)/Ppu,wy=y+(j-Padding+.5f)/Ppu;
                var p=new Vector2(wx,wy);
                Terrain f=Sample(wx,wy);
                if(f.Shore<.9f||f.Perimeter<-1) continue;
                float reclaim=Reclaimed(p,f);
                float beach=BeachWiden(p);
                float shoreSand=NewBeach(p,f);
                if(reclaim<.014f && (beach<.01f || shoreSand>6 || f.Shore<2.2f) && f.Path>1.3f) continue;
                float patch=N(p,.31f), broad=N(p,.079f), fine=N(p,1.87f);
                float grain=Hash(x*Ppu+i-Padding,y*Ppu+j-Padding);
                float material=Mathf.Clamp01(.42f+(broad-.5f)*.85f+(patch-.5f)*.60f+(fine-.5f)*.38f);
                float micro=(grain-.5f)*.075f+(fine-.5f)*.19f;
                float peat=Smooth(8,45,p.y)*.38f + (1-Smooth(-1,5,f.Marsh))*.19f;
                Color soil=Color.Lerp(C(39,53,44),C(85,87,65),material);
                soil=Tone(Color.Lerp(soil,C(46,57,48),peat),1+micro);
                float fleck=Hash(Mathf.FloorToInt(wx*4.1f),Mathf.FloorToInt(wy*5.3f));
                if(fleck>.980f)soil=Color.Lerp(soil,C(103,96,67),.31f);
                Put(layers,counts,0,i,j,size,Alpha(soil,reclaim*Smooth(-.5f,2.5f,f.Perimeter)));
                if(f.Shore>2.2f && beach>.01f && shoreSand<6)
                {
                    float sandMask=(1-Smooth(-1.65f,4.35f,shoreSand+(fine-.5f)*1.34f))*
                        Smooth(2.2f,7.8f,f.Shore)*Smooth(-.35f,2.1f,f.Perimeter)*Mathf.Clamp01(beach);
                    var sandColor=Color.Lerp(C(87,88,77),C(135,126,109),material);
                    sandColor=Color.Lerp(sandColor,C(71,79,63),Smooth(-2,4,shoreSand)*.60f);
                    sandColor=Tone(sandColor,1+micro*.76f+(grain>.994f?.13f:0));
                    Put(layers,counts,1,i,j,size,Alpha(sandColor,sandMask));
                }

                if(f.Path<1.3f)
                {
                    float swamp=1-ForestWeight(p);
                    if(p.y<5) swamp=0;
                    float village= (1-Smooth(-62,-36,p.x))*(1-Smooth(-45,-29,p.y));
                    float pathEdge=f.Path+(patch-.49f)*1.25f+(fine-.47f)*.42f+
                        (.2f+swamp*.35f)+(N(p,.12f)-.51f)*1.13f;
                    float visibility=(1-Smooth(-.68f-village*.19f,.57f,pathEdge))*Smooth(1.4f,7.2f,f.Shore);
                    float broken=Smooth(.23f,.65f,N(new Vector2(wx*.78f,wy*1.19f),.14f)*.74f+patch*.26f);
                    float painting=Mathf.Lerp(.44f,.78f,village);
                    painting=Mathf.Lerp(painting,.21f+.25f*broken,swamp);
                    painting*=Mathf.Lerp(.53f,1.12f,broken);
                    var pathColor=Color.Lerp(C(69,69,57),C(113,102,81),material);
                    pathColor=Color.Lerp(pathColor,C(64,65,53),swamp*.63f);
                    pathColor=Tone(pathColor,1+micro*1.19f+(fleck>.98f?.11f:0));
                    Put(layers,counts,2,i,j,size,Alpha(pathColor,painting*visibility));
                }
            }
            for(int k=0;k<groups.Length;k++)
                if(counts[k]>0) groups[k].Add(new Painting($"X{x}_Y{y}",new Vector2(x+Chunk/2f,y+Chunk/2f),layers[k]));
        }
        AddPaintings("Reclaimed Woodland Soil",reclaimArt,canopyReview,3);
        AddPaintings("Open Beach and Sand Transition",sandArt,canopyReview,3);
        AddPaintings("Faint Trails",trailsArt,canopyReview,4);
    }

    private static void SetActiveReview(GameObject go,bool active)
    {
        Undo.RecordObject(go,"Stage landscape visibility");
        go.SetActive(active);
    }
}

