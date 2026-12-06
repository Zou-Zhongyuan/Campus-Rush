using static DispatchSimulation;
using UnityEngine;

public partial class Dispatch
{
    static readonly Color Honey=new Color32(255,193,83,255);
    GUIStyle goldButton, inkPanel, lightDetails, lightHeading, cardFace;
    Texture2D posterShade, contactShadow;
    GUIStyle crewCaption, bannerTitle;

    void InitPosterStyles()
    {
        var teal=new Color32(26,70,66,255);
        inkPanel=new GUIStyle(campusSkin.box);
        inkPanel.normal.background=Panel(teal,new Color32(17,56,54,255));
        goldButton=new GUIStyle(menuButton);
        goldButton.normal.background=Panel(Honey,new Color32(167,112,43,255));
        menuButton.normal.background=inkPanel.normal.background;
        menuButton.normal.textColor=Cream;
        titleStyle.normal.textColor=Cream;
        subtitleStyle.normal.textColor=Honey;
        subtitleStyle.fontStyle=FontStyle.Bold;
        lightDetails=new GUIStyle(orderDetails){fontStyle=FontStyle.Bold};
        lightDetails.normal.textColor=Cream;
        lightHeading=new GUIStyle(sectionLabel);
        lightHeading.normal.textColor=Cream;
        bannerTitle=new GUIStyle(heading); bannerTitle.normal.textColor=Cream;
        cardFace=new GUIStyle(campusSkin.box);
        posterShade=new Texture2D(128,1,TextureFormat.RGBA32,false);
        posterShade.wrapMode=TextureWrapMode.Clamp;
        for(int i=0;i<128;i++)
        {
            float t=Mathf.SmoothStep(0,1,i/127f);
            posterShade.SetPixel(i,0,new Color(.025f,.11f,.12f,.67f*(1-t)));
        }
        posterShade.Apply();
        contactShadow=new Texture2D(64,32,TextureFormat.RGBA32,false);
        contactShadow.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<32;y++)
        for(int x=0;x<64;x++)
        {
            float dx=(x-31.5f)/32f,dy=(y-15.5f)/16f;
            float alpha=Mathf.Pow(Mathf.Max(0,1-dx*dx-dy*dy),2);
            contactShadow.SetPixel(x,y,new Color(.085f,.105f,.07f,.48f*alpha));
        }
        contactShadow.Apply();
        crewCaption=new GUIStyle(inkPanel){alignment=TextAnchor.MiddleCenter,fontSize=15,
            fontStyle=FontStyle.Bold,padding=new RectOffset(4,4,1,1)};
        crewCaption.normal.textColor=Cream;
    }

    void CardFace(Rect rect,Texture2D face)
    {
        cardFace.normal.background=face;
        cardFace.Draw(rect,GUIContent.none,false,false,false,false);
    }

    void DeskHeader(Rect rect,string text)
    {
        GUI.Box(rect,GUIContent.none,inkPanel);
        Paint(new Rect(rect.x+9,rect.y+8,3,rect.height-16),Honey);
        GUI.Label(new Rect(rect.x+19,rect.y+2,rect.width-26,rect.height-4),text,lightDetails);
    }

    void SectionBanner(Rect rect,string title)
    {
        GUI.Box(rect,GUIContent.none,inkPanel);
        var inner=new Rect(rect.x+5,rect.y+5,rect.width-10,rect.height-10);
        var art=Art("lakeside-poster");
        if(art!=null) GUI.DrawTextureWithTexCoords(inner,art,new Rect(.03f,.48f,.94f,
            inner.height/inner.width*art.width/art.height*.94f));
        Paint(inner,new Color(.035f,.15f,.15f,.71f));
        Paint(new Rect(inner.x+17,inner.center.y-14,4,28),Honey);
        GUI.Label(new Rect(inner.x+34,inner.center.y-19,inner.width-50,38),title,
            bannerTitle);
    }

    void CoverRider(string art,string name,float x,float ground,float size)
    {
        GUI.DrawTexture(new Rect(x-size*.39f,ground-10,size*.78f,18),contactShadow);
        Sprite(art,new Rect(x-size/2,ground-size,size,size));
        GUI.Box(new Rect(x-53,ground+3,106,27),name,crewCaption);
    }

    void DrawPoster(bool cover)
    {
        float scale=Mathf.Min(Screen.width/1120f,Screen.height/810f);
        var frame=new Rect((1120-Screen.width/scale)/2,(810-Screen.height/scale)/2,Screen.width/scale,Screen.height/scale);
        var art=Art("lakeside-poster");
        if(art!=null) GUI.DrawTexture(frame,art,ScaleMode.ScaleAndCrop);
        GUI.DrawTexture(frame,posterShade);
        if(!cover) Paint(frame,new Color(.035f,.12f,.12f,.58f));
    }
}
