using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class Dispatch
{
    void TitleScreen()
    {
        var card=Panel(page,64,(H-692)/2,440,692,Glass);
        var stripe=Panel(card,36,32,167,32,Mint,"pill");
        Label(stripe,0,0,167,32,"XMUM   /   ARCADE",15,Ink,true);
        for(int i=0;i<3;i++) Panel(card,335+i*23,32,13,32,i==0?Mint:i==1?Gold:Coral,"solid")
            .localRotation=Quaternion.Euler(0,0,-18);
        Label(card,30,70,380,92,"CAMPUS",85,Cream);
        Label(card,28,135,365,118,"RUSH",113,Gold);
        ImageAt(card,291,157,76,76,Mint,"bolt");
        Label(card,36,255,368,36,L("One swipe. A campus full of orders.","一划派单，送遍校园。"),20,Fog);
        var menu=Box(card,36,313,368,273);
        var layout=menu.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlHeight=layout.childControlWidth=false;
        layout.childForceExpandHeight=layout.childForceExpandWidth=false;
        layout.spacing=11;
        ButtonAt(menu,0,0,368,66,L("Start campaign","开始战役"),()=>screen=View.Logbook,true,24);
        ButtonAt(menu,0,0,368,56,T("Endless Rush"),()=>screen=View.Endless,false,21);
        ButtonAt(menu,0,0,368,56,T("Special dispatches"),()=>screen=View.Challenges,false,21);
        var row=Box(menu,0,0,368,54);
        ButtonAt(row,0,0,179,54,L("How to play","玩法指南"),OpenHelp);
        ButtonAt(row,189,0,179,54,T("Settings"),OpenSettings);
#if UNITY_STANDALONE || UNITY_EDITOR
        ButtonAt(card,36,600,179,50,T("Credits & Licences"),()=>screen=View.Credits);
        ButtonAt(card,225,600,179,50,T("Quit"),()=>{
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        });
#else
        ButtonAt(card,36,600,368,50,T("Credits & Licences"),()=>screen=View.Credits);
#endif
        var tag=Panel(page,W-306,H-74,274,46,Glass,"pill");
        ImageAt(tag,16,12,22,22,Mint,"coin");
        Label(tag,50,0,209,46,L("LIVE    /    FURONG LAKE","实时校园   /   芙蓉湖"),16,Cream);
    }

    void CampaignBook(bool special)
    {
        int n=special?2:3;
        float w=n*332+42;
        var panel=Modal(special?T("Special dispatches"):T("Campaign logbook"),w,506);
        for(int i=0;i<n;i++)
        {
            int shift=i;
            var card=Panel(panel,30+i*332,108,314,282,Slate);
            string key=special?ChallengeKey(i):CareerBestKey(i);
            bool earned=PlayerPrefs.GetInt(ContractKey(i))==1;
            bool open=special || CanOpenShift(i);
            Label(card,19,12,275,38,T(special?challengeTitles[i]:simulation.titles[i]),25,Cream);
            if(!special) Stars(card,17,58,bestStars[i],false);
            else Label(card,19,56,276,32,challengeCounts[i]+L(" orders"," 单"),18,Gold);
            Label(card,19,98,275,32,L("Best","最高")+"   RM "+PlayerPrefs.GetFloat(key).ToString("0.##"),19,Mint);
            Label(card,19,136,275,72,special?T(ChallengeBriefs[i]):
                (earned?L("Earned  /  ","已达成   /   "):"")+T(ContractDetails[i]),16,Cream,false,true);
            ButtonAt(card,16,222,282,44,open?L("Open shift","进入班次"):L("Earn a star in the previous shift","上一班次获得一星"),
                ()=>{ Setup(shift,special); screen=View.Game; },open).GetComponent<Button>().interactable=open;
        }
        ButtonAt(panel,30,422,213,50,T("Back to title"),Home);
        if(!special)
        {
            int seals=Enumerable.Range(0,3).Count(i=>PlayerPrefs.GetInt(ContractKey(i))!=0);
            Label(panel,278,422,700,50,(demoMode?"DEMO   /   ":"")+F($"{bestStars.Sum()} / 9 stars     ·     {seals} / 3 contracts"),20,Gold);
        }
    }

    void EndlessMenu()
    {
        var panel=Modal(T("Endless Rush"),640,414);
        Label(panel,32,95,576,67,T("Dispatch across campus. Each wave gets busier. Three late or missed orders end the run."),20,Cream,false,true);
        Label(panel,32,178,125,50,T("Seed"),20,Mint);
        var field=Panel(panel,167,178,440,50,Slate);
        field.GetComponent<Image>().raycastTarget=true;
        var seedLabel=Label(field,14,0,410,50,seedText,22,Cream);
        var input=field.gameObject.AddComponent<TMP_InputField>();
        input.textViewport=field;
        input.textComponent=seedLabel;
        input.targetGraphic=field.GetComponent<Image>();
        input.contentType=TMP_InputField.ContentType.IntegerNumber;
        input.characterLimit=11;
        input.text=seedText;
        input.onValueChanged.AddListener(s=>seedText=s);
        if(PlayerPrefs.HasKey(EndlessKey+"revenue"))
            Label(panel,32,242,576,68,F($"Best RM{PlayerPrefs.GetFloat(EndlessKey+"revenue"):0.##} · seed {PlayerPrefs.GetInt(EndlessKey+"revenueSeed")}\nMost waves survived {PlayerPrefs.GetInt(EndlessKey+"waves")} · seed {PlayerPrefs.GetInt(EndlessKey+"waveSeed")}"),17,Fog,false,true);
        ButtonAt(panel,32,330,242,52,T("Back to title"),Home);
        var start=ButtonAt(panel,288,330,320,52,T("Start seeded run"),()=>BeginEndless(int.Parse(seedText)),true).GetComponent<Button>();
        Bind(()=>start.interactable=int.TryParse(seedText,out _));
    }

    void OpenHelp() { CancelStroke(); helpReturn=screen; screen=View.HowTo; }
    void OpenSettings() { confirmReset=false; settingsReturn=screen; screen=View.Settings; }
    void CloseSettings() { PlayerPrefs.Save(); screen=settingsReturn; }
    void Home() { paused=false; screen=View.Title; }
    void Restart()
    {
        if(simulation.endless!=null) BeginEndless(simulation.endless.Seed);
        else { Setup(simulation.level,simulation.challenge); StartShift(); }
    }

    void PauseMenu()
    {
        var panel=Modal(L("Shift paused","已暂停"),460,448);
        ButtonAt(panel,32,105,396,58,L("Resume    /    Esc","继续    /    Esc"),()=>SetPaused(false),true);
        ButtonAt(panel,32,175,396,50,T("Settings"),OpenSettings);
        ButtonAt(panel,32,237,396,50,L("How to play","玩法指南"),OpenHelp);
        ButtonAt(panel,32,299,396,50,T("Restart shift"),Restart);
        ButtonAt(panel,32,361,396,50,T("Back to title"),Home);
    }

    void HowTo()
    {
        var p=Modal(L("Dispatch guide","调度指南"),870,610);
        void Row(int i,string title,string body)
        {
            Label(p,32,99+i*80,199,60,title,21,Gold);
            Label(p,241,94+i*80,595,70,body,19,Cream,false,true);
        }
        Row(0,L("01   Route","01   规划"),L("Click a food bubble to send the best rider. Drag from a rider through bubbles and visit buildings in delivery order.","点击餐品气泡自动派单。也可从骑手划过气泡，再依次划过目的地，松开发车。"));
        Row(1,L("02   Dispatch","02   派单"),L("1–9, 0, - and = select orders 1–12. Tab cycles riders, R swaps stops, Q finds a pickup and Space sends.","1–9、0、-、= 选第 1 至 12 单。Tab 选骑手，R 换顺序，Q 定位餐厅，空格发车。噜噜可拼两单。"));
        Row(2,L("03   Dash","03   冲刺"),L("Click a moving rider or press Shift to clear traffic. Coffee refills Dash. F slows time, M changes the view.","点击移动的骑手或按 Shift 冲散人群。咖啡刷新冲刺。F 减速，M 切换视角。"));
        Row(3,L("04   Fever","04   狂热"),L("Five on-time drops grant ten seconds of Fever. Tips double. Late orders pay half and break your streak.","连续准时五单触发十秒狂热，小费翻倍。超时订单报酬减半，连击中断。"));
        Row(4,L("05   Stars","05   星级"),L("Base fees earn stars. Pick a perk with Z, X or C after each of the first two stars or an Endless wave.","基础收入决定星级。在第一星、第二星或无尽模式每波结束时按 Z、X、C 选择强化。"));
        ButtonAt(p,32,525,220,52,L("Back","返回"),()=>screen=helpReturn,true);
    }

    void MixSlider(RectTransform panel,float y,string title,string key,float value,Action<float> change)
    {
        Label(panel,32,y,140,48,T(title),20,Cream);
        var track=Panel(panel,175,y+5,340,38,Slate,"pill");
        track.GetComponent<Image>().raycastTarget=true;
        var fill=Panel(track,0,0,340,38,Mint,"pill");
        fill.anchoredPosition=fill.sizeDelta=Vector2.zero;
        var slider=track.gameObject.AddComponent<Slider>();
        slider.fillRect=fill;
        slider.targetGraphic=track.GetComponent<Image>();
        slider.value=value;
        var percent=Label(panel,525,y,82,48,value.ToString("P0"),18,Fog,true);
        slider.onValueChanged.AddListener(v=>{
            change(v);
            percent.text=v.ToString("P0");
            PlayerPrefs.SetFloat(SettingKey(key),v);
        });
    }

    void SettingsMenu()
    {
        var p=Modal(T("Settings"),642,680);
        MixSlider(p,103,"Music","mix.music",musicLevel,v=>musicLevel=v);
        MixSlider(p,164,"Effects","mix.effects",audioSource.volume,v=>audioSource.volume=v);
        ButtonAt(p,32,235,282,48,muted?T("Unmute audio"):T("Mute audio"),()=>{
            muted=!muted;
            music.mute=audioSource.mute=muted;
            PlayerPrefs.SetInt(SettingKey("mix.mute"),muted?1:0);
            Refresh();
        });
        ButtonAt(p,326,235,284,48,T("Preview delivery sound"),()=>Play("deliver"));
#if UNITY_WEBGL && !UNITY_EDITOR
        // Unity's canvas-only fullscreen would hide the touch controls.
        if(touchEnabled)
            ButtonAt(p,32,295,282,48,L("Toggle full view","切换铺满模式"),CampusTouchExpand);
        else
#endif
        ButtonAt(p,32,295,282,48,T(Screen.fullScreen?"Use windowed display":"Use fullscreen display"),
            ()=>{Screen.fullScreen=!Screen.fullScreen; Refresh();});
        ButtonAt(p,326,295,284,48,T(reducedMotion?"Reduced motion   ·   On":"Reduced motion   ·   Off"),()=>{
            reducedMotion=!reducedMotion;
            PlayerPrefs.SetInt(SettingKey("display.reduceMotion"),reducedMotion?1:0);
            Refresh();
        });
        ButtonAt(p,32,355,578,48,"English     /     简体中文",()=>Localization.SetChinese(!Localization.Chinese,!captureActive),true);
        ButtonAt(p,32,430,578,48,T(demoMode?"Demo Mode (Unlock All Shifts) · On":"Demo Mode (Unlock All Shifts) · Off"),()=>{
            demoMode=!demoMode;
            if(demoMode) demoRun=true;
            Refresh();
        });
        Label(p,32,484,578,37,T("settings.demoRecords"),15,Fog,true);
        if(confirmReset)
        {
            ButtonAt(p,32,531,282,48,T("Confirm reset"),ResetCareer,true);
            ButtonAt(p,326,531,284,48,T("Cancel"),()=>{confirmReset=false;Refresh();});
        }
        else ButtonAt(p,32,531,578,48,T("Reset Career & Tutorial"),()=>{confirmReset=true;Refresh();});
        ButtonAt(p,32,598,578,48,L("Back","返回"),CloseSettings);
    }
}
