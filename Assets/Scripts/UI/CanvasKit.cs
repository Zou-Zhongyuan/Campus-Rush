using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class Dispatch
{
    static readonly Color Ink=new Color32(17,40,39,255), Glass=new Color32(21,45,42,238),
        Slate=new Color32(43,72,67,255), Cream=new Color32(255,248,231,255),
        Gold=new Color32(255,184,48,255), Mint=new Color32(76,228,169,255),
        Coral=new Color32(255,122,131,255), Fog=new Color32(192,216,205,255);
    static readonly Color[] RiderColors={Coral,Gold,new Color32(112,211,255,255)};
    static string L(string en,string zh) => Localization.Chinese?zh:en;
    readonly Dictionary<string,Sprite> icons=new Dictionary<string,Sprite>();
    readonly List<Action> bindings=new List<Action>();
    RectTransform canvasRoot,page;
    float W,H;
    string currentLayout;
    Vector2 UiPoint(Vector3 pixel) => new Vector2(pixel.x*W/Screen.width,H-pixel.y*H/Screen.height);
    Vector2 Map(Vector2 p) => UiPoint(world.GetComponent<Camera>().WorldToScreenPoint(p));
    void Refresh() => currentLayout=null;

    void InitialiseCanvas()
    {
        var canvas=new GameObject("Dispatch UI",typeof(RectTransform)).AddComponent<Canvas>();
        canvasRoot=(RectTransform)canvas.transform;
        canvasRoot.SetParent(transform,false);
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.additionalShaderChannels=AdditionalCanvasShaderChannels.TexCoord1;
        var scaler=canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,800);
        scaler.matchWidthOrHeight=.5f;
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        var events=new GameObject("Input").AddComponent<EventSystem>();
        events.transform.SetParent(transform,false);
        events.sendNavigationEvents=false;
        events.gameObject.AddComponent<StandaloneInputModule>();
    }

    // All UI positions are in logical pixels from the top left of the parent.
    static RectTransform Box(Transform parent,float x,float y,float w,float h,string name="Group")
    {
        var rect=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=new Vector2(0,1);
        rect.sizeDelta=new Vector2(w,h);
        Move(rect,x+w*.5f,y+h*.5f);
        return rect;
    }
    static void Move(RectTransform rect,float centerX,float centerY) =>
        rect.anchoredPosition=new Vector2(centerX,-centerY);

    Sprite Icon(string name)
    {
        if(!icons.TryGetValue(name,out var icon)) icons[name]=icon=Resources.Load<Sprite>("UiArt/"+name);
        return icon;
    }
    Image ImageAt(Transform parent,float x,float y,float w,float h,Color tint,string name="card")
    {
        var image=Box(parent,x,y,w,h,name).gameObject.AddComponent<Image>();
        image.raycastTarget=false;
        image.color=tint;
        if(name!="solid")
        {
            image.sprite=Icon(name);
            if(image.sprite.border!=Vector4.zero) image.type=Image.Type.Sliced;
        }
        return image;
    }
    RectTransform Panel(Transform parent,float x,float y,float w,float h,Color tint,string shape="card") =>
        ImageAt(parent,x,y,w,h,tint,shape).rectTransform;

    TextMeshProUGUI Label(Transform parent,float x,float y,float w,float h,string text,float size,
        Color tint,bool center=false,bool wrap=false)
    {
        var rect=Box(parent,x,y,w,h,"Label");
        rect.gameObject.SetActive(false);
        var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font=UiFontProvider.FontAsset;
        label.raycastTarget=false;
        label.color=tint;
        label.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
        label.enableWordWrapping=wrap;
        label.enableAutoSizing=true;
        label.fontSizeMax=label.fontSize=size;
        label.fontSizeMin=Mathf.Min(size,12);
        label.text=text;
        rect.gameObject.SetActive(true);
        return label;
    }

    Button Click(RectTransform rect,Action action)
    {
        var button=rect.gameObject.AddComponent<Button>();
        var graphic=rect.GetComponent<Image>();
        graphic.raycastTarget=true;
        button.targetGraphic=graphic;
        var colors=button.colors;
        colors.highlightedColor=new Color(1.15f,1.15f,1.15f);
        colors.pressedColor=new Color(.8f,.88f,.8f);
        colors.fadeDuration=.08f;
        button.colors=colors;
        button.onClick.AddListener(()=>{ Play("click",.45f); action(); });
        return button;
    }
    RectTransform ButtonAt(Transform parent,float x,float y,float w,float h,string text,Action action,
        bool primary=false,float size=18)
    {
        var rect=Panel(parent,x,y,w,h,primary?Gold:Slate);
        rect.name=text;
        Click(rect,action);
        Label(rect,8,0,w-16,h,text,size,primary?Ink:Cream,true);
        return rect;
    }
    RectTransform Modal(string title,float w,float h)
    {
        Panel(page,0,0,W,H,new Color(0.02f,.09f,.1f,.53f),"solid");
        var card=Panel(page,(W-w)/2,(H-h)/2,w,h,Glass);
        Label(card,32,19,w-64,54,title,34,Cream);
        Panel(card,32,82,w-64,2,Slate,"solid");
        return card;
    }
    Image Meter(Transform parent,float x,float y,float w,float h,Color color,string shape="pill")
        => Meter(parent,x,y,w,h,color,out _,shape);
    Image Meter(Transform parent,float x,float y,float w,float h,Color color,out Image track,string shape="pill")
    {
        track=ImageAt(parent,x,y,w,h,Slate,shape);
        var bar=ImageAt(parent,x,y,w,h,color,shape);
        bar.type=Image.Type.Filled;
        bar.fillMethod=shape=="ring"?Image.FillMethod.Radial360:Image.FillMethod.Horizontal;
        return bar;
    }
    void Bind(Action update) => bindings.Add(update);

    void RenderPage()
    {
        float scale=Mathf.Min(canvasRoot.rect.width/1280,canvasRoot.rect.height/800);
        if(scale<=0) return;
        W=canvasRoot.rect.width/scale;
        H=canvasRoot.rect.height/scale;
        string key=$"{screen}/{PresentedDraft}/{paused}/{simulation.running}/{simulation.finished}/{Localization.Chinese}/{Screen.width}/{Screen.height}";
        if(currentLayout!=key || !page || !Mathf.Approximately(page.localScale.x,scale))
        {
            currentLayout=key;
            bindings.Clear();
            if(page) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
            page=Box(canvasRoot,0,0,W,H,screen.ToString());
            page.pivot=new Vector2(0,1);
            page.anchoredPosition=Vector2.zero;
            page.localScale=Vector3.one*scale;
            switch(screen)
            {
                case View.Game: GamePage(); break;
                case View.Title: TitleScreen(); break;
                case View.Settings: SettingsMenu(); break;
                case View.HowTo: HowTo(); break;
                case View.Credits: CreditsScreen(); break;
                case View.Logbook: CampaignBook(false); break;
                case View.Challenges: CampaignBook(true); break;
                case View.Endless: EndlessMenu(); break;
            }
        }
        foreach(var update in bindings) update();
#if UNITY_WEBGL && !UNITY_EDITOR
        RenderTouchControls();
#endif
    }
}
