using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using Object = UnityEngine.Object;

internal sealed partial class CrimsonTideLandscape
{
    private sealed class Painting
    {
        public readonly string Name;
        public readonly Vector2 Center;
        public readonly Color32[] Pixels;
        public Painting(string name,Vector2 center,Color32[] pixels) { Name=name; Center=center; Pixels=pixels; }
    }

    private void PaintLandscape()
    {
        var groundArt=new List<Painting>(); var beachArt=new List<Painting>(); var marshArt=new List<Painting>();
        var trailArt=new List<Painting>(); var seaArt=new List<Painting>(); var pondArt=new List<Painting>();
        for(int y=Bottom;y<Top;y+=Chunk)
        for(int x=Left;x<Right;x+=Chunk)
        {
            int size=Pixels+2*Padding;
            var layers=new Color32[6][];
            var counts=new int[6];
            for(int i=0;i<layers.Length;i++) layers[i]=new Color32[size*size];
            for(int j=0;j<size;j++)
            for(int i=0;i<size;i++)
            {
                float wx=x+(i-Padding+.5f)/Ppu, wy=y+(j-Padding+.5f)/Ppu;
                var p=new Vector2(wx,wy); Terrain f=Sample(wx,wy);
                float land=Smooth(-.6f,.55f,f.Shore)*Smooth(-1,3,f.Perimeter);
                float large=N(p,.058f), medium=N(p,.28f), fine=N(p,1.85f), grain=Hash(x*Ppu+i-Padding,y*Ppu+j-Padding);
                float wet=Mathf.Clamp01(f.Wet+.12f*(medium-.5f));
                float sand= (1-Smooth(-2.8f,5.1f,f.Beach+(fine-.5f)*1.25f))*land;
                float mottling=Mathf.Clamp01(.5f+(large-.5f)*1.05f+(medium-.5f)*.55f+(fine-.5f)*.39f);
                float mulch=(fine-.5f)*.12f+(grain-.5f)*.045f;
                Color groundColor=Color.Lerp(DarkSoil,LitSoil,mottling);
                groundColor=Color.Lerp(groundColor,Color.Lerp(C(30,40,37),WetSoil,mottling),wet*.88f);
                float forestFloor=1-Smooth(-.1f,4.7f,f.Marsh);
                groundColor=Color.Lerp(groundColor,C(36,44,38),forestFloor*.48f*wet);
                float canopyShade=Smooth(.46f,.76f,N(new Vector2(wx+1.4f,wy+2),.069f))*.27f;
                groundColor=Tone(groundColor,1+mulch-canopyShade);
                float fleck=Hash(Mathf.FloorToInt(wx*5),Mathf.FloorToInt(wy*5.3f));
                if(fleck>.978f) groundColor=Color.Lerp(groundColor,C(110,100,73),.13f+medium*.20f);
                float bank=1-Smooth(-.5f,4.8f,Mathf.Abs(f.Pond));
                groundColor=Color.Lerp(groundColor,C(37,48,42),bank*.5f);
                Put(layers,counts,0,i,j,size,Alpha(groundColor,land));
                
                Color drySand=Color.Lerp(C(93,89,77),C(137,126,110),mottling);
                float surf=Smooth(-.3f,8.3f,f.Shore+(medium-.5f)*1.5f);
                Color beachColor=Color.Lerp(C(63,64,58),drySand,surf);
                beachColor=Color.Lerp(beachColor,C(79,81,66),Smooth(-5,4,f.Beach)*.71f);
                float shells=grain>.991f? .25f : grain<.018f ? -.17f : 0;
                Put(layers,counts,1,i,j,size,Alpha(Tone(beachColor,1+mulch*1.6f+shells),sand));

                float puddle=(1-Smooth(-.65f,.43f,f.Marsh+(fine-.5f)*.38f))*land;
                float edge=1-Smooth(0.2f,2.7f,-f.Marsh);
                float ripple= N(new Vector2(wx*.68f+wy*.38f,wy*2.8f),.63f);
                Color marsh=Color.Lerp(MarshDark,MarshLight,Mathf.Clamp01(.12f+large*.44f+(ripple-.5f)*.24f));
                marsh=Color.Lerp(marsh,C(50,62,49),edge*.64f);
                float reedRim=(1-Smooth(.2f,1.65f,Mathf.Abs(f.Marsh-.43f)))*.65f*land;
                Color mud=Color.Lerp(C(43,47,34),C(72,75,57),medium);
                if(puddle>.025f) Put(layers,counts,2,i,j,size,Alpha(Tone(marsh,1+mulch*.95f),puddle));
                else Put(layers,counts,2,i,j,size,Alpha(Tone(mud,1+mulch*1.5f),reedRim));

                float rimNoise=(fine-.5f)*.64f+(medium-.5f)*.78f;
                float worn=(1-Smooth(-.82f,.82f,f.Path+rimNoise))*land*(1-sand*.62f);
                Color pathColor=Color.Lerp(C(73,70,59),C(115,102,84),mottling);
                pathColor=Color.Lerp(pathColor,C(83,82,67),wet*.46f);
                pathColor=Tone(pathColor,1+mulch*1.8f+(grain>.982f?.18f:0));
                Put(layers,counts,3,i,j,size,Alpha(pathColor,worn*.97f));

                if(y+Chunk>=Bottom+5 && wy<35 && wx>Left+3 && f.Shore<1.5f)
                {
                    float waveBands=N(new Vector2(wx+wy*.68f,wy*2.35f),.54f);
                    Color ocean=Color.Lerp(C(19,41,47),C(42,65,66),.26f*large+.26f*waveBands+.30f*(1-Smooth(0,15,-f.Shore)));
                    ocean=Tone(ocean,1+(waveBands-.5f)*.18f+mulch*.56f);
                    float oldShelf=Smooth(8,30,wx)*(1-Smooth(2,18,wy))*(1-Smooth(5,17,Mathf.Min(Mathf.Abs(wx-88),Mathf.Abs(wy+90))));
                    float grade=Smooth(-.1f,.45f,-f.Shore)*(.75f+.07f*Smooth(3,15,-f.Shore)+.096f*oldShelf);
                    float foamT= f.Shore+.84f+(N(p,1.46f)-.5f)*.38f;
                    float foam=(1-Smooth(.05f,.44f,Mathf.Abs(foamT)))*Smooth(.23f,.66f,ripple)*.64f;
                    float wash=(1-Smooth(.11f,.37f,Mathf.Abs(foamT+1.25f+medium*.6f)))*Smooth(.41f,.73f,fine)*.41f;
                    ocean=Color.Lerp(ocean,C(148,161,148),foam+wash);
                    float coverEdge=Smooth(-.72f,-.19f,f.Shore)*(1-Smooth(.43f,1.43f,f.Shore));
                    Color wetEdge=Color.Lerp(Tone(beachColor,1+mulch),groundColor,Smooth(-1,3,f.Beach));
                    Color surface=Color.Lerp(ocean,wetEdge,coverEdge);
                    Put(layers,counts,4,i,j,size,Alpha(surface,Mathf.Max(coverEdge,grade+(1-grade)*(foam+wash))));
                }

                if(wx>-8 && wx<29 && wy>-22 && wy<12)
                {
                    var cell=pond.WorldToCell(p);
                    bool water=pond.HasTile(cell);
                    float inside=(1-Smooth(-.7f,.48f,f.Pond+(fine-.5f)*.65f));
                    Color blue=Color.Lerp(C(22,43,45),C(48,66,62),.2f+.22f*medium+.20f*ripple);
                    float opacity=water? .89f : .98f;
                    float cover=water? Mathf.Lerp(.98f,opacity,inside) : inside*.96f;
                    Color rim=Color.Lerp(groundColor,C(37,48,41),.52f);
                    Put(layers,counts,5,i,j,size,Alpha(Color.Lerp(rim,blue,inside),cover));
                }
            }
            var groups=new[]{groundArt,beachArt,marshArt,trailArt,seaArt,pondArt};
            for(int k=0;k<groups.Length;k++)
                if(counts[k]>0) groups[k].Add(new Painting($"X{x}_Y{y}",new Vector2(x+Chunk/2f,y+Chunk/2f),layers[k]));
        }
        AddPaintings("Forest Soil and Wet Ground",groundArt,root,-1);
        AddPaintings("Sand and Dune Transition",beachArt,root,1);
        AddPaintings("Marsh Pools and Banks",marshArt,root,3);
        AddPaintings("Dirt Trails",trailArt,root,4);
        AddPaintings("Sea Surface Grade and Wash",seaArt,waterRoot,3);
        AddPaintings("Woodland Pond Banks",pondArt,root,4);
    }

