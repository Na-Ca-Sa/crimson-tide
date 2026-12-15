using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

internal sealed partial class CrimsonTideLandscape
{
    private int BuildWallComposite(Transform parent,Tilemap fences,Tilemap houses)
    {
        var go=parent.gameObject;
        var body=go.GetComponent<Rigidbody2D>();
        if(!body)body=UnityEditor.Undo.AddComponent<Rigidbody2D>(go);
        body.bodyType=RigidbodyType2D.Static;
        var composite=go.GetComponent<CompositeCollider2D>();
        if(!composite)composite=UnityEditor.Undo.AddComponent<CompositeCollider2D>(go);
        composite.geometryType=CompositeCollider2D.GeometryType.Polygons;
        composite.generationType=CompositeCollider2D.GenerationType.Manual;
        composite.vertexDistance=.014f;
        var points=new List<Vector2>();
        var spans=new List<WallSpan>();
        var junctions=new List<Vector2[]>();
        foreach(var map in new[]{fences,houses})
        foreach(var cell in map.cellBounds.allPositionsWithin)
        {
            var sprite=map.GetSprite(cell);
            if(!sprite||map.GetColliderType(cell)==Tile.ColliderType.None||
                map==houses&&UnityEditor.AssetDatabase.GetAssetPath(sprite)!=WallAtlas)continue;
            Vector3 center=map.GetCellCenterWorld(cell);
            Matrix4x4 transform=map.GetTransformMatrix(cell);
            int.TryParse(sprite.name.Substring(sprite.name.LastIndexOf('_')+1),out int id);
            for(int p=0;p<sprite.GetPhysicsShapeCount();p++)
            {
                sprite.GetPhysicsShape(p,points);
                var shape=map==houses&&p==0?SquareWallJunction(id,points):points.ToArray();
                var world=shape.Select(v=>(Vector2)(center+map.transform.TransformVector(transform.MultiplyPoint3x4(v)))).ToArray();
                bool straight=map==houses&&(id<=2||id>=5&&id<=7) || map==fences&&(id==6||id==23||id==27);
                if(straight)
                {
                    Vector2 min=new Vector2(world.Min(v=>v.x),world.Min(v=>v.y));
                    Vector2 max=new Vector2(world.Max(v=>v.x),world.Max(v=>v.y));
                    Vector2 extent=max-min;bool horizontal=extent.x>extent.y;
                    spans.Add(new WallSpan {Horizontal=horizontal, Start=horizontal?min.x:min.y, End=horizontal?max.x:max.y,
                        Center=horizontal?(min.y+max.y)*.5f:(min.x+max.x)*.5f, Depth=horizontal?extent.y:extent.x});
                }
                else
                {
                    var outline=ReduceLoop(world,.013f);
                    if(outline.Length>=3)junctions.Add(outline);
                }
            }
        }

        var joined=new List<WallSpan>();
        foreach(var span in spans.OrderBy(s=>s.Start))
        {
            var match=joined.FirstOrDefault(s=>s.Horizontal==span.Horizontal&&Mathf.Abs(s.Center-span.Center)<.024f&&
                Mathf.Abs(s.Depth-span.Depth)<.067f&&span.Start<=s.End+.018f);
            if(match==null){joined.Add(span);continue;}
            match.End=Mathf.Max(match.End,span.End);
            match.Depth=Mathf.Max(match.Depth,span.Depth);
        }
        foreach(var line in joined)
        {
            var source=UnityEditor.Undo.AddComponent<BoxCollider2D>(go);
            float along=(line.Start+line.End)*.5f;
            source.offset=line.Horizontal?new Vector2(along,line.Center):new Vector2(line.Center,along);
            source.size=line.Horizontal?new Vector2(line.End-line.Start,line.Depth):new Vector2(line.Depth,line.End-line.Start);
            source.compositeOperation=Collider2D.CompositeOperation.Merge;
        }
        // Separate source colliders preserve the additive union where corners overlap.
        // Multiple paths in one source collider would introduce parity holes.
        foreach(var outline in junctions)
        {
            var source=UnityEditor.Undo.AddComponent<PolygonCollider2D>(go);
            source.pathCount=1;
            source.SetPath(0,outline);
            source.compositeOperation=Collider2D.CompositeOperation.Merge;
        }
        composite.GenerateGeometry();
        if(composite.pathCount==0)throw new InvalidOperationException("No wall geometry was generated.");
        Debug.Log($"Wall composite: {joined.Count} merged boxes, {junctions.Count} junction or opening shapes; result {composite.pathCount} paths and {composite.pointCount} vertices.");
        return joined.Count+junctions.Count;
    }

    private sealed class WallSpan
    {
        public bool Horizontal;
        public float Start,End,Center,Depth;
    }
    private static Vector2[] SquareWallJunction(int id,List<Vector2> original)
    {
        if(id!=10&&id!=11&&id!=12&&id!=13&&id!=15&&id!=16&&id!=17&&id!=18)return original.ToArray();
        float l=original.Min(p=>p.x),r=original.Max(p=>p.x),b=original.Min(p=>p.y),t=original.Max(p=>p.y),k=.184f;
        Vector2[] P(params float[] coords)
        {
            var result=new Vector2[coords.Length/2];
            for(int n=0;n<result.Length;n++)result[n]=new Vector2(coords[n*2],coords[n*2+1]);
            return result;
        }
        switch(id)
        {
            case 10:return P(l,b,k,b,k,-k,r,-k,r,t,l,t);
            case 11:return P(l,-k,-k,-k,-k,b,r,b,r,t,l,t);
            case 12:return P(l,b,r,b,r,k,k,k,k,t,l,t);
            case 13:return P(l,b,r,b,r,t,-k,t,-k,k,l,k);
            case 15:return P(l,-k,-k,-k,-k,b,k,b,k,-k,r,-k,r,t,l,t);
            case 16:return P(l,b,r,b,r,k,k,k,k,t,-k,t,-k,k,l,k);
            case 17:return P(l,b,k,b,k,-k,r,-k,r,k,k,k,k,t,l,t);
            default:return P(l,-k,-k,-k,-k,b,r,b,r,t,-k,t,-k,k,l,k);
        }
    }

