using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

internal sealed partial class CrimsonTideLandscape
{
    private readonly List<Vector2> canopyAnchors=new List<Vector2>();

    private void EditExistingVegetation()
    {
        var oldForest=root.Find("Forest and Swamp Canopy");
        var prior=root.Find(SwampPassName);
        var priorTrees=prior.GetComponentsInChildren<SpriteRenderer>(false)
            .Where(r=>r.sprite && r.sprite.name.StartsWith("SwampTree_")).ToArray();
        var whole=root.GetComponentsInChildren<SpriteRenderer>(false);
        int cleared=0, perspective=0, thinned=0, stumps=0;
        foreach(var r in whole)
        {
            if(!r.sprite || r.transform.IsChildOf(canopyReview)) continue;
            Vector2 p=r.transform.position;
            Terrain f=Sample(p.x,p.y);
            bool swampTree=r.sprite.name.StartsWith("SwampTree_");
            bool forestSprite=r.sprite.name.StartsWith("Bộ sprite");
            bool oldStump=r.sprite.name.StartsWith("stump_");
            bool log=r.sprite.name.StartsWith("trunk_")||r.sprite.name.StartsWith("log_");
            bool nature=swampTree||forestSprite||oldStump||log||r.sprite.name.StartsWith("Dead canopy")||
                r.sprite.name.StartsWith("Sedge")||r.sprite.name.StartsWith("Reeds")||r.sprite.name.StartsWith("Floating leaves")||
                r.sprite.name.StartsWith("Rock")||r.sprite.name.StartsWith("Root contact")||r.sprite.name.StartsWith("Wet ground")||
                r.sprite.name.StartsWith("Marsh seep");

            bool onBeach=BeachLane(p,f);
            if(nature && !onBeach && p.y<23 && Mathf.Abs(NewBeach(p,f)-1.2f)<.7f)
                onBeach=BeachLane(p,Measure(p));
            if(nature && (onBeach||((forestSprite||swampTree)&&OverhangsSand(r))))
            {
                SetActiveReview(r.gameObject,false);cleared++; continue;
            }
            if(r.sprite.name.StartsWith("Dead canopy"))
            {
                SetActiveReview(r.gameObject,false);thinned++;continue;
            }
            if(swampTree)
            {
                int id=SwampId(r.sprite);
                if(!ValidSwampSpecies(id))
                {
                    SetActiveReview(r.gameObject,false);perspective++;continue;
                }
                if(ForestWeight(p)>.66f && f.Marsh<4.9f && id!=13 && id!=15)
                {
                    SetActiveReview(r.gameObject,false);thinned++;continue;
                }
            }
            if(oldStump)
            {
                if(f.Path<1.75f || f.Marsh<.2f && p.y>9 || f.Pond<2 || r.sprite.name=="stump_04" ||
                    r.transform.parent.name=="Grounded Stumps" && p.y<-64)
                {
                    SetActiveReview(r.gameObject,false);stumps++;continue;
                }
                Undo.RecordObjects(new UnityEngine.Object[]{r,r.transform},"Reduce stump silhouette");
                r.sortingOrder=7;
                float diameter=Mathf.Max(r.bounds.size.x,r.bounds.size.y);
                if(diameter>2.12f)r.transform.localScale*=2.12f/diameter;
                r.color=Color.Lerp(r.color,C(172,177,166),.53f);
            }
            if(nature && Reclaimed(p,f)>.72f && (r.sprite.name.StartsWith("Floating leaves")||
                r.sprite.name.StartsWith("Reeds") || r.sprite.name.StartsWith("Marsh seep")) &&
                Hash(Mathf.FloorToInt(p.x*7),Mathf.FloorToInt(p.y*7))>.18f)
            {
                SetActiveReview(r.gameObject,false);thinned++;continue;
            }
            if(forestSprite)
            {
                bool canopy=oldForest && r.transform.IsChildOf(oldForest);
                if(canopy && ForestWeight(p)<.42f && !VillageFootprint(p) &&
                   (f.Marsh<.9f || Hash(Mathf.FloorToInt(p.x*6),Mathf.FloorToInt(p.y*6))<.37f))
                {
                    SetActiveReview(r.gameObject,false);thinned++;continue;
                }
                Undo.RecordObject(r,"Unify vegetation colors");
                Color aimed=WarmForestSprite(r.sprite)?C(132,151,176):C(166,169,186);
                r.color=Color.Lerp(r.color,aimed,.66f);
                if(canopy) canopyAnchors.Add(p);
            }
        }

        var treesPlaced=new List<(Vector2 point,bool bare)>();
        foreach(var r in priorTrees.Where(r=>r.gameObject.activeInHierarchy).OrderBy(r=>SwampId(r.sprite)==3?0:1)
                     .ThenBy(r=>Hash(Mathf.FloorToInt(r.transform.position.x*9),Mathf.FloorToInt(r.transform.position.y*9))))
        {
            Vector2 p=r.transform.position;
            int id=SwampId(r.sprite);
            bool bare=id==12||id==14;
            bool scrub=id==13||id==15;
            float width=Mathf.Max(r.bounds.size.x,r.bounds.size.y);
            var f=Sample(p.x,p.y);
            if(f.Marsh<-.9f || f.Path<.6f || (bare&&f.Path<2.4f) || treesPlaced.Any(other=>
                   (other.point-p).sqrMagnitude < Mathf.Pow(bare && other.bare ? 17 : scrub ? 3.2f : other.bare ? 6.7f : 7.8f,2)))
            {
                SetActiveReview(r.gameObject,false);thinned++;continue;
            }
            Undo.RecordObjects(new UnityEngine.Object[]{r,r.transform},"Grade and space wetland trees");
            r.color=Color.Lerp(r.color,bare?C(193,205,209):C(195,197,193),.76f);
            float max=scrub?4.7f:bare?8.5f:id==3?10.9f:9.2f;
            if(width>max)r.transform.localScale*=max/width;
            treesPlaced.Add((p,bare));
        }
        var stumpPositions=root.GetComponentsInChildren<SpriteRenderer>(false)
            .Where(r=>r.sprite&&r.sprite.name.StartsWith("stump_")).Select(r=>(Vector2)r.transform.position).ToArray();
        foreach(var r in prior.GetComponentsInChildren<SpriteRenderer>(false))
        {
            if(!r.sprite || (r.transform.parent.name!="Root Contact Shadows" && r.transform.parent.name!="Soil and Contact Shadows")) continue;
            Vector2 p=r.transform.position;
            bool keep=r.transform.parent.name=="Root Contact Shadows"
                ? treesPlaced.Any(other=>(other.point-p).sqrMagnitude<1.25f)
                : stumpPositions.Any(other=>(other-p).sqrMagnitude<1.25f);
            if(!keep) SetActiveReview(r.gameObject,false);
            else {Undo.RecordObject(r,"Soften contact shadows");r.color=new Color(1,1,1,.58f);}
        }

        Undo.RegisterCompleteObjectUndo(decoration,"Clear original vegetation from expanded sand");
        var remove=new List<Vector3Int>();
        foreach(var cell in decoration.cellBounds.allPositionsWithin)
        {
            var tile=decoration.GetSprite(cell);
            if(!tile) continue;
            var p=(Vector2)decoration.GetCellCenterWorld(cell);
            var f=Sample(p.x,p.y);
            bool clean=BeachLane(p,f);
            if(!clean && tile.bounds.size.x>3.5f)
            {
                float radius=tile.bounds.size.x*.39f;
                clean=BeachLane(p+Vector2.right*radius,Sample(p.x+radius,p.y))||
                    BeachLane(p+Vector2.down*radius,Sample(p.x,p.y-radius));
            }
            if(clean)remove.Add(cell);
            else if(tile.name.StartsWith("Bộ sprite"))canopyAnchors.Add(p);
        }
        decoration.SetTiles(remove.ToArray(),new TileBase[remove.Count]);
        decoration.color=C(161,158,178);
        Debug.Log($"Vegetation pass: {cleared+remove.Count} objects or tiles cleared from the sand, {perspective} perspective mismatches hidden, {thinned} wetland objects thinned or moved out of the design, {stumps} unsuitable stump instances hidden. {treesPlaced.Count} wetland sheet instances retained.");
    }

