using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal sealed partial class CrimsonTideLandscape
{
    private void PlaceVegetation()
    {
        var flora=Group(root,"Forest and Swamp Canopy");
        var under=Group(root,"Undergrowth and Leaf Litter");
        var reeds=Group(root,"Marsh Reeds and Floating Plants");
        var wrack=Group(root,"Dune Grass and Driftwood");
        var rocks=Group(root,"Northeast Rock Bank");
        var debris=Group(root,"Dead Trees and Fallen Wood");
        var all=AssetDatabase.FindAssets("t:Sprite",new[]{"Assets/Sprites/Decoration"})
            .Select(AssetDatabase.GUIDToAssetPath).Distinct()
            .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Sprite>().GroupBy(s=>s.name).ToDictionary(g=>g.Key,g=>g.First());
        Sprite[] Trees(string prefix,params int[] indexes) => indexes.Select(i=>all[prefix+i]).ToArray();
        Sprite[] trees=Trees("Bộ sprite tán cây rừng đa sắc_",0,6,8,8,6,0,2,11,9);
        Sprite[] bushes=Trees("Bộ sprite tán cây rừng đa sắc_",2,11,9,13,12,14);
        Sprite[] accents=Trees("Bộ sprite tán cây rừng đa sắc_",7,14,10);
        Sprite[] wood=all.Where(k=>k.Key.StartsWith("trunk_")||k.Key.StartsWith("stump_")||k.Key.StartsWith("log_")).Select(k=>k.Value).ToArray();
        var props=CreatePropAtlas();
        var placed=new List<(Vector2 Point,float Clearance)>();
        foreach(var p in originalTrees) placed.Add((p,2.9f));

        for(int i=0;i<10500;i++)
        {
            var p=new Vector2(R(-106,149),R(-114,112)); Terrain f=Sample(p.x,p.y);
            float cluster=N(p,.074f), variation=N(p,.033f);
            bool north=p.y>14;
            float radius=R(north?2.05f:2.2f,north?4.8f:4.9f);
            if(f.Shore<8 || f.Beach<-1 || f.Path<radius*.84f || f.Marsh<1.25f || f.Pond<2 ||
               HouseClearance(p,radius) || VillageClearing(p) || f.Perimeter<1 ||
               placed.Any(other=> (p-other.Point).sqrMagnitude<Mathf.Pow(radius*.61f+other.Clearance,2))) continue;
            float threshold=north?.43f:.37f;
            if(!north && f.Beach<9) threshold+=.15f;
            if(north && f.Marsh>9) threshold+=.035f;
            if(cluster*.72f+variation*.28f+R(-.13f,.13f)<threshold) continue;
            bool warm=R(0,1)<.095f;
            Sprite sprite=Pick(warm?accents:trees);
            Color tint=warm? C(156,142,148) : north?C(162,158,172):C(182,173,177);
            tint=Tone(tint,R(.77f,1.13f));
            Place(flora,sprite,p,radius*R(2f,2.7f),tint,9);
            placed.Add((p,radius*.70f)); newTrees++;
        }

        for(int i=0;i<6500;i++)
        {
            var p=new Vector2(R(-105,150),R(-116,110)); Terrain f=Sample(p.x,p.y);
            if(f.Perimeter<1 || f.Path<.08f || f.Shore<2.1f || HouseClearance(p,.9f)) continue;
            float patch=N(p,.23f), trunks=N(p,.057f);
            bool lakeside=Mathf.Abs(f.Pond)<2.5f && p.y> -22 && p.y<11 && p.x>-8 && p.x<29;
            if(f.Marsh<-.38f || f.Pond<-.55f)
            {
                if(patch>.56f && f.Marsh>-4.6f && f.Pond>-4.6f && R(0,1)<.39f)
                    Place(reeds,props["Floating leaves "+random.Next(4)],p,R(.85f,2.4f),C(159,174,139),6);
                continue;
            }
            if(f.Beach<1.8f)
            {
                if(f.Beach< -8 || patch+trunks*.35f < .61f) continue;
                Place(wrack,props["Sedge "+random.Next(5)],p,R(1.25f,3.8f),C(197,183,156),6);
                continue;
            }
            if((f.Marsh<2.6f && f.Wet>.34f) || lakeside)
            {
                if(patch>.43f && R(0,1)<.76f)
                    Place(reeds,props["Reeds "+random.Next(5)],p,R(1.45f,3.95f),C(186,186,153),6);
                continue;
            }
            if(patch*.68f+trunks*.32f+R(-.12f,.12f)<.49f) continue;
            if(R(0,1)>.50f && !VillageClearing(p))
                Place(under,Pick(bushes),p,R(1.1f,4.45f),Tone(C(162,179,150),R(.73f,1.07f)),7);
            else
                Place(under,props["Sedge "+random.Next(5)],p,R(.65f,2.2f),Tone(C(139,158,126),R(.79f,1.12f)),6);
        }

        var featureTrees=new[]
        {
            new Vector2(-80,58),new Vector2(-51,59),new Vector2(-10,70),new Vector2(30,70),
            new Vector2(72,56),new Vector2(92,74),new Vector2(41,37),new Vector2(-53,27),
            new Vector2(120,85),new Vector2(-64,89),new Vector2(65,103)
        };
        foreach(var p in featureTrees)
        {
            var f=Sample(p.x,p.y);
            if(f.Path>3 && f.Marsh>-5)
                Place(debris,props["Dead canopy "+random.Next(5)],p,R(6,10.6f),Tone(C(190,191,170),R(.82f,1)),9);
        }

        for(int i=0;i<340;i++)
        {
            var p=new Vector2(R(-102,140),R(-113,108)); Terrain f=Sample(p.x,p.y);
            if(f.Path<.38f || f.Perimeter<1 || f.Shore<1.9f || f.Marsh< -1.25f || f.Pond<.2f || HouseClearance(p,1.4f)) continue;
            if(f.Beach<1)
                Place(wrack,R(0,1)<.19f?Pick(wood):props["Rock "+random.Next(6)],p,R(.35f,2.25f),C(167,162,146),6);
            else
                Place(debris,R(0,1)<.55f?Pick(wood):props["Rock "+random.Next(6)],p,R(.78f,2.55f),C(154,164,143),7);
        }

        for(int i=0;i<175;i++)
        {
            var p=new Vector2(R(92,159),R(8,46));
            Terrain f=Sample(p.x,p.y);
            float patch=N(p,.12f);
            if(f.Shore<-.8f || f.Shore>13 || f.Marsh< -1.3f || patch<.41f || f.Path<2) continue;
            Place(rocks,props["Rock "+random.Next(6)],p,R(2.2f,6.4f),Tone(C(154,169,155),R(.76f,1.09f)),7);
        }
    }

    private bool HouseClearance(Vector2 p,float radius)
    {
        if(p.x>-44 || p.x<-92 || p.y> -14 || p.y<-95) return false;
        int step=Mathf.CeilToInt(radius);
        for(int y=-step;y<=step;y+=2)
        for(int x=-step;x<=step;x+=2)
        {
            var cell=houses.WorldToCell(p+new Vector2(x,y));
            if(houses.HasTile(cell)||buildings.HasTile(cell)||walls.HasTile(cell)) return true;
        }
        return false;
    }

    private static bool VillageClearing(Vector2 p) => p.x>-86 && p.x<-45 && p.y> -88 && p.y< -18;
    private Sprite Pick(Sprite[] sprites) => sprites[random.Next(sprites.Length)];

    private void Place(Transform parent,Sprite sprite,Vector2 p,float size,Color tint,int order)
    {
        var go=new GameObject(sprite.name,typeof(SpriteRenderer));
        go.transform.SetParent(parent,false);
        go.transform.position=new Vector3(p.x,p.y,0);
        go.transform.rotation=Quaternion.Euler(0,0,R(0,360));
        var r=go.GetComponent<SpriteRenderer>();
        r.sprite=sprite; r.sharedMaterial=unlit; r.sortingOrder=order; r.color=tint;
        go.transform.localScale=Vector3.one*(size/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y));
        r.flipX=random.Next(2)==0;
        if(parent.name!="Forest and Swamp Canopy") newProps++;
    }

    private Dictionary<string,Sprite> CreatePropAtlas()
    {
        const int size=128;
        var props=new List<Painting>();
        foreach(string name in new[]{"Sedge","Reeds","Floating leaves","Dead canopy","Rock"})
        {
            int variants=name=="Rock"?6:name=="Floating leaves"?4:5;
            for(int i=0;i<variants;i++)
            {
                var ink=new Ink(size);
                switch(name)
                {
                    case "Sedge": PaintBlades(ink,false); break;
                    case "Reeds": PaintBlades(ink,true); break;
                    case "Floating leaves": PaintLeaves(ink); break;
                    case "Dead canopy": PaintBranches(ink); break;
                    case "Rock": PaintRock(ink); break;
                }
                props.Add(new Painting(name+" "+i,Vector2.zero,ink.Pixels));
            }
        }
        return ImportAtlas("Wetland and Shore Props",props.ToArray(),size,0,24);
    }

    private void PaintBlades(Ink ink,bool reeds)
    {
        ink.Ellipse(new Vector2(66,58),24,17,C(25,28,19),.62f);
        int count=reeds?24:33;
        for(int i=0;i<count;i++)
        {
            Vector2 at=new Vector2(62+R(-14,14),57+R(-13,13));
            float theta=R(0,Mathf.PI*2);
            Vector2 ray=new Vector2(Mathf.Cos(theta),Mathf.Sin(theta));
            Vector2 side=new Vector2(-ray.y,ray.x);
            float length=R(19,56), bend=R(-16,16);
            Color blade=Color.Lerp(C(64,72,46),C(157,151,102),R(0,1));
            Vector2 last=at;
            for(int s=1;s<=7;s++)
            {
                float t=s/7f;
                Vector2 next=at+ray*length*t+side*bend*t*t;
                ink.Line(last+new Vector2(1,-1),next+new Vector2(1,-1),(1-t)*2.3f+.45f,C(25,30,23),.61f);
                ink.Line(last,next,(1-t)*1.6f+.37f,blade,.96f);
                last=next;
            }
            if(reeds && i%4==0)
                ink.Line(last-ray*5,last,1.47f,Color.Lerp(C(119,101,67),C(191,170,115),R(0,1)),.94f);
        }
    }

    private void PaintLeaves(Ink ink)
    {
        for(int i=0;i<11;i++)
        {
            Vector2 p=new Vector2(64+R(-40,40),64+R(-35,35));
            float r=R(4,13);
            ink.Ellipse(p+new Vector2(1,-2),r*1.09f,r*.79f,C(16,32,28),.79f);
            Color moss=Color.Lerp(C(70,87,53),C(119,130,73),R(0,1));
            ink.Ellipse(p,r,r*.70f,moss,.92f);
            ink.Line(p,p+new Vector2(r,-r*.28f),.8f,C(32,55,41),.75f);
            ink.Line(p+new Vector2(-r*.6f,r*.32f),p+new Vector2(r*.15f,r*.61f),.6f,C(144,150,102),.48f);
        }
    }

    private void PaintBranches(Ink ink)
    {
        Vector2 center=new Vector2(65,62);
        ink.Ellipse(center+new Vector2(4,-5),14,10,C(20,29,24),.49f);
        for(int i=0;i<9;i++)
            Branch(ink,center+new Vector2(R(-3,3),R(-3,3)),i*Mathf.PI*2/9+R(-.30f,.30f),R(20,32),R(2.1f,3.2f),3);
        ink.Ellipse(center,4.7f,3.7f,C(107,97,76),.95f);
        ink.Line(center+Vector2.left*3,center+Vector2.right*3,.79f,C(150,134,105),.9f);
    }

    private void Branch(Ink ink,Vector2 from,float angle,float length,float width,int child)
    {
        var ray=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        var joint=from+ray*length*.48f;
        angle+=R(-.37f,.37f);
        var tip=joint+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*length*.53f;
        Color bark=Color.Lerp(C(104,99,82),C(158,143,116),R(0,1));
        ink.Line(from+new Vector2(1,-2),joint+new Vector2(1,-2),width+1,C(28,33,28),.63f);
        ink.Line(from,joint,width,bark,.93f);
        ink.Line(joint,tip,width*.72f,bark,.92f);
        if(child==0) return;
        Branch(ink,tip,angle+R(-.56f,.55f),length*R(.51f,.72f),width*.58f,child-1);
        Branch(ink,joint,angle+(random.Next(2)==0?-1:1)*R(.62f,1.23f),length*R(.37f,.65f),width*.50f,child-1);
    }

    private void PaintRock(Ink ink)
    {
        var center=new Vector2(61,62);
        ink.Ellipse(center+new Vector2(7,-7),46,36,C(19,26,22),.8f);
        float height=R(.7f,.92f);
        float[] hard=new float[8];
        for(int i=0;i<hard.Length;i++) hard[i]=R(.84f,1.16f);
        for(int y=12;y<118;y++)
        for(int x=10;x<118;x++)
        {
            Vector2 p=new Vector2(x-center.x,(y-center.y)/height);
            float turn=(Mathf.Atan2(p.y,p.x)/Mathf.PI+1)*4;
            int facet=Mathf.FloorToInt(turn)%8;
            float limit=42*Mathf.Lerp(hard[facet],hard[(facet+1)%8],turn-Mathf.Floor(turn));
            float edge=limit-p.magnitude;
            if(edge<-.7f) continue;
            float grain=Hash(x,y), face=N(new Vector2(x+height*71,y),.08f);
            float lit=Mathf.Clamp01(.50f+p.y*.007f-p.x*.0048f+(face-.5f)*.61f+(grain-.5f)*.17f);
            Color tone=Color.Lerp(C(49,56,51),C(147,147,125),lit);
            float moss=Smooth(.50f,.74f,N(new Vector2(x,y+height*44),.115f))*Smooth(1,9,edge);
            tone=Color.Lerp(tone,C(105,119,78),moss*.65f);
            float crack=Mathf.Abs(p.y*.39f+p.x*.42f+N(new Vector2(x,y),.071f)*16);
            if(crack<1.1f && p.x> -19) tone=Tone(tone,.68f);
            tone=Tone(tone,.53f+Smooth(-.1f,6.5f,edge)*.47f);
            ink.Dot(x,y,tone,Smooth(-.7f,1,edge));
        }
    }

    private sealed class Ink
    {
        private readonly int size;
        public Color32[] Pixels { get; }
        public Ink(int size) { this.size=size; Pixels=new Color32[size*size]; }
        public void Dot(int x,int y,Color color,float a)
        {
            if(x<0||x>=size||y<0||y>=size||a<=0) return;
            int i=y*size+x;
            Color old=Pixels[i]; float alpha=a+old.a*(1-a);
            Color mixed=Color.Lerp(old,color,a/alpha);
            mixed.a=alpha; Pixels[i]=mixed;
        }
        public void Line(Vector2 from,Vector2 to,float width,Color color,float alpha)
        {
            Vector2 delta=to-from; float length2=Mathf.Max(delta.sqrMagnitude,.0001f);
            int minX=Mathf.FloorToInt(Mathf.Min(from.x,to.x)-width-1), maxX=Mathf.CeilToInt(Mathf.Max(from.x,to.x)+width+1);
            int minY=Mathf.FloorToInt(Mathf.Min(from.y,to.y)-width-1), maxY=Mathf.CeilToInt(Mathf.Max(from.y,to.y)+width+1);
            for(int y=minY;y<=maxY;y++)
            for(int x=minX;x<=maxX;x++)
            {
                Vector2 point=new Vector2(x+.5f,y+.5f);
                Vector2 projected=from+delta*Mathf.Clamp01(Vector2.Dot(point-from,delta)/length2);
                Dot(x,y,color,Mathf.Clamp01(width+.6f-Vector2.Distance(point,projected))*alpha);
            }
        }
        public void Ellipse(Vector2 center,float a,float b,Color color,float alpha)
        {
            for(int y=Mathf.FloorToInt(center.y-b-1);y<=Mathf.CeilToInt(center.y+b+1);y++)
            for(int x=Mathf.FloorToInt(center.x-a-1);x<=Mathf.CeilToInt(center.x+a+1);x++)
            {
                float u=(x+.5f-center.x)/a, v=(y+.5f-center.y)/b;
                float coverage=Mathf.Clamp01((1-Mathf.Sqrt(u*u+v*v))*4);
                Dot(x,y,color,coverage*alpha);
            }
        }
    }
}



