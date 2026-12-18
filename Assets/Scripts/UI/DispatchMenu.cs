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
        var version=Panel(page,W-448,H-74,130,46,Glass,"pill");
        Label(version,5,0,120,46,"v"+Application.version,18,Cream,true);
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
        var panel=Modal(L("Shift paused","已暂停"),460,508);
        ButtonAt(panel,32,105,396,58,L("Resume    /    Esc","继续    /    Esc"),()=>SetPaused(false),true);
        ButtonAt(panel,32,175,396,50,T("Settings"),OpenSettings);
        ButtonAt(panel,32,237,396,50,L("How to play","玩法指南"),OpenHelp);
        ButtonAt(panel,32,299,396,50,ReplayText,RestartGuide)
            .GetComponentInChildren<TMP_Text>().enableWordWrapping=true;
        ButtonAt(panel,32,361,396,50,T("Restart shift"),Restart);
        ButtonAt(panel,32,423,396,50,T("Back to title"),Home);
    }

    void HowTo()
    {
        var p=Modal(L("Dispatch guide","调度指南"),980,704);
        void Row(int i,string title,string body)
        {
            float y=94+i*85;
            Label(p,32,y,174,78,title,21,i<3?Gold:Mint,false,true);
            Label(p,214,y,732,78,body,19,Cream,false,true);
            if(i<5) Panel(p,32,y+81,916,2,Slate,"solid");
        }
        Row(0,L("01   Select","01   选订单"),L(
            "Click bubbles to select or deselect 1–2 orders without sending. Keys 1–9, 0, - and = select orders 1–12. Q finds a pickup. Right-click clears.",
            "点气泡选中或取消订单，一次可选 1–2 单，选单不会自动发车。\n用 1–9、0、-、= 选第 1–12 单，Q 定位取餐点，右键清空。"));
        Row(1,L("02   Riders","02   选骑手"),L(
            "Click a card or press Tab. Naiwa is fastest (1 slot). Lulu carries two (+RM2 if both reach one stop on time). Feidudu has 2 slots in Level 3.",
            "点底部骑手卡或按 Tab 切换骑手。奶娃载 1 单，速度最快。\n噜噜载 2 单，同站双单准时额外 +RM2。第 3 关还有 2 格骑手肥嘟嘟。"));
        Row(2,L("03   Send","03   看路线发车"),L(
            "Check the gold route, purple return, ETA and spare time. R swaps stops. Click Send or press Space, or drag a rider through bubbles and release.",
            "核对金色配送路线、紫色返程线、预计送达时间（ETA）和余量。按 R 换序。\n点「发车」或按空格派出。也可按住骑手划过多个气泡，松手快捷派单。"));
        Row(3,L("04   Dash","04   冲刺"),L(
            "Press Shift or use DASH on a rider card to clear traffic. Coffee recharges Dash. Press F to slow time or M to switch views.",
            "按 Shift 或点骑手卡右侧的「冲刺」清除路障。咖啡可刷新冲刺。\n按 F 放慢时间，M 切换视角。"));
        Row(4,L("05   Fever","05   狂热"),L(
            "Five on-time deliveries trigger ten seconds of Fever and double tips. Late orders pay half and break your streak.",
            "连续准时送达五单，触发十秒狂热，小费翻倍。超时订单报酬减半，连击中断。"));
        Row(5,L("06   Stars","06   星级"),L(
            "Base fees earn stars. Pick a perk with Z, X or C after each of the first two stars or an Endless wave.",
            "基础收入决定星级。获得前两颗星时，或在无尽模式每波结束后，\n按 Z、X、C 选择强化。"));
        ButtonAt(p,32,623,190,52,L("Back","返回"),()=>screen=helpReturn);
        Label(p,238,623,355,52,L("In game   /   Press ? to toggle help","游戏中按 ? 打开或关闭指南"),16,Fog,true,true);
        ButtonAt(p,610,623,338,52,ReplayText,RestartGuide,true,20);
        foreach(var label in p.GetComponentsInChildren<TMP_Text>()) label.enableWordWrapping=true;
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
