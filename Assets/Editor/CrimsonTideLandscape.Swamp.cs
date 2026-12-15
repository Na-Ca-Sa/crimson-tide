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

internal sealed partial class CrimsonTideLandscape
{
    private const string SwampSheet = "Assets/Sprites/Swamp/Swamp_Trees.png";
    private const string ForestSheet = "Assets/Sprites/Decoration/Bộ sprite tán cây rừng đa sắc.png";
    private const string SwampPassName = "Wetland | Willows, Mud and Grounded Stumps";
    private static readonly Vector2[] SwampPivots =
    {
        new Vector2(.50f,.50f),new Vector2(.50f,.55f),new Vector2(.50f,.55f),new Vector2(.52f,.52f),
        new Vector2(.49f,.49f),new Vector2(.51f,.50f),new Vector2(.49f,.49f),new Vector2(.51f,.49f),
        new Vector2(.54f,.45f),new Vector2(.50f,.46f),new Vector2(.51f,.46f),new Vector2(.51f,.49f),
        new Vector2(.50f,.49f),new Vector2(.49f,.49f),new Vector2(.51f,.47f),new Vector2(.46f,.47f)
    };
    // Fraction of each 512-pixel frame occupied by the main silhouette.
    private static readonly float[] SwampCoverage =
        { .93f,.90f,.85f,.88f,.85f,.87f,.73f,.77f,.74f,.74f,.89f,.57f,.51f,.58f,.46f,.54f };

    [MenuItem("Tools/Crimson Tide/Refine Swamp Trees and Stumps")]
    public static void RefineSwamp()
    {
        var scene=SceneManager.GetActiveScene();
        var landscapeRoot=scene.GetRootGameObjects().SingleOrDefault(go=>go.name==RootName);
        if(scene.path!=ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode || !landscapeRoot ||
           landscapeRoot.transform.Find(SwampPassName))
            throw new InvalidOperationException("Open the saved landscape in Map_Development before refining the swamp.");

        var work=new CrimsonTideLandscape();
        var swamp=ImportSwampSheet();
        work.root=landscapeRoot.transform;
        work.decoration=scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<Tilemap>(true))
            .Single(map=>map.name=="TM_Decoration");
        work.unlit=AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        if(!work.unlit || !work.root.Find("Forest and Swamp Canopy") || !work.root.Find("Dead Trees and Fallen Wood"))
            throw new InvalidOperationException("The landscape vegetation groups and sprite material are required.");

