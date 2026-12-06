using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class CampusWorld : MonoBehaviour
{
    public SpriteRenderer riderPrefab;
    public LineRenderer routePrefab;
    public Transform ridersRoot, routesRoot;
    readonly List<SpriteRenderer> units = new List<SpriteRenderer>();
    readonly List<LineRenderer> lines = new List<LineRenderer>();
    int usedLines, usedUnits;
    bool framed;
    Camera camera2D;

    // Logical coordinates are shared with the letterboxed 1120 x 810 dispatch desk.
    public static Vector3 Position(Vector2 point)
    {
        return new Vector3((point.x - 560) / 100, (405 - point.y) / 100, 0);
    }

    public Vector2 Project(Vector2 logical) => ProjectWorld(Position(logical));

    Vector2 ProjectWorld(Vector3 position)
    {
        Vector3 pixel=camera2D.WorldToScreenPoint(position);
        float scale=Mathf.Min(Screen.width/1120f,Screen.height/810f);
        return new Vector2(560+(pixel.x-Screen.width*.5f)/scale,
            405+(Screen.height*.5f-pixel.y)/scale);
    }

    public void BeginFrame(int level,bool overview,bool instant)
    {
        if(!camera2D) camera2D=GetComponent<Camera>();
        bool sector=level<2 && !overview;
        Vector2 center=sector ? (level==0 ? new Vector2(836,216) : new Vector2(332,625)) : new Vector2(560,405);
        Vector3 target=Position(center);
        target.z=-10;
        float blend=!framed || instant ? 1 : 1-Mathf.Exp(-8*Time.unscaledDeltaTime);
        transform.position=Vector3.Lerp(transform.position,target,blend);
        float size=Mathf.Max(4.05f,5.6f/camera2D.aspect)/(sector ? 1.85f : 1);
        camera2D.orthographicSize=Mathf.Lerp(camera2D.orthographicSize,size,blend);
        framed=true;
        usedLines=usedUnits=0;
    }

    public void ShowRider(int index, string art, Vector2 point, bool left, float stride)
    {
        if (index == units.Count)
        {
            var unit = Instantiate(riderPrefab,ridersRoot);
            unit.sprite = Resources.Load<Sprite>("CampusArt/" + art);
            unit.name = art;
            units.Add(unit);
        }
        var renderer = units[index];
        usedUnits++;
        renderer.enabled=true;
        renderer.flipX = left;
        renderer.transform.position = Position(point + Vector2.down * (16 + Mathf.Abs(stride) * 5));
        var size = renderer.sprite.bounds.size;
        float scale = .40f / Mathf.Max(size.x, size.y);
        renderer.transform.localScale = new Vector3(scale * (1 + stride * .05f), scale * (1 - stride * .05f), 1);
    }

    public Rect RiderHitbox(int index)
    {
        if(index>=usedUnits) return Rect.zero;
        var bounds=units[index].bounds;
        var lower=ProjectWorld(bounds.min);
        var upper=ProjectWorld(bounds.max);
        return Rect.MinMaxRect(lower.x,upper.y,upper.x,lower.y);
    }

    public void Segment(Vector2 start, Vector2 end, Color color, float width, int order)
    {
        if (usedLines == lines.Count) lines.Add(Instantiate(routePrefab,routesRoot));
        var line = lines[usedLines++];
        line.enabled = true;
        line.startColor = line.endColor = color;
        line.startWidth = line.endWidth = width / 100;
        line.sortingOrder = order;
        line.SetPosition(0, Position(start));
        line.SetPosition(1, Position(end));
    }

    public void EndFrame()
    {
        for(int i=usedUnits;i<units.Count;i++) units[i].enabled=false;
        for (int i = usedLines; i < lines.Count && lines[i].enabled; i++) lines[i].enabled = false;
    }
}
