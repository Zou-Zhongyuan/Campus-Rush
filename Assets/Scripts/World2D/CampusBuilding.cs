using UnityEngine;

[RequireComponent(typeof(SpriteRenderer),typeof(BoxCollider2D))]
public sealed class CampusBuilding : MonoBehaviour
{
    public int siteIndex;
    public string artKey;
    public Vector3 baseScale;
    [Range(0,1)] public float roofAnchorFraction;
    SpriteRenderer facade;

    public Rect Footprint
    {
        get
        {
            if(!facade) facade=GetComponent<SpriteRenderer>();
            Bounds bounds=facade.bounds;
            return new Rect(bounds.min,bounds.size);
        }
    }

    public void Pulse(float scale)
    {
        float stretch=(scale-1)*.55f;
        transform.localScale=Vector3.Scale(baseScale,new Vector3(1-stretch*.36f,1+stretch,1));
    }
}