    private bool OverhangsSand(SpriteRenderer r)
    {
        var b=r.bounds;
        Vector2 p=r.transform.position;
        float radius=Mathf.Min(b.extents.x,b.extents.y)*.87f;
        foreach(var d in new[]{Vector2.right,Vector2.left,Vector2.up,Vector2.down,new Vector2(.707f,-.707f),new Vector2(-.707f,-.707f)})
        {
            Vector2 q=p+d*radius;
            var f=Sample(q.x,q.y);
            if(q.y<22 && f.Shore>0 && NewBeach(q,f)<-1.25f) return true;
        }
        return false;
    }

    private static int SwampId(Sprite sprite) => int.Parse(sprite.name.Substring(sprite.name.Length-2));
    private static bool ValidSwampSpecies(int id) => id==3||id==7||id==12||id==13||id==14||id==15;
    private static bool WarmForestSprite(Sprite s) => s.name.EndsWith("_7")||s.name.EndsWith("_10")||s.name.EndsWith("_1")||s.name.EndsWith("_14");

    private void BuildCanopyGroups()
    {
        var canopy=Group(canopyReview,"Forest_Canopy");
        var under=Group(canopyReview,"Forest_Understory");
        var shade=Group(canopyReview,"Forest_GroundDetails");
        var source=AssetDatabase.LoadAllAssetsAtPath(ForestSheet).OfType<Sprite>().ToDictionary(s=>s.name);
        var broad=new[]{0,6,8}.Select(i=>source["Bộ sprite tán cây rừng đa sắc_"+i]).ToArray();
        var understory=new[]{2,9,11,12,13}.Select(i=>source["Bộ sprite tán cây rừng đa sắc_"+i]).ToArray();
        var contact=AssetDatabase.LoadAllAssetsAtPath(ArtPath+"/Swamp Seep and Root Contacts.png").OfType<Sprite>()
            .Where(s=>s.name.StartsWith("Root contact")).OrderBy(s=>s.name).ToArray();
        var former=root.Find("Forest and Swamp Canopy");
        var clusters=new[]
        {
            new Vector4(-79,19,21,17),new Vector4(-56,37,26,14),new Vector4(-31,29,14,13),
            new Vector4(-52,-10,22,15),new Vector4(-95,-33,12,24),new Vector4(-40,-29,12,15),
            new Vector4(-25,-62,20,17),new Vector4(-32,-86,18,15),new Vector4(4,-64,20,15),
            new Vector4(30,-52,22,14),new Vector4(37,-23,13,16),new Vector4(32,10,16,16),
            new Vector4(54,26,17,13),new Vector4(76,35,19,13),new Vector4(-88,42,16,14)
        };
        var openings=new[]
        {
            new Vector3(-54,16,5.2f),new Vector3(-37,4,4f),new Vector3(27,-29,4.4f),
            new Vector3(-17,-53,3.4f),new Vector3(53,16,5.2f),new Vector3(-69,-11,4.2f)
        };
        var added=new List<(Vector2 point,float radius)>();
        int serial=0;
        foreach(var c in clusters)
        {
            Vector2 center=new Vector2(c.x,c.y);
            var members=Group(canopy,$"Grove {c.x:0} {c.y:0}");
            int oldGrowth=0,newGrowth=0;
            var local=former.GetComponentsInChildren<SpriteRenderer>(false)
                .Where(r=>r.sprite && broad.Contains(r.sprite) && ((Vector2)r.transform.position-center).sqrMagnitude < Mathf.Min(c.z,c.w)*Mathf.Min(c.z,c.w))
                .OrderBy(r=>((Vector2)r.transform.position-center).sqrMagnitude).ToArray();
            foreach(var old in local)
            {
                if(oldGrowth>=3) break;
                if(!old.gameObject.activeSelf)continue;
                Vector2 p=old.transform.position;
                float width=Mathf.Max(old.bounds.size.x,old.bounds.size.y)*R(1.32f,1.69f);
                width=Mathf.Clamp(width,9.4f,oldGrowth==0?15.3f:12.4f);
                if(!GoodCanopySite(p,width,openings) || added.Any(k=>(k.point-p).sqrMagnitude<25))continue;
                SetActiveReview(old.gameObject,false);
                GrowCanopy(members,shade,contact,old.sprite,p,width,++serial);
                added.Add((p,width*.46f)); oldGrowth++;
            }
            for(int i=0;i<150 && newGrowth<14;i++)
            {
                float angle=R(0,Mathf.PI*2), t=Mathf.Sqrt(R(0,1));
                Vector2 p=center+new Vector2(Mathf.Cos(angle)*c.z,Mathf.Sin(angle)*c.w)*t;
                float width=newGrowth<2?R(11.4f,15.8f):newGrowth<6?R(8.8f,12.8f):R(5.1f,8.5f);
                if(ForestWeight(p)<.72f || !GoodCanopySite(p,width,openings) ||
                   canopyAnchors.Any(point=>(point-p).sqrMagnitude<Mathf.Pow(width*.22f+1.9f,2)) ||
                   added.Any(k=>(k.point-p).sqrMagnitude<Mathf.Pow(k.radius*.62f+width*.23f,2))) continue;
                GrowCanopy(members,shade,contact,Pick(broad),p,width,++serial);
                added.Add((p,width*.46f));newGrowth++;
                for(int j=0;j<3;j++)
                {
                    Vector2 at=p+new Vector2(R(-width*.49f,width*.49f),R(-width*.49f,width*.49f));
                    var f=Sample(at.x,at.y);
                    if(f.Path<.82f || f.Pond<.35f || NewBeach(at,f)<3.7f || f.Marsh<0 && Reclaimed(at,f)<.62f)continue;
                    SwampSprite(under,Pick(understory),at,R(1.65f,3.75f),7,Tone(C(139,154,164),R(.76f,1.12f)),R(-180,180));
                }
            }
        }
        var all=canopy.GetComponentsInChildren<SpriteRenderer>(true);
        Debug.Log($"Forest canopy: {all.Length} independently fadeable canopy renderers across {clusters.Length} groves; {all.Count(r=>Mathf.Max(r.bounds.size.x,r.bounds.size.y)>=11)} broad crowns.");
    }