    private static void Put(Color32[][] layers,int[] counts,int layer,int x,int y,int size,Color color)
    {
        Color32 pixel=color;
        layers[layer][y*size+x]=pixel;
        if(pixel.a>0 && x>=Padding && x<size-Padding && y>=Padding && y<size-Padding) counts[layer]++;
    }

    private static Color Tone(Color c,float value) => new Color(c.r*value,c.g*value,c.b*value,c.a);

    private void AddPaintings(string name,List<Painting> paintings,Transform parent,int order)
    {
        Transform group=Group(parent,name);
        for(int start=0;start<paintings.Count;start+=64)
        {
            var batch=paintings.Skip(start).Take(64).ToArray();
            var sprites=ImportAtlas(name+" "+(start/64+1),batch,Pixels,Padding,Ppu);
            foreach(var painting in batch)
            {
                var go=new GameObject(painting.Name,typeof(SpriteRenderer));
                go.transform.SetParent(group,false);
                go.transform.position=new Vector3(painting.Center.x,painting.Center.y,0);
                var renderer=go.GetComponent<SpriteRenderer>();
                renderer.sprite=sprites[painting.Name];
                renderer.sharedMaterial=unlit;
                renderer.sortingOrder=order;
            }
        }
    }

    private static Dictionary<string,Sprite> ImportAtlas(string name,Painting[] images,int size,int padding,int ppu)
    {
        int stride=size+padding*2, columns=Mathf.Min(8,images.Length);
        int rows=Mathf.CeilToInt(images.Length/(float)columns);
        var texture=new Texture2D(columns*stride,rows*stride,TextureFormat.RGBA32,false);
        var rects=new SpriteRect[images.Length];
        for(int i=0;i<images.Length;i++)
        {
            int x=i%columns*stride,y=i/columns*stride;
            texture.SetPixels32(x,y,stride,stride,images[i].Pixels);
            rects[i]=new SpriteRect {name=images[i].Name,rect=new Rect(x+padding,y+padding,size,size),
                pivot=new Vector2(.5f,.5f),alignment=SpriteAlignment.Center,spriteID=GUID.Generate()};
        }
        texture.Apply();
        string path=ArtPath+"/"+name+".png";
        File.WriteAllBytes(path,texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;
        importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit=ppu;
        var settings=new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType=SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
        importer.filterMode=FilterMode.Bilinear;
        importer.mipmapEnabled=false;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency=true;
        importer.npotScale=TextureImporterNPOTScale.None;
        var providers=new SpriteDataProviderFactories();
        providers.Init();
        var provider=providers.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var previous=provider.GetSpriteRects().ToDictionary(rect=>rect.name,rect=>rect.spriteID);
        foreach(var rect in rects) if(previous.TryGetValue(rect.name,out var id)) rect.spriteID=id;
        provider.SetSpriteRects(rects);
        var ids=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        ids.SetNameFileIdPairs(rects.Select(rect=>new SpriteNameFileIdPair(rect.name,rect.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name);
        if(sprites.Count!=images.Length) throw new InvalidOperationException("Incomplete landscape atlas: "+path);
        return sprites;
    }
}



