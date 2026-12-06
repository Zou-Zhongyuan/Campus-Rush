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
    int usedLines;

    // Logical coordinates are shared with the letterboxed 1120 x 810 dispatch desk.
    public static Vector3 Position(Vector2 point)
    {
        return new Vector3((point.x - 560) / 100, (405 - point.y) / 100, 0);
    }

    public void BeginFrame()
    {
        var camera2D = GetComponent<Camera>();
        camera2D.orthographicSize = Mathf.Max(4.05f, 5.6f / camera2D.aspect);
        usedLines = 0;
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
        renderer.flipX = left;
        renderer.transform.position = Position(point + Vector2.down * (16 + Mathf.Abs(stride) * 5));
        var size = renderer.sprite.bounds.size;
        float scale = .40f / Mathf.Max(size.x, size.y);
        renderer.transform.localScale = new Vector3(scale * (1 + stride * .05f), scale * (1 - stride * .05f), 1);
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
        for (int i = usedLines; i < lines.Count && lines[i].enabled; i++) lines[i].enabled = false;
    }
}
