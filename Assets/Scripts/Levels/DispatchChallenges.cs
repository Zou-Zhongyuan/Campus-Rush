using static DispatchSimulation;
using UnityEngine;

public partial class Dispatch
{
    static readonly string[] ChallengeBriefs={
        "Families at D1 need two parcels together. Save your express rider for the longer hostel run, then split up the second wave.",
        "Two exam sittings release orders across A1, A2 and A3. The urgent block changes between waves. Compare both stop orders before sending."
    };
    readonly string[] challengeTitles=new string[2];
    readonly int[] challengeCounts=new int[2];
    string ChallengeKey(int index) => careerPrefix+"challenge."+index;

    void ChallengeBoard()
    {
        MenuBackground();
        GUI.Box(new Rect(130,166,860,464),GUIContent.none);
        SectionBanner(new Rect(133,169,854,76),T("Special dispatches"));
        for(int i=0;i<2;i++)
        {
            float x=159+i*412;
            GUI.Box(new Rect(x,258,390,254),GUIContent.none);
            Paint(new Rect(x,258,390,6),RiderColors[i]);
            GUI.Label(new Rect(x+17,279,350,32),T(challengeTitles[i]),sectionLabel);
            GUI.Label(new Rect(x+17,322,354,84),T(ChallengeBriefs[i]),orderDetails);
            GUI.Label(new Rect(x+17,410,354,25),F($"{challengeCounts[i]} orders    ·    Best RM{PlayerPrefs.GetFloat(ChallengeKey(i)):0.##}"),orderTitle);
            if(GUI.Button(new Rect(x+17,453,356,40),T("Open dispatch")))
            { Setup(i,true); screen=View.Game; Play("click"); }
        }
        if(GUI.Button(new Rect(160,549,190,45),T("Back to title"))) screen=View.Title;
    }
}
