using static DispatchSimulation;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    static readonly string[] ContractTitles={"Dorm doubles","Lunch circuit","Across the lake"};
    static readonly string[] ContractDetails={
        "Send two orders to the same hostel in one dispatch. Deliver both on time.",
        "Send one rider to two different blocks in one dispatch. Deliver both on time.",
        "Deliver the LY3 order to the Conference Centre before its deadline. Watch the bridge forecast."
    };

    string careerPrefix="dispatch.";
    string CareerBestKey(int shift) => careerPrefix+"best."+shift;
    string ContractKey(int shift) => careerPrefix+"contract."+shift;

    void RestoreCareer()
    {
        for(int i=0;i<simulation.titles.Length;i++)
        {
            float best=PlayerPrefs.GetFloat(CareerBestKey(i));
            bestStars[i]=Enumerable.Range(0,3).Count(tier=>best>=simulation.stars[i,tier]);
            if(bestStars[i]>0) unlocked=Mathf.Max(unlocked,Mathf.Min(i+1,simulation.titles.Length-1));
        }
    }

    float[] previousFinish;

    string SplitKey => BestKey+".finish.";

    void LoadSplits()
    {
        previousFinish=new float[simulation.orders.Length];
        for(int i=0;i<simulation.orders.Length;i++)
            previousFinish[i]=PlayerPrefs.GetFloat(SplitKey+i,-1);

    }

    void SaveCareer()
    {
        if(!Application.isPlaying || reviewing) return;
        float best=PlayerPrefs.GetFloat(BestKey);
        if(simulation.baseRevenue>best || simulation.baseRevenue==best && simulation.clock<PlayerPrefs.GetFloat(BestKey+".clock",float.PositiveInfinity))
        {
            PlayerPrefs.SetFloat(BestKey,simulation.baseRevenue);
            PlayerPrefs.SetFloat(BestKey+".clock",simulation.clock);
            for(int i=0;i<simulation.orders.Length;i++)
                PlayerPrefs.SetFloat(SplitKey+i,simulation.orders[i].state==2?simulation.orders[i].deliveredAt:-1);
        }
        if(simulation.contractEarned && !simulation.challenge) PlayerPrefs.SetInt(ContractKey(simulation.level),1);
        PlayerPrefs.Save();
    }

    void CampaignBook()
    {
        MenuBackground();
        GUI.Box(new Rect(65,118,990,565),GUIContent.none);
        SectionBanner(new Rect(68,121,984,87),"Campaign logbook");
        for(int i=0;i<simulation.titles.Length;i++)
        {
            float x=94+i*316;
            GUI.Box(new Rect(x,224,300,330),GUIContent.none);
            Paint(new Rect(x,224,300,6),RiderColors[i]);
            GUI.Label(new Rect(x+16,249,268,36),simulation.titles[i],sectionLabel);
            for(int star=0;star<3;star++) Star(new Rect(x+14+star*33,296,29,29),star<bestStars[i]);
            float best=PlayerPrefs.GetFloat(CareerBestKey(i));
            GUI.Label(new Rect(x+16,340,268,30),$"Personal best   RM{best:0.##}",orderTitle);
            bool earned=PlayerPrefs.GetInt(ContractKey(i))!=0;
            GUI.Label(new Rect(x+16,385,268,28),(earned?"Earned  ·  ":"Contract  ·  ")+ContractTitles[i],orderTitle);
            GUI.Label(new Rect(x+16,421,266,61),ContractDetails[i],orderDetails);
            GUI.enabled=i<=unlocked;
            string action=i<=unlocked?"Open shift":"Clear "+simulation.titles[i-1]+" first";
            if(GUI.Button(new Rect(x+15,496,270,40),action)) { Play("click"); Setup(i); screen=View.Game; }
            GUI.enabled=true;
        }
        if(bestStars.All(value=>value>0) && GUI.Button(new Rect(710,594,300,45),"Campaign summary")) screen=View.Finale;
        if(GUI.Button(new Rect(94,594,195,45),"Back to title")) { Play("click"); screen=View.Title; }
    }

    void CareerSummary()
    {
        GUI.Box(new Rect(717,580,294,83),GUIContent.none);
        GUI.Label(new Rect(739,589,248,27),"Campaign record",orderTitle);
        int seals=Enumerable.Range(0,simulation.titles.Length).Count(i=>PlayerPrefs.GetInt(ContractKey(i))>0);
        GUI.Label(new Rect(739,622,248,22),$"{bestStars.Sum()} / 9 stars     ·     {seals} / 3 contracts",orderDetails);
    }
}
