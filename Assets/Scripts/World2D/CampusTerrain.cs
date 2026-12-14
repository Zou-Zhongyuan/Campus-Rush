using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CampusGridMapper;

public sealed class CampusTerrain : MonoBehaviour
{
    public Tilemap ground, roads, buildings, decor, atmosphere;
    public Sprite[] city;
    public CampusTileSet kit;
    public int sector;
    public bool diorama;
    readonly List<Vector3Int> ripples=new List<Vector3Int>();
    readonly Dictionary<int,List<Vector3Int>> facades=new Dictionary<int,List<Vector3Int>>();
    int wave;
    bool Evening => sector==2 && !diorama;
    static Vector3Int Cell(int x,int y) => new Vector3Int(x,y,0);
    static Vector3Int Cell(Vector2Int p) => Cell(p.x,p.y);
    Tile Single(string name) => kit[name][0,0];

    void Awake()
    {
        if(ground.GetUsedTilesCount()==0) Paint();
        else Index();
    }

    void Stamp(Tilemap layer,string key,int x,int y)
    {
        var art=kit[key];
        for(int j=0;j<art.height;j++)
        for(int i=0;i<art.width;i++)
            if(art[i,j]) layer.SetTile(Cell(x+i,y+j),art[i,j]);
    }

    public void Paint()
    {
        var random=new System.Random(305);
        var area=new BoundsInt(-54,-32,0,108,64,1);
        var baseTiles=new TileBase[area.size.x*area.size.y];
        int index=0;
        foreach(var p in area.allPositionsWithin)
        {
            float patch=Mathf.PerlinNoise((p.x+57)*.18f,(p.y+52)*.18f);
            int roll=random.Next(30);
            baseTiles[index++]=Single(roll==0?"lawn3":roll<8?"lawn2":patch>.54f?"lawn1":"lawn0");
        }
        ground.SetTilesBlock(area,baseTiles);
        Stamp(ground,"shore",LakeOrigin.x,LakeOrigin.y);
        var lake=kit["shore"];
        var water=lake[-15-LakeOrigin.x,-1-LakeOrigin.y];
        for(int y=0;y<lake.height;y++)
        for(int x=0;x<lake.width;x++)
            if(lake[x,y]==water && random.Next(4)==0)
                ground.SetTile(Cell(LakeOrigin.x+x,LakeOrigin.y+y),Single("lake0"));

        Stamp(roads,"streets",RoadOrigin.x,RoadOrigin.y);
        Stamp(roads,"sports",17,-18);
        string suffix=Evening?"_lit":"";
        foreach(var site in Sites)
        {
            if(site.art==null) continue;
            Stamp(buildings,site.art+suffix,site.origin.x,site.origin.y);
            roads.SetTile(Cell(site.pad),Single("pad"));
        }
        Stamp(buildings,"dome"+suffix,-18,0);
        Stamp(buildings,"pavilion",-25,-2);
        Stamp(buildings,"gate",29,-20);
        Stamp(decor,"duck",-3,-4);

        bool Clear(int x,int y,int width=1)
        {
            for(int i=0;i<width;i++)
            for(int j=0;j<2;j++)
            {
                var p=Cell(x+i,y+j);
                if(roads.HasTile(p) || buildings.HasTile(p) || decor.HasTile(p) ||
                    Bank(new Vector2(p.x,p.y))<1.1f) return false;
            }
            return true;
        }
        for(int y=-16;y<23;y+=3)
            foreach(int x in new[]{28,31,34})
                if(Clear(x,y)) Stamp(decor,"palm_royal",x,y);
        foreach(int x in new[]{-30,-22,-20,-14,-13,-7,3,9,10,16,24,27})
            foreach(int y in new[]{-17,-9,-4,1,8,14})
                if(Clear(x,y)) Stamp(decor,"palm_royal",x,y);
        for(int x=-28;x<=26;x+=3)
            if(Clear(x,-16)) Stamp(decor,"palm_royal",x,-16);
        foreach(var site in Sites)
        {
            if(site.art==null) continue;
            foreach(int side in new[]{-1,1})
            {
                int x=site.pad.x+side*3,y=site.pad.y+1;
                if(Clear(x,y)) { Stamp(decor,"lamp",x,y); break; }
            }
        }
        foreach(var p in area.allPositionsWithin)
        {
            int x=p.x,y=p.y;
            if(y==area.yMax-1 || !Clear(x,y)) continue;
            bool avenue=roads.HasTile(p-Vector3Int.up) || roads.HasTile(p+2*Vector3Int.up);
            if(avenue && (x+72)%7==0) Stamp(decor,"lamp",x,y);
            else if(random.Next(avenue?5:13)==0)
            {
                if(x<area.xMax-1 && random.Next(3)!=0 && Clear(x,y,2)) Stamp(decor,"raintree",x,y);
                else Stamp(decor,"palm_royal",x,y);
            }
        }
        System.Array.Fill(baseTiles,Single("wash"));
        atmosphere.SetTilesBlock(area,baseTiles);
        atmosphere.color=Evening ? new Color32(61,43,115,63) :
            !diorama && sector==0 ? new Color32(255,198,86,22) : new Color32(255,249,200,7);
        if(Evening)
        {
            var lantern=kit["lamp"][0,1];
            if(!lantern) throw new System.InvalidOperationException("Missing XMUM lamp tile");
            var glow=Resources.Load<Sprite>("UiArt/glow");
            foreach(var p in area.allPositionsWithin)
            {
                if(decor.GetTile(p)!=lantern) continue;
                var halo=new GameObject("Lantern").AddComponent<SpriteRenderer>();
                halo.transform.SetParent(atmosphere.transform,false);
                halo.transform.position=p;
                halo.transform.localScale=Vector3.one*3.8f;
                halo.sprite=glow;
                halo.sortingOrder=9;
            }
        }
        Index();
    }

