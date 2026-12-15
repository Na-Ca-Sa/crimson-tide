using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal sealed partial class CrimsonTideLandscape
{
    private const string PolishName="Landscape | Coast and Swamp Final Polish";
    private const string PolishBackup="map-polish-backup-20261215T220358269-f6b70907/Map_Development.live-before-polish.unity";
    private static readonly int[] ApprovedSwamp={1,4,6,8,13,14};

    [MenuItem("Tools/Crimson Tide/Stage Final Coast and Swamp Polish")]
    public static void StageFinalPolish()
    {
        var scene=SceneManager.GetActiveScene();
        var landscape=scene.GetRootGameObjects().SingleOrDefault(o=>o.name==RootName);
        if(scene.path!=ScenePath || EditorApplication.isPlayingOrWillChangePlaymode || !landscape ||
           !landscape.transform.Find(CanopyReviewName+"/Forest_Canopy/"+EdgeGrovesName) ||
           landscape.transform.Find(PolishName) || !File.Exists(PolishBackup))
            throw new InvalidOperationException("The active deep forest review and its live backup are required.");

        var work=new CrimsonTideLandscape {root=landscape.transform};
        work.unlit=AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        if(!work.unlit)throw new InvalidOperationException("Missing sprite render material.");
        for(int y=Bottom;y<=Top;y++)
        for(int x=Left;x<=Right;x++)
            work.fields[x-Left,y-Bottom]=work.Measure(new Vector2(x,y));
        work.BalanceTerrain();
        var permitted=LoadApprovedSprites();
        var expansion=work.root.Find(CanopyReviewName+"/Open Beach and Sand Transition");
        var original=work.root.Find("Sand and Dune Transition");
        if(!expansion||!original)throw new InvalidOperationException("Both existing beach layers are required.");
        work.GradeBeach(original,"Final Polish - Original Sand Color",false);
        work.GradeBeach(expansion,"Final Polish - Expanded Sand Color",true);
        work.PlaceApprovedSwampTrees(Group(work.root,PolishName),permitted);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Final coast and swamp polish staged without saving Map_Development.");
    }

    private static Dictionary<int,Sprite> LoadApprovedSprites()
    {
        var unitySprites=AssetDatabase.LoadAllAssetsAtPath(SwampSheet).OfType<Sprite>().ToArray();
        var permitted=new Dictionary<int,Sprite>();
        foreach(int id in ApprovedSwamp)
        {
            int i=id-1, row=i/4, col=i%4;
            var rect=new Rect(col*512,(3-row)*512,512,512);
            var sprite=unitySprites.Single(s=>s.rect==rect);
            permitted.Add(id,sprite);
            Debug.Log($"Approved swamp cell R{row+1} C{col+1}: {sprite.name}, Unity rect {sprite.rect}, pivot {sprite.pivot}.");
        }
        return permitted;
    }

    private void GradeBeach(Transform layer,string atlasName,bool expansion)
    {
        var renderers=layer.GetComponentsInChildren<SpriteRenderer>(false);
        var sourceTextures=new Dictionary<string,Texture2D>();
        try
        {
            var tiles=new List<Painting>();
            foreach(var renderer in renderers)
            {
                var sprite=renderer.sprite;
                if(!sprite || sprite.rect.width!=Pixels || sprite.rect.height!=Pixels ||
                   !Mathf.Approximately(sprite.pixelsPerUnit,Ppu))
                    throw new InvalidOperationException("Unexpected beach sprite: "+renderer.name);
                string path=AssetDatabase.GetAssetPath(sprite);
                if(!sourceTextures.TryGetValue(path,out var source))
                {
                    source=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    if(!source.LoadImage(File.ReadAllBytes(path)))throw new InvalidOperationException("Cannot read "+path);
                    sourceTextures.Add(path,source);
                }
                var rect=sprite.rect;
                const int size=Pixels+2*Padding;
                var crop=source.GetPixels((int)rect.x-Padding,(int)rect.y-Padding,size,size);
                var target=new Color32[crop.Length];
                Vector2 center=renderer.transform.position;
                for(int y=0;y<size;y++)
                for(int x=0;x<size;x++)
                {
                    int i=y*size+x;
                    Color input=crop[i];
                    if(input.a<.002f){target[i]=input;continue;}
                    Vector2 p=center+new Vector2((x-Padding+.5f)/Ppu-Chunk*.5f,(y-Padding+.5f)/Ppu-Chunk*.5f);
                    var f=Sample(p.x,p.y);
                    float margin=expansion?NewBeach(p,f):f.Beach;
                    float inland=Smooth(-1.75f,4.85f,margin);
                    float wet=Smooth(0,9.8f,f.Shore);
                    float dry=Smooth(6.2f,20.5f,f.Shore);
                    float detail=(input.r*.229f+input.g*.632f+input.b*.139f-.44f)*.59f;
                    Color sand=Color.Lerp(C(81,76,69),C(113,104,91),wet);
                    sand=Color.Lerp(sand,C(134,123,106),dry);
                    sand.r+=detail; sand.g+=detail; sand.b+=detail*.94f;
                    Color seam=Color.Lerp(input,C(92,90,73),.20f);
                    Color graded=Color.Lerp(sand,seam,inland*.83f);
                    // Copy the existing footprint and edge alpha, including its atlas padding.
                    graded.a=input.a;
                    target[i]=graded;
                }
                tiles.Add(new Painting(sprite.name,center,target));
            }
            var sprites=ImportAtlas(atlasName,tiles.ToArray(),Pixels,Padding,Ppu);
            foreach(var renderer in renderers)
            {
                Undo.RecordObject(renderer,"Grade beach palette locally");
                renderer.sprite=sprites[renderer.sprite.name];
                renderer.color=Color.white;
            }
            Debug.Log($"{layer.name}: {renderers.Length} beach sprite colors changed, original positions and alpha masks retained.");
        }
        finally
        {
            foreach(var texture in sourceTextures.Values)Object.DestroyImmediate(texture);
        }
    }

    private sealed class SwampSite
    {
        public Vector2 Point;
        public Terrain Ground;
        public float Bias;
        public bool Edge;
    }

    private void PlaceApprovedSwampTrees(Transform pass,Dictionary<int,Sprite> sprites)
    {
        var mature=Group(pass,"Swamp_Trees | Mature and Accent Canopies");
        var small=Group(pass,"Swamp_Trees | Low Transition Canopies");
        var branches=Group(pass,"Swamp_Trees | Sparse Bank Branches");
        var current=root.GetComponentsInChildren<SpriteRenderer>(false);
        var old=current.Where(r=>r.sprite&&AssetDatabase.GetAssetPath(r.sprite)==SwampSheet).ToArray();
        var forestCanopies=current.Where(r=>r.sprite&&(r.name=="Canopy_Renderer"||
            r.transform.parent.name=="Forest and Swamp Canopy")).Select(r=>
                (Point:(Vector2)r.transform.position,Radius:Mathf.Min(r.bounds.extents.x,r.bounds.extents.y))).ToArray();
        var shorelineSites=new[]
        {
            new Vector4(-88,78,19,20),new Vector4(-62,89,17,13),new Vector4(-40,70,18,12),
            new Vector4(-24,88,20,17),new Vector4(-5,68,13,13),new Vector4(26,92,18,13),
            new Vector4(32,62,17,15),new Vector4(55,77,16,20),new Vector4(74,57,15,11),
            new Vector4(83,88,17,17),new Vector4(106,71,14,19),new Vector4(113,94,20,12),
            new Vector4(131,58,15,15),new Vector4(143,85,19,21)
        };
        var sites=new List<SwampSite>();
        foreach(var r in old)
        {
            Vector2 p=r.transform.position;
            var f=Sample(p.x,p.y);
            if(f.Shore>8&&f.Marsh>-.15f&&f.Path>1.5f&&f.Pond>2.5f&&!BeachLane(p,f))
                sites.Add(new SwampSite{Point=p,Ground=f,Bias=R(.12f,.54f),Edge=ForestWeight(p)>.54f});
        }
        foreach(var focus in shorelineSites)
        for(int i=0;i<53;i++)
        {
            float theta=R(0,Mathf.PI*2), rad=Mathf.Sqrt(R(0,1));
            var p=new Vector2(focus.x+Mathf.Cos(theta)*rad*focus.z,focus.y+Mathf.Sin(theta)*rad*focus.w);
            Terrain f=Sample(p.x,p.y);
            if(f.Shore<8||f.Marsh<.1f||f.Path<2.7f||f.Perimeter<4.5f||f.Pond<3||
               ForestWeight(p)>.64f||BeachLane(p,f))continue;
            float closeness=1-Smooth(1.2f,10,f.Marsh);
            sites.Add(new SwampSite{Point=p,Ground=f,Bias=R(0,.50f)+.28f*closeness,Edge=ForestWeight(p)>.43f});
        }
        var chosen=new List<(Vector2 Point,float Width,int Id)>();
        var counts=new Dictionary<int,int>();
        int[] species={1,6,4,8,14,13};
        int[] quota={30,25,15,10,5,15};
        int k=0;
        foreach(int id in species)
        {
            int count=0;
            while(count<quota[k])
            {
                float canopyWidth=id==13?R(2.25f,3.85f):id==14?R(4.0f,5.65f):
                    id==8?R(4.7f,7.25f):id==4?R(5.45f,8.25f):R(6.0f,9.65f);
                bool low=id==13;
                bool bare=id==14;
                SwampSite best=null;
                float bestScore=-10;
                foreach(var site in sites)
                {
                    Vector2 p=site.Point;
                    var f=site.Ground;
                    if((!low && site.Edge) || f.Path<(low?1.55f:Mathf.Max(2.55f,canopyWidth*.41f)) ||
                       f.Marsh<(low?-.05f:bare?.3f:.45f) || f.Perimeter<canopyWidth*.37f ||
                       (bare&&f.Marsh>7.6f) || forestCanopies.Any(t=>(t.Point-p).sqrMagnitude<Mathf.Pow(t.Radius*.62f+canopyWidth*.31f,2)) ||
                       chosen.Any(t=>(t.Point-p).sqrMagnitude<Mathf.Pow(
                        bare&&t.Id==14?16:(t.Width+canopyWidth)*(low?.34f:.48f),2)))continue;
                    float score=site.Bias+R(0,.24f);
                    if(low && site.Edge) score+=.29f;
                    if(bare) score+=.24f*(1-Smooth(1.5f,6,f.Marsh));
                    if(id==8&&chosen.Any(t=>t.Id==8&&(t.Point-p).sqrMagnitude<140))score-=.42f;
                    if(score<=bestScore)continue;
                    best=site;bestScore=score;
                }
                if(best==null)break;
                var parent=low?small:bare?branches:mature;
                var tint=id==8||id==4?C(184,185,184):C(193,199,193);
                if(bare)tint=C(183,192,191);
                var tree=SwampSprite(parent,sprites[id],best.Point,canopyWidth/SwampCoverage[id-1],low?7:9,
                    Tone(tint,R(.95f,1.12f)),R(-180,180));
                tree.name=$"{sprites[id].name} | {count+1:00}";
                sites.Remove(best);
                chosen.Add((best.Point,canopyWidth,id));
                count++;
            }
            counts[id]=count;
            k++;
        }
        if(counts.Any(p=>p.Value==0))throw new InvalidOperationException("All six approved sprites must have a valid place in the swamp.");

        foreach(var r in old)SetActiveReview(r.gameObject,false);
        // Keep the prior root contact marks only when a replacement uses that bank.
        foreach(var r in current.Where(r=>r.transform.parent.name=="Root Contact Shadows" && r.gameObject.activeInHierarchy))
            if(!chosen.Any(t=>(t.Point-(Vector2)r.transform.position).sqrMagnitude<1.2f))
                SetActiveReview(r.gameObject,false);
        int incompatibleStumps=0;
        foreach(var r in current)
        {
            if(!r.sprite||!r.gameObject.activeInHierarchy||
               !(r.sprite.name.StartsWith("stump_")||r.sprite.name.StartsWith("Dead canopy")))continue;
            Vector2 p=r.transform.position;
            if(p.y<24||ForestWeight(p)>.49f)continue;
            SetActiveReview(r.gameObject,false);
            incompatibleStumps++;
        }

        var audit=root.GetComponentsInChildren<SpriteRenderer>(false)
            .Where(r=>r.sprite&&AssetDatabase.GetAssetPath(r.sprite)==SwampSheet).ToArray();
        if(audit.Length!=chosen.Count || audit.Any(r=>!sprites.Values.Contains(r.sprite)))
            throw new InvalidOperationException("Unexpected active swamp tree sprite.");
        Debug.Log($"Approved swamp trees: {string.Join(", ",counts.OrderBy(x=>x.Key).Select(x=>$"{x.Key:00}={x.Value}"))}. Unmatched stump or procedural tree objects hidden: {incompatibleStumps}.");
    }
}