        var pass=Group(work.root,SwampPassName);
        var groundProps=work.CreateSwampGroundAtlas();
        var plants=AssetDatabase.LoadAllAssetsAtPath(ArtPath+"/Wetland and Shore Props.png")
            .OfType<Sprite>().ToDictionary(sprite=>sprite.name);
        work.RefineCanopy(pass,swamp,groundProps);
        work.RefineTransition(pass,swamp,groundProps,plants);
        work.GroundStumps(pass,groundProps);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Swamp refinement staged. Review the scene before saving.");
    }

    private static Sprite[] ImportSwampSheet()
    {
        AssetDatabase.ImportAsset(SwampSheet,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(SwampSheet);
        var forest=(TextureImporter)AssetImporter.GetAtPath(ForestSheet);
        importer.GetSourceTextureWidthAndHeight(out int width,out int height);
        if(width%4!=0 || height%4!=0 || !importer.DoesSourceTextureHaveAlpha())
            throw new InvalidOperationException("The swamp sheet must contain alpha and four equal rows and columns.");
        var forestSettings=new TextureImporterSettings();
        forest.ReadTextureSettings(forestSettings);
        var settings=new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType=forestSettings.spriteMeshType;
        importer.SetTextureSettings(settings);
        importer.textureType=TextureImporterType.Sprite;
        importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.alphaSource=TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency=true;
        importer.spritePixelsPerUnit=forest.spritePixelsPerUnit;
        importer.filterMode=forest.filterMode;
        importer.textureCompression=forest.textureCompression;
        importer.compressionQuality=forest.compressionQuality;
        importer.mipmapEnabled=forest.mipmapEnabled;
        var defaults=forest.GetDefaultPlatformTextureSettings();
        defaults.maxTextureSize=Mathf.Max(width,height);
        importer.SetPlatformTextureSettings(defaults);
        var standalone=forest.GetPlatformTextureSettings("Standalone");
        importer.SetPlatformTextureSettings(standalone);

        var factory=new SpriteDataProviderFactories();
        factory.Init();
        var provider=factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var old=provider.GetSpriteRects();
        var rects=new SpriteRect[16];
        int cellWidth=width/4,cellHeight=height/4;
        for(int i=0;i<rects.Length;i++)
        {
            string name=$"SwampTree_{i+1:00}";
            Rect rect=new Rect(i%4*cellWidth,(3-i/4)*cellHeight,cellWidth,cellHeight);
            var previous=old.FirstOrDefault(slice=>slice.name==name) ?? old.FirstOrDefault(slice=>slice.rect==rect);
            rects[i]=new SpriteRect {name=name,rect=rect,pivot=SwampPivots[i],
                alignment=SpriteAlignment.Custom,spriteID=previous!=null?previous.spriteID:GUID.Generate()};
        }
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(rects.Select(rect=>new SpriteNameFileIdPair(rect.name,rect.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        var sprites=AssetDatabase.LoadAllAssetsAtPath(SwampSheet).OfType<Sprite>().OrderBy(sprite=>sprite.name).ToArray();
        if(sprites.Length!=16 || sprites.Where((s,i)=>s.name!=rects[i].name || s.rect!=rects[i].rect ||
            !Mathf.Approximately(s.pixelsPerUnit,forest.spritePixelsPerUnit)).Any())
            throw new InvalidOperationException("The swamp sheet did not import as the requested 4 × 4 grid.");
        return sprites;
    }

    private void RefineCanopy(Transform pass,Sprite[] sprites,Dictionary<string,Sprite> groundProps)
    {
        var willows=Group(pass,"Willows and Twisted Wetland Canopy");
        var snags=Group(pass,"Dead and Bare Trees");
        var scrub=Group(pass,"Low Swamp Scrub");
        var contacts=Group(pass,"Root Contact Shadows");
        var forest=root.Find("Forest and Swamp Canopy");
        var templates=root.Find("Dead Trees and Fallen Wood");
        var newCanopy=new List<Vector2>();
        var swampMix=new[]{3,3,3,7,7,9,9,11,12,14,14,13,15,2,5,6};
        var openBanks=new[]{10,11,12,12,14,14,15,3,9};
        int swaps=0,thinned=0,snagsSwapped=0;
        foreach(var old in forest.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Vector2 p=old.transform.position;
            if(p.y<10) continue;
            var f=Measure(p);
            if(f.Shore<9 || f.Beach<0 || f.Wet<.26f || f.Pond<2.5f) continue;
            float slope=Smooth(10,40,p.y);
            float clearing=N(p,.085f);
            float v=Hash(Mathf.FloorToInt(p.x*7),Mathf.FloorToInt(p.y*7));
            if(v < Mathf.Lerp(.10f,.18f,slope) && (f.Marsh<3.5f || clearing<.50f || f.Path<3.2f))
            {
                Undo.RecordObject(old.gameObject,"Thin wetland canopy");
                old.gameObject.SetActive(false);
                thinned++;
                continue;
            }
            if(v>Mathf.Lerp(.23f,.90f,slope) || f.Marsh<-.8f) continue;

            int variant=f.Marsh<2.35f || f.Path<2.7f ? openBanks[random.Next(openBanks.Length)] : swampMix[random.Next(swampMix.Length)];
            if(variant==3 && newCanopy.Any(point=>(p-point).sqrMagnitude<100)) variant=9;
            float diameter=Mathf.Max(old.bounds.size.x,old.bounds.size.y);
            Undo.RecordObject(old.gameObject,"Switch to wetland species");
            old.gameObject.SetActive(false);
            AddWetlandTree(variant,sprites,p,diameter,f,willows,snags,scrub,contacts,groundProps);
            if(variant==3) newCanopy.Add(p);
            swaps++;
        }

        foreach(var old in templates.GetComponentsInChildren<SpriteRenderer>(true)
                     .Where(renderer=>renderer.sprite.name.StartsWith("Dead canopy")))
        {
            Vector2 p=old.transform.position;
            var f=Measure(p);
            if(p.y<19 || f.Shore<6 || f.Marsh< -2.3f || f.Path<2.5f) continue;
            int variant=new[]{10,11,12,14}[snagsSwapped%4];
            float diameter=Mathf.Max(old.bounds.size.x,old.bounds.size.y);
            Undo.RecordObject(old.gameObject,"Switch to a bare swamp tree");
            old.gameObject.SetActive(false);
            AddWetlandTree(variant,sprites,p,diameter,f,willows,snags,scrub,contacts,groundProps);
            snagsSwapped++;
        }

        // Bolder silhouettes at selected pools and at the bend in the raised boardless path.
        var focal=new[] {new Vector2(-82,57),new Vector2(-47,66),new Vector2(-26,39),
            new Vector2(31,75),new Vector2(63,55),new Vector2(89,73),new Vector2(101,48),
            new Vector2(61,96),new Vector2(-75,94),new Vector2(35,24)};
        SpriteRenderer[] silhouettes=willows.GetComponentsInChildren<SpriteRenderer>()
            .Concat(snags.GetComponentsInChildren<SpriteRenderer>())
            .Concat(forest.GetComponentsInChildren<SpriteRenderer>()).ToArray();
        for(int i=0;i<focal.Length;i++)
        {
            Vector2 origin=focal[i];
            for(int attempt=0;attempt<48;attempt++)
            {
                Vector2 p=origin+new Vector2(R(-5.5f,5.5f),R(-5.5f,5.5f)); var f=Measure(p);
                if(f.Marsh<.5f || f.Marsh>7 || f.Path<4.5f || f.Shore<8 ||
                   silhouettes.Any(r=>((Vector2)r.transform.position-p).sqrMagnitude<18)) continue;
                AddWetlandTree(i%3==0?11:3,sprites,p,R(8.6f,12.2f),f,willows,snags,scrub,contacts,groundProps);
                break;
            }
        }
        Debug.Log($"Wetland canopy: {swaps} species replacements, {snagsSwapped} snag replacements, {thinned} openings.");
    }

    private void AddWetlandTree(int variant,Sprite[] sprites,Vector2 p,float sourceDiameter,Terrain f,
        Transform willows,Transform snags,Transform scrub,Transform contacts,Dictionary<string,Sprite> details)
    {
        bool bare=variant==10||variant==11||variant==12||variant==14;
        bool low=variant==13||variant==15;
        float diameter=sourceDiameter*(low?R(.49f,.70f):bare?R(.87f,1.14f):R(.90f,1.15f));
        if(variant==3) diameter=Mathf.Clamp(diameter*1.08f,6.7f,12.4f);
        if(f.Path<4.2f) diameter=Mathf.Min(diameter,Mathf.Max(2.1f,f.Path*1.58f+1.5f));
        var target=bare?snags:low?scrub:willows;
        var tree=SwampSprite(target,sprites[variant-1],p,diameter/SwampCoverage[variant-1],low?7:9,
            Tone(bare?C(168,175,172):C(178,181,166),R(.85f,1.06f)), R(-180,180));
        tree.name=$"{(variant==3?"Willow":bare?"Snag":low?"Scrub":"Wetland tree")} {sprites[variant-1].name}";
        AddContact(contacts,details,p,diameter*(bare?.64f:.79f),f.Marsh<1.1f);
    }
}
