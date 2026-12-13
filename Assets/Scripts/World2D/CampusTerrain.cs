using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class CampusTerrain : MonoBehaviour
{
    public Tilemap ground, roads, buildings, decor, atmosphere;
    public Sprite[] city;
    public int sector;
    public bool diorama;
    readonly Dictionary<string,Tile> tiles=new Dictionary<string,Tile>();
    readonly List<Vector3Int> ripples=new List<Vector3Int>();
    readonly List<Vector3Int> lamps=new List<Vector3Int>();
    readonly HashSet<Vector3Int> lanes=new HashSet<Vector3Int>();
    readonly Dictionary<int,List<Vector3Int>> facades=new Dictionary<int,List<Vector3Int>>();
    int wave;
    static Vector3Int Cell(int x,int y) => new Vector3Int(x,y,0);
    static readonly Vector3Int Up=Vector3Int.up, Right=Vector3Int.right;

    Tile Art(string name,Sprite sprite=null)
    {
        if(tiles.TryGetValue(name,out var tile)) return tile;
        tile=ScriptableObject.CreateInstance<Tile>();
        tile.sprite=sprite ? sprite : Resources.Load<Sprite>("UiArt/"+name);
        tile.colliderType=Tile.ColliderType.Grid;
        tile.flags=TileFlags.None;
        tiles.Add(name,tile);
        return tile;
    }
    Tile City(int i) => Art(city[i].name,city[i]);

    void Awake()
    {
        var sim=new DispatchSimulation();
        sim.Setup(sector);
        CampusGridMapper.Apply(sim);
        Paint(sim);
    }

    internal void Paint(DispatchSimulation sim)
    {
        var random=new System.Random(305+sector);
        var area=new BoundsInt(-54,-32,0,108,64,1);
        var baseTiles=new TileBase[area.size.x*area.size.y];
        int index=0;
        foreach(var p in area.allPositionsWithin)
        {
            int x=p.x, y=p.y;
            // Furong Lake has stepped banks and smaller ponds beyond the dispatch district.
            int shore=sector==2 ? 0 : -6;
            int depth=sector==2 ? 5 : 4;
            float d=Mathf.Pow((x+6f)/(sector==2?20:16),2)+Mathf.Pow((y-shore+depth*.5f)/(depth*.63f),2);
            if(d<1)
            {
                baseTiles[index++]=Art("lake0");
                if(random.Next(3)!=0) ripples.Add(p);
            }
            else if(d<1.44f && y>=shore-depth*.5f) baseTiles[index++]=Art("bank");
            else baseTiles[index++]=Art(random.Next(11)==0 ? "lawn2" :
                Mathf.PerlinNoise((x+57)*.16f,(y+52)*.16f)>.51f ? "lawn1":"lawn0");
        }
        ground.SetTilesBlock(area,baseTiles);
        foreach(var path in sim.campusRoutes.Values)
        for(int i=1;i<path.Length;i++)
        {
            var a=Vector3Int.RoundToInt(path[i-1]);
            var b=Vector3Int.RoundToInt(path[i]);
            var step=Vector3Int.RoundToInt(((Vector3)(b-a)).normalized);
            for(var p=a;;p+=step)
            {
                lanes.Add(p);
                if(p==b) break;
            }
        }
        // Promenades and service roads continue past the playable blocks.
        int boulevard=sector==2?-17:-12;
        for(int x=-54;x<54;x++)
        {
            lanes.Add(Cell(x,boulevard));
            lanes.Add(Cell(x,sector==2?16:11));
        }
        for(int y=-32;y<32;y++)
        foreach(int side in new[]{-1,1}) lanes.Add(Cell(side*(sector==2?30:20),y));
        foreach(var p in lanes)
        {
            bool horizontal=lanes.Contains(p+Right)||lanes.Contains(p-Right);
            bool vertical=lanes.Contains(p+Up)||lanes.Contains(p-Up);
            if(horizontal)
            {
                bool crossing=lanes.Contains(p+Right*2+Up)||lanes.Contains(p-Right*2+Up);
                roads.SetTile(p,City(crossing?76:75));
                roads.SetTile(p+Up,City(crossing?64:63));
            }
            if(vertical)
            {
                bool crossing=lanes.Contains(p+Up*2+Right)||lanes.Contains(p-Up*2+Right);
                roads.SetTile(p,City(crossing?73:61));
                roads.SetTile(p+Right,City(crossing?74:62));
            }
        }
        foreach(var p in lanes)
        {
            if((lanes.Contains(p+Right)||lanes.Contains(p-Right)) && (lanes.Contains(p+Up)||lanes.Contains(p-Up)))
                foreach(var delta in new[]{Vector3Int.zero,Right,Up,Up+Right}) roads.SetTile(p+delta,City(77));
        }
        if(sector==2)
            for(int y=-8;y<=1;y++)
            {
                roads.SetTile(Cell(-10,y),Art("bridge"));
                roads.SetTile(Cell(-9,y),Art("bridge"));
            }
        if(sector==1) decor.SetTile(Cell(-2,5),City(84));
        for(int i=0;i<sim.names.Length;i++)
        {
            if(sim.names[i]=="Junction") continue;
            var p=Vector3Int.RoundToInt(sim.positions[i]);
            bool food=System.Array.IndexOf(sim.canteens,i)>=0;
            Block(p,i,sim.names[i].EndsWith("Hostel"),food);
            roads.SetTile(p,Art("pad"));
        }
        if(sector<2)
        {
            foreach(int x in new[]{-16,-8,0,8,16}) Block(Cell(x,11),-1,x%16==0,false);
            if(sector==0)
            {
                Block(Cell(-12,3),-1,false,false);
                Block(Cell(12,3),-1,true,false);
            }
        }
        foreach(var p in area.allPositionsWithin)
        {
            if(!Free(p) || !Free(p+Up)) continue;
            bool avenue=roads.HasTile(p-Vector3Int.up)||roads.HasTile(p+Up*2);
            if(avenue && (p.x+72)%6==0) Lamp(p);
            else if(random.Next(avenue?4:8)==0)
            {
                int kind=random.Next(3)==0?79:80;
                decor.SetTile(p,City(kind));
                decor.SetTile(p+Up,City(kind-12));
            }
            else if(random.Next(16)==0) decor.SetTile(p,City(random.Next(70,72)));
            else if(avenue && Free(p+Right) && Free(p+Right*2) && random.Next(4)==0)
                for(int n=0;n<3;n++) decor.SetTile(p+Right*n,City(81+n));
        }
        Light(area);
    }

    bool Free(Vector3Int p) => !roads.HasTile(p) && !buildings.HasTile(p) && !decor.HasTile(p)
        && ground.GetTile(p)!=Art("lake0") && ground.GetTile(p)!=Art("bank");

    void Block(Vector3Int p,int node,bool dorm,bool food)
    {
        var cells=new List<Vector3Int>();
        if(node>=0) facades.Add(node,cells);
        int[] roof={0,1,1,1,2};
        int[] wall={36,37,40,38,41};
        for(int x=0;x<5;x++)
        {
            for(int row=0;row<5;row++)
            {
                var cell=p+Cell(x-2,6-row);
                int tile=row<3 ? roof[x]+12*row : wall[x]+12*(row-3);
                buildings.SetTile(cell,City(tile+(dorm?6:0)));
                cells.Add(cell);
            }
            if(!roads.HasTile(p+Cell(x-2,1))) roads.SetTile(p+Cell(x-2,1),City(88));
        }
        if(food)
        {
            for(int x=0;x<2;x++)
            {
                decor.SetTile(p+Cell(x-1,2),City(103+x));
                decor.SetTile(p+Cell(x-1,3),City(91+x));
            }
        }
        Lamp(p+Cell(2,1));
    }

    void Lamp(Vector3Int p)
    {
        decor.SetTile(p,City(98));
        decor.SetTile(p+Up,City(86));
        lamps.Add(p+Up);
    }

    void Light(BoundsInt area)
    {
        var sky=new TileBase[area.size.x*area.size.y];
        System.Array.Fill(sky,Art("wash"));
        atmosphere.SetTilesBlock(area,sky);
        bool evening=sector==2 && !diorama;
        atmosphere.color=evening ? new Color32(52,32,109,88) :
            sector==0 ? new Color32(255,191,88,34) : new Color32(255,250,190,12);
        if(!evening) return;
        foreach(var lamp in lamps)
        {
            var halo=new GameObject("Lantern").AddComponent<SpriteRenderer>();
            halo.transform.SetParent(atmosphere.transform,false);
            halo.transform.position=lamp;
            halo.transform.localScale=Vector3.one*4.5f;
            halo.sprite=Art("glow").sprite;
            halo.sortingOrder=9;
        }
    }

    internal void Pulse(int node,float scale)
    {
        if(!facades.TryGetValue(node,out var cells)) return;
        Vector3 foot=cells[4]+new Vector3(2,-.5f);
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
        var tile=Art("lake"+frame);
        foreach(var p in ripples) ground.SetTile(p,tile);
    }

    void OnDestroy()
    {
        foreach(var tile in tiles.Values)
            if(Application.isPlaying) Destroy(tile); else DestroyImmediate(tile);
    }
}