    private bool GoodCanopySite(Vector2 p,float size,Vector3[] openings)
    {
        var f=Sample(p.x,p.y);
        if(VillageFootprint(p) || f.Path<2.6f || f.Pond<1.25f || f.Perimeter<size*.25f ||
           NewBeach(p,f)<size*.48f+1.65f || f.Marsh<-.35f&&Reclaimed(p,f)<.67f ||
           openings.Any(v=>((Vector2)v-p).sqrMagnitude<v.z*v.z))return false;
        return true;
    }

    private void GrowCanopy(Transform grove,Transform shade,Sprite[] contact,Sprite sprite,Vector2 p,float width,int serial)
    {
        // The stationary anchor represents a possible future trunk footprint. The only
        // visible crown lives on its child and has an independently editable alpha.
        var anchor=new GameObject($"Tree {serial:000} | Trunk Anchor").transform;
        anchor.SetParent(grove,false);
        anchor.position=p;
        var crown=SwampSprite(anchor,sprite,p+new Vector2(R(-.54f,.54f),R(-.46f,.46f)),width,
            12,Tone(C(160,166,181),R(.76f,1.13f)),R(-180,180));
        crown.name="Canopy_Renderer";
        if(contact.Length>0)
        {
            var shadow=SwampSprite(shade,Pick(contact),p+new Vector2(.38f,-.46f),width*1.24f,5,
                new Color(.82f,.90f,.94f,.55f),R(-180,180));
            shadow.name="Soft canopy shade";
        }
    }
}

