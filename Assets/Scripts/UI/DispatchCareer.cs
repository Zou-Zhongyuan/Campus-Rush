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
        demoMode=confirmReset=false;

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
            VerifyDispatchChoices();
        }
        finally { ResetCareer(); }
    }

    void VerifyDispatchChoices()
    {
        void Check(bool passed,string reason)
        {
            if(!passed) throw new System.InvalidOperationException("Dispatch regression: "+reason);
        }
        StartShift();
        var orders=simulation.orders;
        Check(GuideStep==1,"expected D5 prompt");
        ToggleOrder(orders[2]);
        Check(GuideStep==2 && !simulation.firstDispatchDone && Current.art=="swift","D5 preview");
        ToggleOrder(orders[2]);
        Check(GuideStep==1 && simulation.selected.Count==0,"deselect D5");
        ToggleOrder(orders[2]);
        Send();
        Check(GuideStep==3 && !PlayerPrefs.HasKey(TutorialKey),"guide closed on first dispatch");
        ChooseRider(1);
        ToggleOrder(orders[0]);
        ToggleOrder(orders[1]);
        Check(GuideStep==4 && CanSend && Current.art=="cargo","D1 pair");
        Send();
        Check(!manualRiderChoice && GuideStep==-1 && PlayerPrefs.HasKey(TutorialKey) &&
            orders[0].batchMate==orders[1] && Current.Load==2,"Lulu batch or guide completion");
        RestartGuide();
        Check(GuideStep==0 && !simulation.running,"replay");
        SkipGuide();
        Check(GuideStep==-1 && simulation.running && PlayerPrefs.HasKey(TutorialKey),"skip");
        RestartGuide();
        StartShift();
        orders=simulation.orders;
        ChooseRider(0);
        ToggleOrder(orders[0]);
        ToggleOrder(orders[1]);
        ToggleOrder(orders[2]);
        Check(Current.art=="cargo" && simulation.selected.Count==2 && !simulation.firstDispatchDone,"capacity fallback");
        ChooseRider(0);
        Check(!CanSend && simulation.selected.Count==2,"compare rider without clearing");
        ClearSelection();
        Check(!manualRiderChoice && !CanSend,"clear");
        ChooseRider(1);
        ToggleOrder(orders[0]);
        Send();
        ToggleOrder(orders[1]);
        ToggleOrder(orders[2]);
        Check(simulation.selected.Count==1 && Current.art=="swift","only one available slot");
        Send();
        Check(GuideStep==3,"split pair ended guide too soon");
        simulation.Advance(20);
        ToggleOrder(orders[2]);
        Send();
        Check(GuideStep==-1 && orders[2].state==1,"split first wave completion");
        guideEnabled=true;
        Setup(0,true);
        Check(GuideStep==-1,"challenge prompt");
        for(int index=1;index<=2;index++)
        {
            Setup(2);
            StartShift();
            simulation.Advance(12);
            ChooseRider(index);
            for(int i=0;i<2;i++)
            {
                ToggleOrder(simulation.orders[i]);
                Check(manualRiderChoice && simulation.riderIndex==index && simulation.selected.Count==i+1 &&
                    !simulation.firstDispatchDone,"manual rider replaced or sent early");
            }
            Send();
            Check(Current.Load==2 && simulation.selected.Count==0 && !manualRiderChoice &&
                simulation.orders.Take(2).All(o=>o.courier==Current.name),"manual batch confirmation");
        }
        Debug.Log("Verified manual Lulu and Feidudu pairs, capacity fallback, four guide steps, skip, replay and split wave.");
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
        if(!Application.isPlaying || captureActive) return;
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

}
