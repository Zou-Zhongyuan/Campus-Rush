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
    public ParticleSystem burstPrefab;
    ParticleSystem particles;
    readonly List<LineRenderer> rings = new List<LineRenderer>();
    int usedRings;
    Texture2D dash, dots;
    Material flow, dotted;
    MaterialPropertyBlock uv;
    bool framed;
    Camera camera2D;

    public CampusTerrain terrain;
    public RuntimeAnimatorController pedestrian;
    public static Vector3 Position(Vector2 point) => point;
    public Vector2 Project(Vector2 logical) => ProjectWorld(logical);
    Vector2 ProjectWorld(Vector3 position)
    {
        var pixel=camera2D.WorldToScreenPoint(position);
        float scale=Mathf.Min(Screen.width/1120f,Screen.height/810f);
        return new Vector2(560+(pixel.x-Screen.width*.5f)/scale,405+(Screen.height*.5f-pixel.y)/scale);
    }

    public void BeginFrame(int level,bool overview,bool instant)
    {
        if(!camera2D) camera2D=GetComponent<Camera>();
        var target=new Vector3(0,1,-10);
        float height=level==2 ? 20 : 14;
        float width=level==2 ? 29 : 19;
        if(terrain && terrain.diorama) { height=13; width=16; target.x=-8; target.y=0; }
        float blend=!framed || instant ? 1 : 1-Mathf.Exp(-8*Time.unscaledDeltaTime);
        transform.position=Vector3.Lerp(transform.position,target,blend);
        float size=Mathf.Max(height,width/camera2D.aspect)*(overview?1.24f:1);
        camera2D.orthographicSize=Mathf.Lerp(camera2D.orthographicSize,size,blend);
        framed=true;
        usedLines=usedUnits=usedRings=0;
        if(terrain) terrain.Animate(Time.time,instant);
        if(instant && particles && particles.particleCount>0) particles.Clear();
    }

    public void ShowRider(int index,string art,Vector2 point,bool left,float stride,bool dashActive=false,bool reduced=false)
    {
        if(index==units.Count)
        {
            var unit=Instantiate(riderPrefab,ridersRoot);
            unit.sprite=terrain.city[art=="swift"?121:art=="cargo"?124:122];
            unit.name=art;
            if(art!="swift")
            {
                var tail=new GameObject("Front").AddComponent<SpriteRenderer>();
                tail.transform.SetParent(unit.transform,false);
                tail.transform.localPosition=Vector3.right;
                tail.sortingOrder=unit.sortingOrder;
                tail.sprite=terrain.city[art=="cargo"?125:123];
            }
            units.Add(unit);
        }
        var renderer=units[index];
        usedUnits++;
        renderer.gameObject.SetActive(true);
        renderer.transform.position=point+Vector2.up*.42f+(art=="swift"?0f:left?.5f:-.5f)*Vector2.right;
        var animator=renderer.GetComponent<Animator>();
        animator.enabled=!reduced;
        if(!reduced)
        {
            animator.SetFloat("Speed",Mathf.Abs(stride)>0?1:0);
            animator.SetBool("Dashing",dashActive);
        }
        else renderer.transform.localScale=Vector3.one;
        renderer.flipX=left;
        if(renderer.transform.childCount>0)
        {
            var front=renderer.transform.GetChild(0);
            front.localPosition=left ? Vector3.left : Vector3.right;
            front.GetComponent<SpriteRenderer>().flipX=left;
        }
    }

    public Rect RiderHitbox(int index)
    {
        if(index>=usedUnits) return Rect.zero;
        var bounds=units[index].bounds;
        var lower=ProjectWorld(bounds.min);
        var upper=ProjectWorld(bounds.max);
        return Rect.MinMaxRect(lower.x,upper.y,upper.x,lower.y);
    }

    public void Segment(Vector2 start, Vector2 end, Color color, float width, int order, float? phase=null)
    {
        Polyline(new[] {start,end},color,width,order,phase);
    }

    static Material Pattern(bool arrow,out Texture2D texture)
    {
        int height=arrow ? 16 : 8;
        texture=new Texture2D(32,height,TextureFormat.RGBA32,false);
        texture.wrapModeU=TextureWrapMode.Repeat;
        texture.wrapModeV=TextureWrapMode.Clamp;
        for(int y=0;y<height;y++)
        for(int x=0;x<32;x++)
        {
            float edge=Mathf.Abs(y+.5f-height*.5f);
            float tip=x+edge*1.25f;
            float alpha=arrow ? Mathf.Clamp01(Mathf.Min(tip-9,27-tip)) :
                Mathf.Clamp01(3.9f-new Vector2((x-15.5f)*.46f,edge).magnitude);
            texture.SetPixel(x,y,new Color(1,1,1,alpha));
        }
        texture.Apply(false,true);
        return new Material(Resources.Load<Shader>("RouteFlow")) {mainTexture=texture};
    }

    public void Polyline(IReadOnlyList<Vector2> points, Color color, float width, int order,
        float? phase=null, float lateralOffset=0f, bool chevron=true)
    {
        if(points.Count<2) return;
        if(usedLines==lines.Count) lines.Add(Instantiate(routePrefab,routesRoot));
        var line=lines[usedLines++];
        line.enabled=true;
        line.numCornerVertices=line.numCapVertices=4;
        line.textureMode=LineTextureMode.Tile;
        line.positionCount=points.Count;
        float length=0;
        Vector3 previous=Vector3.zero;
        for(int i=0;i<points.Count;i++)
        {
            Vector2 incoming=i==0 ? Vector2.zero : (points[i]-points[i-1]).normalized;
            Vector2 outgoing=i+1==points.Count ? incoming : (points[i+1]-points[i]).normalized;
            Vector2 tangent=(incoming+outgoing).normalized;
            if(tangent==Vector2.zero) tangent=outgoing;
            float miter=1f/Mathf.Max(1f/1.6f,Vector2.Dot(tangent,outgoing));
            var position=Position(points[i]+new Vector2(-tangent.y,tangent.x)*lateralOffset*miter/28);
            line.SetPosition(i,position);
            if(i>0) length+=Vector3.Distance(position,previous);
            previous=position;
        }
        if(phase.HasValue)
        {
            if(!flow) flow=Pattern(true,out dash);
            if(!dotted) dotted=Pattern(false,out dots);
            if(uv==null) uv=new MaterialPropertyBlock();
            line.sharedMaterial=chevron ? flow : dotted;
            uv.SetVector("_MainTex_ST",new Vector4(Mathf.Max(1,length*.8f),1,phase.Value,0));
            uv.SetFloat("_InvLength",1f/Mathf.Max(.0001f,length));
            line.SetPropertyBlock(uv);
        }
        else
        {
            line.sharedMaterial=routePrefab.sharedMaterial;
            line.SetPropertyBlock(null);
        }
        line.startColor = line.endColor = color;
        line.startWidth = line.endWidth = width / 22;
        line.sortingOrder = order;
    }

    public void Ring(Vector2 center,float fraction,bool urgent)
    {
        Arc(center,1,new Color32(84,58,48,180),3);
        Color color=urgent ? new Color32(223,77,51,255) : new Color32(235,172,45,255);
        Arc(center,Mathf.Max(.035f,fraction),color,4);
    }

    void Arc(Vector2 center,float fraction,Color color,int order)
    {
        if(usedRings==rings.Count) rings.Add(Instantiate(routePrefab,routesRoot));
        var ring=rings[usedRings++];
        ring.enabled=true;
        ring.startWidth=ring.endWidth=.13f;
        ring.sortingOrder=order;
        ring.startColor=ring.endColor=color;
        float sweep=fraction*2*Mathf.PI;
        int count=Mathf.CeilToInt(sweep*8)+1;
        ring.positionCount=count;
        for(int i=0;i<count;i++)
        {
            float angle=sweep*i/(count-1);
            ring.SetPosition(i,Position(center+new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle))*.9f));
        }
    }

    void PrepareParticles()
    {
        if(!particles) particles=Instantiate(burstPrefab,routesRoot);
        if(!particles.isPlaying) particles.Play();
    }

    public void CrowdPulse(Vector2 point,Vector2 direction)
    {
        PrepareParticles();
        Vector3 velocity=new Vector3(direction.x,-direction.y,0)*.22f;
        for(int i=-1;i<=1;i++)
        {
            var walker=new ParticleSystem.EmitParams {
                position=Position(point+new Vector2(i*6,Mathf.Abs(i)*4)),
                velocity=velocity,startLifetime=.68f,startSize=.056f,
                startColor=new Color32(227,153,60,255)
            };
            particles.Emit(walker,1);
            walker.position+=Vector3.up*.042f;
            walker.startSize=.034f;
            walker.startColor=new Color32(255,208,152,255);
            particles.Emit(walker,1);
        }
    }

    public void Burst(Vector2 point,int count,Color color,float speed)
    {
        PrepareParticles();
        for(int i=0;i<count;i++)
        {
            float angle=Random.value*Mathf.PI*2;
            var velocity=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*Random.Range(.3f,1f)*speed;
            var emission=new ParticleSystem.EmitParams {
                position=Position(point),velocity=velocity,startColor=color,
                startLifetime=Random.Range(.35f,.65f),startSize=Random.Range(.12f,.25f),
                rotation=45
            };
            particles.Emit(emission,1);
        }
    }

    void OnDestroy()
    {
        if(Application.isPlaying)
        {
            if(dotted) Destroy(dotted);
            if(dots) Destroy(dots);
            if(flow) Destroy(flow);
            if(dash) Destroy(dash);
        }
        else
        {
            if(dotted) DestroyImmediate(dotted);
            if(dots) DestroyImmediate(dots);
            if(flow) DestroyImmediate(flow);
            if(dash) DestroyImmediate(dash);
        }
    }

    public void EndFrame()
    {
        for(int i=usedRings;i<rings.Count && rings[i].enabled;i++) rings[i].enabled=false;
        for(int i=usedUnits;i<units.Count;i++) units[i].gameObject.SetActive(false);
        for (int i = usedLines; i < lines.Count && lines[i].enabled; i++) lines[i].enabled = false;
    }
}
