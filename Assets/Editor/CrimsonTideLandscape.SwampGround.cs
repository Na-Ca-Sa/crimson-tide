using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal sealed partial class CrimsonTideLandscape
{
    private Dictionary<string,Sprite> CreateSwampGroundAtlas()
    {
        const int size=128;
        var art=new List<Painting>();
        for(int type=0;type<3;type++)
        for(int variant=0;variant<5;variant++)
        {
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                var p=new Vector2((x+.5f-size/2f)/52,(y+.5f-size/2f)/46);
                var n=new Vector2(x+variant*47,y+type*63);
                float edge=1-Mathf.Sqrt(p.x*p.x+p.y*p.y*1.29f)+(N(n,.07f)-.5f)*.32f;
                float broad=N(n,.043f), fine=N(n,.23f), grain=Hash(x+variant*293,y+type*117);
                Color c;
                if(type==0)
                {
                    float shape=Smooth(.04f,.72f,edge);
                    c=Color.Lerp(C(25,30,24),C(64,62,46),broad*.54f);
                    c.a=shape*(.44f+fine*.26f);
                    if(grain>.971f) c=Color.Lerp(c,Alpha(C(106,94,66),c.a),.39f);
                }
                else
                {
                    float ox=p.x+(N(n,.045f)-.5f)*.27f;
                    float oy=p.y-.17f*p.x*p.x;
                    float inset=Mathf.Sqrt(ox*ox+oy*oy*1.64f);
                    float core=1-inset+(N(n,.10f)-.5f)*.21f;
                    float dark=Smooth(.14f,.69f,edge);
                    float glint=N(new Vector2(n.x*.73f,n.y*1.67f),.12f);
                    Color clay=Color.Lerp(C(34,40,34),C(76,76,57),broad*.55f+fine*.20f);
                    if(type==1)
                    {
                        float bank=Smooth(.30f,.51f,core), lip=(1-Smooth(.05f,.20f,Mathf.Abs(core-.40f)));
                        var water=Color.Lerp(C(18,34,36),C(54,70,66),broad*.35f+glint*.44f);
                        clay=Color.Lerp(clay,C(76,82,64),lip*.41f);
                        c=Color.Lerp(clay,water,bank);
                        c.a=Mathf.Max(dark*.78f,bank*.95f);
                    }
                    else
                    {
                        c=Color.Lerp(clay,C(45,60,51),fine*.51f);
                        c.a=dark*(.42f+fine*.22f);
                    }
                    c=Tone(c,1+(grain-.5f)*.095f);
                }
                pixels[y*size+x]=c;
            }
            string name=(type==0?"Root contact":type==1?"Marsh seep":"Wet ground")+" "+variant;
            art.Add(new Painting(name,Vector2.zero,pixels));
        }
        return ImportAtlas("Swamp Seep and Root Contacts",art.ToArray(),size,0,24);
    }

    private void RefineTransition(Transform pass,Sprite[] swamp,Dictionary<string,Sprite> details,Dictionary<string,Sprite> plants)
    {
        var moisture=Group(pass,"Transition Mud and Small Seep Pools");
        var margins=Group(pass,"Transition Sedges and Bank Scrub");
        var anchors=new[] {new Vector2(-79,13),new Vector2(-66,9),new Vector2(-47,17),
            new Vector2(-33,13),new Vector2(-8,20),new Vector2(4,17),new Vector2(28,16),
            new Vector2(44,6),new Vector2(47,23),new Vector2(62,12),new Vector2(72,20)};
        var pools=new List<Vector2>();
        foreach(Vector2 anchor in anchors)
        {
            for(int attempt=0;attempt<46;attempt++)
            {
                Vector2 p=anchor+new Vector2(R(-5,5),R(-3.5f,3.5f));
                var f=Measure(p);
                if(f.Pond<3.5f || f.Marsh<1.35f || f.Path<3.4f || f.Shore<6 || f.Beach<0 ||
                   pools.Any(other=>(p-other).sqrMagnitude<29)) continue;
                float width=Mathf.Min(R(3.1f,6.4f),f.Path*1.35f);
                var shape=SwampSprite(moisture,details["Marsh seep "+random.Next(5)],p,width,4,Color.white,R(-180,180));
                shape.name="Seep pool "+(pools.Count+1);
                pools.Add(p);
                for(int j=0;j<8;j++)
                {
                    Vector2 edge=p+new Vector2(R(-.64f,.64f),R(-.60f,.60f))*width;
                    var bank=Measure(edge);
                    if((edge-p).sqrMagnitude<width*width*.09f || bank.Path<.8f ||
                       bank.Pond<2 || bank.Marsh<-.8f) continue;
                    var sp=plants[(j%3==0?"Sedge ":"Reeds ")+random.Next(5)];
                    SwampSprite(margins,sp,edge,R(1.2f,2.7f),6,Tone(C(170,172,142),R(.83f,1.0f)),R(-180,180));
                }
                break;
            }
        }

        var last=new List<Vector2>();
        for(int i=0;i<400;i++)
        {
            var p=new Vector2(R(-94,85),R(1,33));
            var f=Measure(p);
            if(f.Wet<.19f||f.Path<1.25f||f.Pond<1.75f||f.Beach<1.5f||f.Marsh<-.3f||
               N(p,.17f)<.48f||last.Any(other=>(p-other).sqrMagnitude<9)||
               pools.Any(other=>(p-other).sqrMagnitude<5)) continue;
            last.Add(p);
            if(f.Path>2.4f && f.Marsh>1f)
                SwampSprite(moisture,details["Wet ground "+random.Next(5)],p,
                    Mathf.Min(R(2.2f,6.3f),f.Path*1.72f),3,Color.white,R(-180,180));
            if(f.Marsh<5.8f)
                SwampSprite(margins,plants["Reeds "+random.Next(5)],p,R(1.1f,2.85f),6,C(182,181,152),R(-180,180));
            else if(i%3==0)
            {
                int variant=i%2==0?13:15;
                SwampSprite(margins,swamp[variant-1],p,R(1.15f,2.2f)/SwampCoverage[variant-1],7,
                    C(175,184,160),R(-180,180));
            }
        }
        Debug.Log($"Forest–swamp transition: {pools.Count} small seep pools.");
    }

    private void GroundStumps(Transform pass,Dictionary<string,Sprite> details)
    {
        var stumps=Group(pass,"Grounded Stumps");
        var contacts=Group(stumps,"Soil and Contact Shadows");
        var types=Enumerable.Range(1,4).Select(i=>AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/Decoration/stump_{i:00}.png")).ToArray();
        if(types.Any(sprite=>!sprite)) throw new InvalidOperationException("The rooted stump sprites could not be loaded.");
        var legacyCells=new List<Vector3Int>();
        foreach(var cell in decoration.cellBounds.allPositionsWithin)
        {
            var sprite=decoration.GetSprite(cell);
            if(sprite && sprite.name.StartsWith("Gemini_Generated_Image_pk76spk76spk76sp_",StringComparison.Ordinal))
                legacyCells.Add(cell);
        }
        Undo.RegisterCompleteObjectUndo(decoration,"Replace detached stump tiles");
        int kept=0;
        foreach(var cell in legacyCells)
        {
            Vector2 p=decoration.GetCellCenterWorld(cell);
            decoration.SetTile(cell,null);
            var f=Measure(p);
            // Leave the narrow bends and the cluster immediately around the pond uncluttered.
            if(f.Path<1.1f || (p.x>6 && p.x<15 && p.y> -39)) continue;
            if(f.Path<2.4f) p+=new Vector2(p.x<0?1.10f:-.95f,-.48f);
            var type=types[(kept+1)%types.Length];
            float diameter=R(1.85f,2.75f);
            var placed=SwampSprite(stumps,type,p,diameter,7,Tone(C(180,182,167),R(.90f,1.01f)),R(-180,180));
            placed.name="Rooted stump "+(kept+1);
            AddContact(contacts,details,p,diameter*1.65f,false);
            kept++;
        }

        foreach(var renderer in root.Find("Dead Trees and Fallen Wood").GetComponentsInChildren<SpriteRenderer>(true)
                     .Where(r=>r.sprite.name.StartsWith("stump_",StringComparison.Ordinal)))
        {
            Vector2 p=renderer.transform.position;
            var f=Measure(p);
            if(f.Path<.45f || f.Marsh<-.8f || f.Pond<.4f || f.Shore<2.4f)
            {
                Undo.RecordObject(renderer.gameObject,"Remove stump from open trail or water");
                renderer.gameObject.SetActive(false);
                continue;
            }
            Undo.RecordObjects(new UnityEngine.Object[]{renderer,renderer.transform},"Seat stump into soil");
            float width=Mathf.Max(renderer.bounds.size.x,renderer.bounds.size.y);
            if(width>2.65f) renderer.transform.localScale*=2.65f/width;
            renderer.sortingOrder=7;
            renderer.color=Color.Lerp(renderer.color,C(172,176,164),.47f);
            Vector2 pivot=renderer.sprite.pivot;
            Vector2 normalized=pivot/renderer.sprite.rect.size;
            Vector2 rootOffset=(new Vector2(.50f,.48f)-normalized)*renderer.sprite.rect.size/renderer.sprite.pixelsPerUnit;
            if(renderer.flipX) rootOffset.x=-rootOffset.x;
            Vector2 contact=renderer.transform.TransformPoint(rootOffset);
            AddContact(contacts,details,contact,Mathf.Min(width,2.65f)*1.62f,f.Wet>.38f);
        }
        Debug.Log($"Stumps: {legacyCells.Count} large Tilemap sprites reviewed, {kept} replaced with smaller rooted instances.");
    }

    private void AddContact(Transform group,Dictionary<string,Sprite> atlas,Vector2 p,float width,bool wet)
    {
        var sprite=atlas[(wet?"Wet ground ":"Root contact ")+random.Next(5)];
        SwampSprite(group,sprite,p+new Vector2(.11f,-.19f),width,5,Color.white,R(-55,55));
    }

    private SpriteRenderer SwampSprite(Transform container,Sprite sprite,Vector2 position,float width,int order,Color color,float angle)
    {
        var go=new GameObject(sprite.name,typeof(SpriteRenderer));
        go.transform.SetParent(container,false);
        go.transform.position=new Vector3(position.x,position.y,0);
        go.transform.rotation=Quaternion.Euler(0,0,angle);
        go.transform.localScale=Vector3.one*(width/Mathf.Max(sprite.rect.width,sprite.rect.height)*sprite.pixelsPerUnit);
        var renderer=go.GetComponent<SpriteRenderer>();
        renderer.sprite=sprite;
        renderer.sharedMaterial=unlit;
        renderer.sortingOrder=order;
        renderer.color=color;
        return renderer;
    }
}


