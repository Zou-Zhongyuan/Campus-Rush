using UnityEngine;
using static CampusGridMapper;

public sealed class CampusTerrain : MonoBehaviour
{
    public Transform ground, roads, buildingRoot, decor, atmosphere;
    public CampusBuilding[] buildings; // Master site indices, with the Junction slot empty.
    public SpriteRenderer[] lakeRipples;
    public Sprite[] city;
    public int sector;
    public bool diorama;

    public Rect Footprint(int node)
    {
        int index=Master(sector,node);
        return buildings[index] ? buildings[index].Footprint : new Rect(Sites[index].pad,Vector2.zero);
    }

    public Vector2 RoofOffset(int node)
    {
        int index=Master(sector,node);
        var building=buildings[index];
        if(!building) return Vector2.zero;
        var rect=building.Footprint;
        return new Vector2(rect.center.x,rect.yMin+rect.height*building.roofAnchorFraction)-Sites[index].pad;
    }

    internal void Pulse(int node,float scale)
    {
        var building=buildings[Master(sector,node)];
        if(building) building.Pulse(scale);
    }

    internal void Animate(float time,bool reduced)
    {
        float wave=reduced ? 0 : .16f*Mathf.Sin(time*1.8f);
        for(int i=0;i<lakeRipples.Length;i++)
            lakeRipples[i].color=new Color(1,1,1,.18f+(i==0?wave:-wave));
    }
}
