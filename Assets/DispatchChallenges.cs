using UnityEngine;

public partial class Dispatch
{
    bool challenge;
    static readonly string[] ChallengeNames={"Hostel move-in","Exam lunch"};
    static readonly string[] ChallengeBriefs={
        "Families at D1 need two parcels together. Save your express rider for the longer hostel run, then split up the second wave.",
        "Two exam sittings release orders across A1, A2 and A3. The urgent block changes between waves. Compare both stop orders before sending."
    };
    string ShiftName => challenge?ChallengeNames[level]:titles[level];
    string ChallengeKey(int index) => careerPrefix+"challenge."+index;
    int StarTarget(int tier) => challenge?(tier==0?30:tier==1?37:44):stars[level,tier];

    Order[] ChallengeManifest(int index)
    {
        if(index==0) return new[]{
            new Order(0,3,0,16,9),new Order(0,2,0,16,6),new Order(0,2,0,16,6),
            new Order(0,3,44,62,9),new Order(0,2,44,60,7),new Order(0,3,44,81,7)
        };
        return new[]{
            new Order(0,3,0,21,10),new Order(0,1,0,28,6),new Order(0,2,0,16,6),
            new Order(0,3,48,69,10),new Order(0,2,48,70,6),new Order(0,1,48,61,6)
        };
    }

    void ChallengeBoard()
    {
        MenuBackground();
        GUI.Box(new Rect(130,166,860,464),GUIContent.none);
        SectionBanner(new Rect(133,169,854,76),"Special dispatches");
        for(int i=0;i<2;i++)
        {
            float x=159+i*412;
            GUI.Box(new Rect(x,258,390,254),GUIContent.none);
            Paint(new Rect(x,258,390,6),RiderColors[i]);
            GUI.Label(new Rect(x+17,279,350,32),ChallengeNames[i],sectionLabel);
            GUI.Label(new Rect(x+17,322,354,84),ChallengeBriefs[i],orderDetails);
            GUI.Label(new Rect(x+17,410,354,25),$"6 orders    ·    Best RM{PlayerPrefs.GetFloat(ChallengeKey(i)):0.##}",orderTitle);
            if(GUI.Button(new Rect(x+17,453,356,40),"Open dispatch"))
            { Setup(i,true); screen=View.Game; Play("click"); }
        }
        if(GUI.Button(new Rect(160,549,190,45),"Back to title")) screen=View.Title;
    }
}
