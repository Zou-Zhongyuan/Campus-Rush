using static DispatchSimulation;
using UnityEngine;

public partial class Dispatch
{
    static readonly string[] FinaleArt={"swift","cargo","cruise"};

    int NextCampaignGoal()
    {
        int target=-1;
        float smallestGap=float.PositiveInfinity;
        for(int i=0;i<simulation.titles.Length;i++)
        {
            if(bestStars[i]>=3) continue;
            float gap=simulation.stars[i,bestStars[i]]-PlayerPrefs.GetFloat(CareerBestKey(i));
            if(gap<smallestGap) { smallestGap=gap; target=i; }
        }
        if(target>=0) return target;
        for(int i=0;i<simulation.titles.Length;i++)
            if(PlayerPrefs.GetInt(ContractKey(i))==0) return i;
        return -1;
    }

    void CampaignFinale()
    {
        MenuBackground();
        GUI.Box(new Rect(102,112,916,586),GUIContent.none);
        Paint(new Rect(103,113,914,7),Moss);
        SectionBanner(new Rect(105,118,910,78),T("Campus contract renewed"));
        GUI.Label(new Rect(140,201,820,45),T("From the first D6 pickup to the last dinner run, your crew kept the campus fed."),sectionLabel);
        for(int i=0;i<simulation.titles.Length;i++)
        {
            float x=140+i*286;
            GUI.Box(new Rect(x,273,268,175),GUIContent.none);
            Sprite(FinaleArt[i],new Rect(x+12,290,54,54));
            GUI.Label(new Rect(x+73,295,187,30),T(simulation.titles[i]),orderTitle);
            GUI.Label(new Rect(x+73,324,187,24),F($"Best RM{PlayerPrefs.GetFloat(CareerBestKey(i)):0.##}"),orderDetails);
            for(int j=0;j<3;j++) Star(new Rect(x+18+j*37,366,31,31),j<bestStars[i]);
            GUI.Label(new Rect(x+15,411,240,23),PlayerPrefs.GetInt(ContractKey(i))>0?
                T("Contract earned"):T("Contract open"),orderDetails);
        }
        int target=NextCampaignGoal();
        string goal=target<0?T("All nine stars and all three contracts earned."):
            bestStars[target]<3?F($"{simulation.titles[target]}   ·   RM{simulation.stars[target,bestStars[target]]-PlayerPrefs.GetFloat(CareerBestKey(target)):0.##} to the next star"):
            F($"{simulation.titles[target]}   ·   {ContractTitles[target]}");
        GUI.Label(new Rect(140,475,820,32),goal,sectionLabel);
        string detail=target<0?T("Two special dispatches are available on the challenge board."):
            bestStars[target]<3?T("This is your closest remaining star."):T(ContractDetails[target]);
        GUI.Label(new Rect(140,514,819,44),detail,orderDetails);
        if(GUI.Button(new Rect(140,600,340,51),target<0?T("Open special dispatches"):T("Replay ")+T(simulation.titles[target]),menuButton))
        {
            Play("click");
            if(target<0) screen=View.Challenges;
            else { Setup(target); screen=View.Game; }
        }
        if(GUI.Button(new Rect(502,600,218,51),T("Campaign logbook"))) screen=View.Logbook;
        if(GUI.Button(new Rect(740,600,238,51),T("Back to title"))) screen=View.Title;
    }
}
