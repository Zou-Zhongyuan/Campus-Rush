using UnityEngine;

public partial class Dispatch
{
    void CreditsScreen()
    {
        var p=Modal(T("Credits & Licences"),885,640);
        Label(p,32,100,820,40,T("SWE305 · Xiamen University Malaysia · 2026"),23,Mint);
        for(int i=0;i<5;i++)
            Label(p,32,154+i*35,820,34,T("credits.member."+(i+1)),19,Cream);
        Label(p,32,348,820,36,L("Modular campus art   /   Campus Rush team","模块化校园插画   /   Campus Rush 团队原创")+
            "   ·   Assets/Art/Campus/",18,Fog);
        Label(p,32,388,820,36,L("4 tracks and 20 cues   /   Tools/generate_shift_audio.py   /   CC0 1.0","4 首配乐与 20 个音效   /   Tools/generate_shift_audio.py   /   CC0 1.0"),18,Fog);
        Label(p,32,421,820,32,L("Original courier art   /   Campus Rush team   ·   Drawn without AI","奶娃、噜噜、肥嘟嘟   /   Campus Rush 团队原创非 AI 角色美术"),17,Fog);
        ButtonAt(p,32,470,323,55,"Kenney   /   Tiny City",()=>Application.OpenURL("https://kenney.nl/assets/tiny-city"));
        ButtonAt(p,367,470,170,55,"CC0 1.0",()=>Application.OpenURL("https://creativecommons.org/publicdomain/zero/1.0/"));
        ButtonAt(p,549,470,304,55,L("XMUM campus guide","厦大校园指南"),()=>Application.OpenURL("https://www.xmu.edu.my/campus-life/accommodation-services"));
        ButtonAt(p,32,550,234,52,T("Back to title"),Home,true);
    }
}
