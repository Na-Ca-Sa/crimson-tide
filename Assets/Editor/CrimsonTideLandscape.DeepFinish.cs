using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed partial class CrimsonTideLandscape
{
    private const string EdgeGrovesName="Northern Woodland Groves";

    [MenuItem("Tools/Crimson Tide/Finish Deep Forest Review")]
    public static void FinishDeepForestReview()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.path!=ScenePath||EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Map_Development must be in Edit Mode.");
        var landscape=scene.GetRootGameObjects().Single(o=>o.name==RootName).transform;
        var review=landscape.Find(CanopyReviewName);
        if(!review||review.Find("Forest_Canopy/"+EdgeGrovesName))
            throw new InvalidOperationException("Stage the Deep Forest Review before finishing it.");
        var work=new CrimsonTideLandscape {root=landscape,canopyReview=review};
        work.unlit=AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        for(int y=Bottom;y<=Top;y++)
        for(int x=Left;x<=Right;x++)
            work.fields[x-Left,y-Bottom]=work.Measure(new Vector2(x,y));
        work.BalanceTerrain();
        work.FinishNorthernEdge();
        EditorSceneManager.MarkSceneDirty(scene);
        FrameOverview();
    }

    private void FinishNorthernEdge()
    {
        var canopy=canopyReview.Find("Forest_Canopy");
        var shade=canopyReview.Find("Forest_GroundDetails");
        var under=canopyReview.Find("Forest_Understory");
        var bank=Group(canopyReview,"Swamp_Trees and Water Margins");
        var grove=Group(canopy,EdgeGrovesName);
        var marks=root.GetComponentsInChildren<SpriteRenderer>(false).Where(r=>r.sprite &&
            (r.name=="Canopy_Renderer"||r.sprite.name.StartsWith("SwampTree_")||
             r.transform.parent.name=="Forest and Swamp Canopy"))
            .Select(r=>((Vector2)r.transform.position,Mathf.Min(r.bounds.extents.x,r.bounds.extents.y))).ToList();
        var forest=AssetDatabase.LoadAllAssetsAtPath(ForestSheet).OfType<Sprite>().ToDictionary(s=>s.name);
        var broad=new[]{0,6,8,6,8}.Select(i=>forest["Bộ sprite tán cây rừng đa sắc_"+i]).ToArray();
        var brush=new[]{2,9,11,12,13}.Select(i=>forest["Bộ sprite tán cây rừng đa sắc_"+i]).ToArray();
        var contact=AssetDatabase.LoadAllAssetsAtPath(ArtPath+"/Swamp Seep and Root Contacts.png").OfType<Sprite>()
            .Where(s=>s.name.StartsWith("Root contact")).ToArray();
        var reeds=AssetDatabase.LoadAllAssetsAtPath(ArtPath+"/Wetland and Shore Props.png").OfType<Sprite>()
            .Where(s=>s.name.StartsWith("Reeds")).ToArray();
        var swamp=AssetDatabase.LoadAllAssetsAtPath(SwampSheet).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        var groves=new[]{
            new Vector4(-77,47,15,15),new Vector4(-42,43,15,12),new Vector4(1,38,13,11),
            new Vector4(27,40,18,14),new Vector4(52,44,14,12),new Vector4(83,44,17,15),
            new Vector4(107,40,16,16),new Vector4(126,47,16,13)
        };
        var openings=new[]{new Vector3(-28,45,3.8f),new Vector3(16,32,5.5f),new Vector3(65,46,4.9f),
            new Vector3(86,52,3.6f),new Vector3(104,31,5f)};
        int serial=canopy.GetComponentsInChildren<SpriteRenderer>().Length;
        foreach(var area in groves)
        {
            var sub=Group(grove,$"Woodland tongue {area.x:0}");
            int placed=0;
            int target=area.x==1||area.x==126?7:11;
            for(int i=0;i<220 && placed<target;i++)
            {
                float angle=R(0,Mathf.PI*2), distance=Mathf.Pow(R(0,1),.57f);
                var p=new Vector2(area.x+Mathf.Cos(angle)*distance*area.z,area.y+Mathf.Sin(angle)*distance*area.w);
                float width=placed<2?R(12.6f,15.8f):placed<5?R(9.8f,12.9f):R(6.2f,9.2f);
                if(ForestWeight(p)<.65f||!GoodCanopySite(p,width,openings)||
                    marks.Any(m=>(p-m.Item1).sqrMagnitude<Mathf.Pow(m.Item2*.54f+width*.24f,2))) continue;
                GrowCanopy(sub,shade,contact,Pick(broad),p,width,++serial);
                marks.Add((p,width*.46f));
                placed++;
                for(int j=0;j<2;j++)
                {
                    var at=p+new Vector2(R(-.65f,.65f),R(-.65f,.65f))*width;
                    var f=Sample(at.x,at.y);
                    if(f.Path<1.1f||f.Marsh<0&&Reclaimed(at,f)<.72f||NewBeach(at,f)<4)continue;
                    SwampSprite(under,Pick(brush),at,R(2.1f,4.55f),7,C(139,157,163),R(-180,180));
                }
            }
        }

        var snagSites=new[]{new Vector2(-77,78),new Vector2(-45,65),new Vector2(-13,79),
            new Vector2(20,70),new Vector2(66,76),new Vector2(92,64),new Vector2(118,79)};
        var snags=new List<Vector2>();
        foreach(var site in snagSites)
        {
            for(int i=0;i<90;i++)
            {
                var p=site+new Vector2(R(-8,8),R(-7,7));
                var f=Sample(p.x,p.y);
                if(ForestWeight(p)>.46f||f.Marsh<.2f||f.Marsh>3.45f||f.Path<2.9f||f.Shore<11||
                    marks.Any(m=>(p-m.Item1).sqrMagnitude<54)||snags.Any(at=>(at-p).sqrMagnitude<258)) continue;
                int id=snags.Count%2==0?12:14;
                var r=SwampSprite(bank,swamp[id-1],p,R(6.8f,9.8f)/SwampCoverage[id-1],9,
                    C(194,199,201),R(-180,180));
                r.name=$"Isolated marsh snag {id:00}";
                snags.Add(p);
                for(int j=0;j<9;j++)
                {
                    Vector2 at=p+new Vector2(R(-4.2f,4.2f),R(-4.2f,4.2f));
                    var margin=Sample(at.x,at.y);
                    if(margin.Marsh<-.6f||margin.Marsh>2.2f||margin.Path<1.2f)continue;
                    SwampSprite(bank,Pick(reeds),at,R(1.7f,3.9f),6,C(173,176,151),R(-180,180));
                }
                break;
            }
        }

        foreach(var renderer in canopyReview.Find("Open Beach and Sand Transition").GetComponentsInChildren<SpriteRenderer>())
        {
            Undo.RecordObject(renderer,"Reduce contrast of beach sand");
            renderer.color=new Color(.94f,.96f,.99f,1);
        }
        Debug.Log($"Deep forest finish: {serial} independently editable crowns total, {snags.Count} isolated marsh snags.");
    }
}