    private List<Vector2[]> TraceSea(HashSet<Vector3Int> wet)
    {
        // Four samples per grid unit. Occupied tiles are the outer limit; the sand
        // grade's actual inland edge trims the part of the water tiles under the sand.
        const int scale=4;
        var seaBounds=sea.cellBounds;
        Vector3 worldMin=sea.CellToWorld(seaBounds.min);
        Vector3 worldMax=sea.CellToWorld(new Vector3Int(seaBounds.xMax,seaBounds.yMax,0));
        int minX=Mathf.FloorToInt(worldMin.x*scale),minY=Mathf.FloorToInt(worldMin.y*scale);
        int width=Mathf.CeilToInt(worldMax.x*scale)-minX,height=Mathf.CeilToInt(worldMax.y*scale)-minY;
        var mask=new bool[width,height];
        for(int y=0;y<height;y++)
        for(int x=0;x<width;x++)
        {
            Vector2 point=new Vector2((minX+x+.5f)/scale,(minY+y+.5f)/scale);
            if(!wet.Contains(sea.WorldToCell(point)))continue;
            mask[x,y]=Sample(point.x,point.y).Shore<=-.10f;
        }
        bool Occupied(int x,int y)=>x>=0&&y>=0&&x<width&&y<height&&mask[x,y];
        var boundary=new Dictionary<Vector2Int,List<Vector2Int>>();
        void Edge(int x,int y,int u,int v)
        {
            var key=new Vector2Int(x,y);
            if(!boundary.TryGetValue(key,out var exits)){exits=new List<Vector2Int>();boundary.Add(key,exits);}
            exits.Add(new Vector2Int(u,v));
        }
        for(int y=0;y<height;y++)
        for(int x=0;x<width;x++)
        {
            if(!mask[x,y])continue;
            if(!Occupied(x,y-1))Edge(x,y,x+1,y);
            if(!Occupied(x+1,y))Edge(x+1,y,x+1,y+1);
            if(!Occupied(x,y+1))Edge(x+1,y+1,x,y+1);
            if(!Occupied(x-1,y))Edge(x,y+1,x,y);
        }
        var contours=new List<Vector2[]>();
        while(boundary.Count>0)
        {
            Vector2Int start=boundary.First().Key,current=start,previous=Vector2Int.zero;
            var points=new List<Vector2>();
            do
            {
                points.Add(new Vector2((minX+current.x)/(float)scale,(minY+current.y)/(float)scale));
                if(!boundary.TryGetValue(current,out var nexts))throw new InvalidOperationException("Open coastline.");
                Vector2Int next=nexts.OrderByDescending(p=>Turn(previous,p-current)).First();
                nexts.Remove(next);
                if(nexts.Count==0)boundary.Remove(current);
                previous=next-current;
                current=next;
            }while(current!=start);
            if(points.Count<=4)continue;
            var outline=ReduceLoop(points.ToArray(),.22f);
            if(outline.Length>=3 && Mathf.Abs(Area(outline))>.85f)contours.Add(outline);
        }
        return contours.OrderByDescending(c=>Mathf.Abs(Area(c))).ToList();
    }

    private static int Turn(Vector2Int a,Vector2Int b)=>a.x*b.y-a.y*b.x;

    private static float Area(Vector2[] outline)
    {
        float sum=0;
        for(int i=0;i<outline.Length;i++)
        {
            var a=outline[i];var b=outline[(i+1)%outline.Length];
            sum+=a.x*b.y-a.y*b.x;
        }
        return sum*.5f;
    }

    private static Vector2[] ReduceLoop(Vector2[] source,float tolerance)
    {
        if(source.Length<=4)return source;
        int far=0;float distance=0;
        for(int i=1;i<source.Length;i++)
        {
            float gap=(source[i]-source[0]).sqrMagnitude;
            if(gap>distance){far=i;distance=gap;}
        }
        if(far==0)return source;
        var result=new List<Vector2>();
        var loop=source.Concat(new[]{source[0]}).ToArray();
        ReduceLine(loop,0,far,tolerance*tolerance,result);
        ReduceLine(loop,far,loop.Length-1,tolerance*tolerance,result);
        return result.Count<3?source:result.ToArray();
    }

    private static void ReduceLine(Vector2[] line,int first,int last,float limit,List<Vector2> result)
    {
        Vector2 start=line[first],dir=line[last]-start;
        float best=limit;int middle=-1;
        for(int i=first+1;i<last;i++)
        {
            float t=Mathf.Clamp01(Vector2.Dot(line[i]-start,dir)/Mathf.Max(dir.sqrMagnitude,.00001f));
            float error=(line[i]-start-dir*t).sqrMagnitude;
            if(error>best){best=error;middle=i;}
        }
        if(middle<0){result.Add(start);return;}
        ReduceLine(line,first,middle,limit,result);
        ReduceLine(line,middle,last,limit,result);
    }
}

