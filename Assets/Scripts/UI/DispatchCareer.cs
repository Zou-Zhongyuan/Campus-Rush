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

    bool demoMode, demoRun, confirmReset;
    bool CanOpenShift(int shift) => demoMode || shift<=unlocked;

    void ResetCareer()
    {
        var catalog=new DispatchSimulation();
        for(int slot=0;slot<5;slot++)
        {
            bool special=slot>=3;
            int shift=special?slot-3:slot;
            catalog.Setup(shift,special);
            string key=special?ChallengeKey(shift):CareerBestKey(shift);
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(key+".clock");
            for(int i=0;i<catalog.orders.Length || PlayerPrefs.HasKey(key+".finish."+i);i++)
                PlayerPrefs.DeleteKey(key+".finish."+i);
            if(!special) PlayerPrefs.DeleteKey(ContractKey(shift));
        }
        foreach(string suffix in new[]{"revenue","revenueSeed","waves","waveSeed"})
            PlayerPrefs.DeleteKey(EndlessKey+suffix);
        PlayerPrefs.DeleteKey(TutorialKey);
        PlayerPrefs.Save();
        System.Array.Clear(bestStars,0,bestStars.Length);
        unlocked=0;
        guideEnabled=true;
        demoMode=confirmReset=watchingFirst=false;
        guidedReceiptUntil=0;
        if(paused) SetPaused(false);
        Setup(0);
        screen=View.Game;
    }

#if UNITY_EDITOR
    public void VerifyDemoAndReset()
    {
        careerPrefix="qa."+System.Guid.NewGuid().ToString("N")+".";
        try
        {
            PlayerPrefs.SetFloat(CareerBestKey(0),9);
            PlayerPrefs.SetFloat(CareerBestKey(0)+".clock",42);
            PlayerPrefs.SetFloat(CareerBestKey(0)+".finish.0",15);
            PlayerPrefs.SetInt(TutorialKey,1);
            PlayerPrefs.SetInt(ContractKey(1),1);
            PlayerPrefs.SetFloat(ChallengeKey(1)+".finish.3",23);
            PlayerPrefs.SetFloat(EndlessKey+"revenue",12);
            demoMode=true;
            Setup(2);
            if(!CanOpenShift(2)) throw new System.InvalidOperationException("Demo shift locked.");
            demoMode=false;
            simulation.baseRevenue=100;
            SettleRun();
            if(unlocked!=0 || bestStars[2]!=0 || PlayerPrefs.HasKey(CareerBestKey(2)))
                throw new System.InvalidOperationException("Demo settlement changed career.");
            demoMode=true;
            BeginEndless(305);
            simulation.baseRevenue=100;
            SettleRun();
            if(PlayerPrefs.GetFloat(EndlessKey+"revenue")!=12 || PlayerPrefs.GetFloat(CareerBestKey(0))!=9)
                throw new System.InvalidOperationException("Demo changed saved records.");
            ResetCareer();
            if(CanOpenShift(1) || GuideStep!=0 || PlayerPrefs.HasKey(TutorialKey) ||
                PlayerPrefs.HasKey(CareerBestKey(0)+".clock") || PlayerPrefs.HasKey(CareerBestKey(0)+".finish.0") ||
                PlayerPrefs.HasKey(CareerBestKey(0)) || PlayerPrefs.HasKey(EndlessKey+"revenue") ||
                PlayerPrefs.HasKey(ContractKey(1)) || PlayerPrefs.HasKey(ChallengeKey(1)+".finish.3"))
                throw new System.InvalidOperationException("Career reset failed.");
        }
        finally { ResetCareer(); }
    }
#endif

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
        SectionBanner(new Rect(68,121,984,87),T("Campaign logbook"));
        for(int i=0;i<simulation.titles.Length;i++)
        {
            float x=94+i*316;
            GUI.Box(new Rect(x,224,300,330),GUIContent.none);
            Paint(new Rect(x,224,300,6),RiderColors[i]);
            GUI.Label(new Rect(x+16,249,268,36),T(simulation.titles[i]),sectionLabel);
            for(int star=0;star<3;star++) Star(new Rect(x+14+star*33,296,29,29),star<bestStars[i]);
            float best=PlayerPrefs.GetFloat(CareerBestKey(i));
            GUI.Label(new Rect(x+16,340,268,30),F($"Personal best   RM{best:0.##}"),orderTitle);
            bool earned=PlayerPrefs.GetInt(ContractKey(i))!=0;
            GUI.Label(new Rect(x+16,385,268,28),(earned?T("Earned  ·  "):T("Contract  ·  "))+T(ContractTitles[i]),orderTitle);
            GUI.Label(new Rect(x+16,421,266,61),T(ContractDetails[i]),orderDetails);
            GUI.enabled=CanOpenShift(i);
            string action=CanOpenShift(i)?T("Open shift"):F($"Clear {simulation.titles[i-1]} first");
            if(GUI.Button(new Rect(x+15,496,270,40),action)) { Play("click"); Setup(i); screen=View.Game; }
            GUI.enabled=true;
        }
        if(bestStars.All(value=>value>0) && GUI.Button(new Rect(710,594,300,45),T("Campaign summary"))) screen=View.Finale;
        if(GUI.Button(new Rect(94,594,195,45),T("Back to title"))) { Play("click"); screen=View.Title; }
    }

    void CareerSummary()
    {
        GUI.Box(new Rect(717,580,294,83),GUIContent.none);
        GUI.Label(new Rect(739,589,248,27),T("Campaign record"),orderTitle);
        int seals=Enumerable.Range(0,simulation.titles.Length).Count(i=>PlayerPrefs.GetInt(ContractKey(i))>0);
        GUI.Label(new Rect(739,622,248,22),F($"{bestStars.Sum()} / 9 stars     ·     {seals} / 3 contracts"),orderDetails);
    }
}
