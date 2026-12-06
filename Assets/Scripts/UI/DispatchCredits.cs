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
        GUI.Label(new Rect(129,454,856,52),T("Campus maps, buildings and rider sprites are original prototype art. UI graphics, routes and particles are project work. Unity supplies built-in materials and fonts under its licence."));
        GUI.Label(new Rect(129,512,856,46),T("Morning Dorm Loop, Lunch Rush Loop and five M3 cues are original synthesized audio dedicated to CC0 1.0."));
        GUI.Label(new Rect(129,560,856,64),T("Grimy Luxury Boom Bap is a Suno-generated prototype track with unverified redistribution rights. The eight baseline sound effects have no separate recorded licence or individual creator credit."));
        GUI.Label(new Rect(129,627,856,30),T("Campus geography and building uses reference the XMUM accommodation guide."),orderDetails);
        if(GUI.Button(new Rect(121,677,206,42),T("Back to title"))) screen=View.Title;
    }
}