    // Never mutate the serialized tilemaps here. Only active dispatch nodes
    // need pulse lists. A node number means different things in each shift.
    void Index()
    {
        ripples.Clear();
        facades.Clear();
        var lake=kit["shore"];
        var ripple=Single("lake0");
        for(int y=0;y<lake.height;y++)
        for(int x=0;x<lake.width;x++)
        {
            var p=Cell(LakeOrigin.x+x,LakeOrigin.y+y);
            if(ground.GetTile(p)==ripple) ripples.Add(p);
        }
        for(int node=0;node<(sector==2?Sites.Length:4);node++)
        {
            var site=Sites[Master(sector,node)];
            if(site.art==null) continue;
            var cells=facades[node]=new List<Vector3Int>();
            var art=kit[site.art];
            for(int y=0;y<art.height;y++)
            for(int x=0;x<art.width;x++)
            {
                var p=Cell(site.origin)+Cell(x,y);
                if(buildings.HasTile(p)) cells.Add(p);
            }
        }
    }

    public Rect Footprint(int node)
    {
        var site=Sites[Master(sector,node)];
        if(site.art==null) return new Rect(site.pad,Vector2.zero);
        var art=kit[site.art];
        return new Rect((Vector2)site.origin-Vector2.one*.5f,new Vector2(art.width,art.height));
    }

    public Vector2 RoofOffset(int node)
    {
        var site=Sites[Master(sector,node)];
        var bounds=Footprint(node);
        // Leave the clock and lantern crown visible above the badge.
        float height=site.art=="a3"?.42f:site.art=="d6"?.45f:.59f;
        return new Vector2(bounds.center.x,bounds.yMin+bounds.height*height)-site.pad;
    }

    internal void Pulse(int node,float scale)
    {
        if(!facades.TryGetValue(node,out var cells)) return;
        var bounds=Footprint(node);
        var foot=new Vector3(bounds.center.x,bounds.yMin);
        Vector3 stretch=new Vector3(1-(scale-1)*.36f,scale,1);
        foreach(var cell in cells)
        {
            Vector3 delta=cell-foot;
            buildings.SetTransformMatrix(cell,Matrix4x4.TRS(Vector3.Scale(delta,stretch)-delta,Quaternion.identity,stretch));
        }
    }

    internal void Animate(float time,bool reduced)
    {
        int frame=reduced?0:Mathf.FloorToInt(time/.45f)%2;
        if(frame==wave) return;
        wave=frame;
        var tile=Single("lake"+frame);
        foreach(var p in ripples) ground.SetTile(p,tile);
    }
}
