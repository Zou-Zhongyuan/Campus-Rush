using UnityEngine;

public partial class Dispatch
{
    static readonly string[] CreditRows={
        "credits.member.1",
        "credits.member.2",
        "credits.member.3",
        "credits.member.4",
        "credits.member.5"
    };

    void CreditsScreen()
    {
        MenuBackground();
        GUI.Box(new Rect(88,64,944,680),GUIContent.none);
        SectionBanner(new Rect(91,67,938,74),T("Credits & Licences"));
        GUI.Label(new Rect(121,151,880,35),T("SWE305 · Xiamen University Malaysia · 2026"),sectionLabel);
        DeskHeader(new Rect(121,200,878,33),T("Campus Rush · Team contributions"));
        for(int i=0;i<CreditRows.Length;i++)
            GUI.Label(new Rect(129,237+i*32,860,30),T(CreditRows[i]),orderTitle);
        DeskHeader(new Rect(121,411,878,33),T("Art, audio and licences"));
        GUI.Label(new Rect(129,454,856,40),"Campus Rush  ·  Tools/generate_shift_audio.py  ·  CC0 1.0");
        if(GUI.Button(new Rect(129,505,856,40),"Kenney  ·  Tiny City  ·  CC0 1.0")) Application.OpenURL(KenneyUrl);
        if(GUI.Button(new Rect(129,555,856,40),"XMUM  ·  Campus guide")) Application.OpenURL(CampusUrl);
        if(GUI.Button(new Rect(121,677,206,42),T("Back to title"))) screen=View.Title;
    }
    const string KenneyUrl="https://kenney.nl/assets/tiny-city";
    const string CampusUrl="https://www.xmu.edu.my/campus-life/accommodation-services";
}
