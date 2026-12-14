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
    int NodeCount => sector==2?Sites.Length:4;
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
        var area=new BoundsInt(-73,-41,0,146,82,1);
        var baseTiles=new TileBase[area.size.x*area.size.y];
        int index=0;
        var rim=kit["rim"];
        var paper=kit["margin"];
        foreach(var p in area.allPositionsWithin)
        {
            int dx=Mathf.Abs(p.x)-40,dy=Mathf.Abs(p.y)-25;
            if(dx>=0 || dy>=0)
            {
                baseTiles[index++]=dx>0 || dy>0?paper[p.x&1,p.y&1]:
                    rim[dx<0?1:p.x<0?0:2,dy<0?1:p.y<0?0:2];
                continue;
            }
            float patch=Mathf.PerlinNoise((p.x+57)*.18f,(p.y+52)*.18f);
            int roll=random.Next(30);
            baseTiles[index++]=Single(roll==0?"lawn3":roll<8?"lawn2":patch>.54f?"lawn1":"lawn0");
        }
        ground.SetTilesBlock(area,baseTiles);
        Stamp(ground,"woodland",-39,-21);
        Stamp(ground,"shore",LakeOrigin.x,LakeOrigin.y);
        var lake=kit["shore"];
        var water=Single("water");
        for(int y=0;y<lake.height;y++)
        for(int x=0;x<lake.width;x++)
            if(lake[x,y]==water && random.Next(4)==0)
                ground.SetTile(Cell(LakeOrigin.x+x,LakeOrigin.y+y),Single("lake0"));

        Stamp(roads,"streets",RoadOrigin.x,RoadOrigin.y);
        Stamp(roads,"sports",Sports.x,Sports.y);
        string suffix=Evening?"_lit":"";
        foreach(var site in Sites)
        {
            if(site.art==null) continue;
            Stamp(buildings,site.art+suffix,site.origin.x,site.origin.y);
        }
        for(int node=0;!diorama && node<NodeCount;node++)
        {
            var site=Sites[Master(sector,node)];
            if(site.art!=null) decor.SetTile(Cell(site.pad),Single("pad"));
        }
        Stamp(buildings,"cafe"+suffix,Cafe.x,Cafe.y);
        Stamp(buildings,"pavilion",Pavilion.x,Pavilion.y);
        Stamp(buildings,"gate",Gate.x,Gate.y);
        Stamp(decor,"duck",Duck.x,Duck.y);

        var woods=kit["woodland"];
        bool Forest(int x,int y) => x>=-39 && x< -39+woods.width && y>=-21 &&
            y< -21+woods.height && woods[x+39,y+21];
        bool Clear(int x,int y,int width=1)
        {
            for(int i=0;i<width;i++)
            for(int j=0;j<2;j++)
            {
                var p=Cell(x+i,y+j);
                if(Forest(p.x,p.y) || roads.HasTile(p) || buildings.HasTile(p) || decor.HasTile(p) ||
                    Bank(new Vector2(p.x,p.y))<1.1f) return false;
            }
            return true;
        }
        for(int y=-19;y<23;y+=3)
            foreach(int x in new[]{35,39})
                if(Clear(x,y)) Stamp(decor,"palm_royal",x,y);
        foreach(int x in new[]{-7,-1})
            foreach(int y in new[]{-19,-16})
                if(Clear(x,y)) Stamp(decor,"palm_royal",x,y);
        foreach(var site in Sites)
        {
            if(site.art==null) continue;
            foreach(int side in new[]{-1,1})
            {
                int x=site.pad.x+side*3,y=site.pad.y+1;
                if(Clear(x,y)) { Stamp(decor,"lamp",x,y); break; }
            }
        }
        for(int y=-21;y<=21;y++)
        for(int x=-38;x<=35;x++)
        {
            var p=Cell(x,y);
            if(!Clear(x,y)) continue;
            bool avenue=roads.HasTile(p-Vector3Int.up) || roads.HasTile(p+2*Vector3Int.up);
            if(avenue && (x+72)%7==0 && random.Next(3)==0) Stamp(decor,"lamp",x,y);
            else if(random.Next(6)==0)
            {
                if(Clear(x,y,2)) Stamp(decor,"raintree",x,y);
                else Stamp(decor,"shrub",x,y);
            }
        }
        for(int x=-38;x<=38;x++)
        for(int y=-21;y<=24;y++)
        {
            var p=Cell(x,y);
            if(!Forest(x,y) && !decor.HasTile(p) && !roads.HasTile(p) && !buildings.HasTile(p) &&
                Bank(new Vector2(x,y))>.75f && random.Next(6)==0)
                Stamp(decor,"shrub",x,y);
        }
        var sky=Evening?new BoundsInt(-40,-25,0,81,51,1):area;
        var wash=new TileBase[sky.size.x*sky.size.y];
        System.Array.Fill(wash,Single("wash"));
        atmosphere.SetTilesBlock(sky,wash);
        atmosphere.color=Evening ? new Color32(36,32,78,82) :
            !diorama && sector==0 ? new Color32(255,198,86,22) : new Color32(255,249,200,7);
        if(Evening) LightCampus(sky);
        Index();
    }

    void LightCampus(BoundsInt sky)
    {
        var lantern=kit["lamp"][0,1];
        var glow=Resources.Load<Sprite>("UiArt/glow");
        if(!lantern || !glow) throw new System.InvalidOperationException("Missing XMUM lantern art");
        void Halo(Vector2 point,float size)
        {
            var halo=new GameObject("Lantern").AddComponent<SpriteRenderer>();
            halo.transform.SetParent(atmosphere.transform,false);
            halo.transform.position=point;
            halo.transform.localScale=Vector3.one*size;
            halo.sprite=glow;
            halo.sortingOrder=9;
        }
        var rim=kit["dusk_rim"];
        foreach(var p in sky.allPositionsWithin)
        {
            int x=Mathf.Clamp(p.x,-39,39),y=Mathf.Clamp(p.y,-24,24);
            if(x!=p.x || y!=p.y) atmosphere.SetTile(p,rim[p.x-x+1,p.y-y+1]);
            if(decor.GetTile(p)==lantern) Halo(new Vector2(p.x,p.y),4.8f);
        }
        // Match the two rows of five-pixel lanterns on the bridge railing.
        for(int i=0;i<Bridge.Length;i+=4)
        {
            Halo(Bridge[i]+Vector2.up*1.5f,2.2f);
            Halo(Bridge[i]-Vector2.up*.125f,2.2f);
        }
        foreach(var site in Sites)
        {
            if(site.art==null) continue;
            Stamp(atmosphere,site.art+"_shade",site.origin.x,site.origin.y);
            if(site.art=="d6" || site.art=="a3" || site.art=="ly3")
            {
                float center=(kit[site.art].width-1)*.5f;
                Halo((Vector2)site.origin+new Vector2(center,site.art=="ly3"?1:.15f),4.5f);
            }
        }
        Stamp(atmosphere,"cafe_shade",Cafe.x,Cafe.y);
        Halo((Vector2)Cafe+new Vector2(4,1.5f),4);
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
        for(int node=0;node<NodeCount;node++)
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
        // Move dusk badges onto the roofs to expose the illuminated entrances.
        float height=site.art=="a3"?.18f:site.art=="ly3"?.27f:site.art=="d6"?.36f:.41f;
        if(Evening && (site.art=="a3" || site.art=="ly3" || site.art=="d6" || site.art=="b1")) height=.54f;
        return new Vector2(bounds.center.x,bounds.yMin+bounds.height*height)-site.pad;
    }

    internal void Pulse(int node,float scale)
    {
        if(!facades.TryGetValue(node,out var cells)) return;
        var bounds=Footprint(node);
        var foot=new Vector3(bounds.center.x,bounds.yMin);
        scale=1+(scale-1)*.55f;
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
