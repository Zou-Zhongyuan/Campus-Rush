using static DispatchSimulation;
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public partial class Dispatch : MonoBehaviour
{
    readonly DispatchSimulation simulation = new DispatchSimulation { arcadeMode=true };
    int unlocked;
    void Setup(int index,bool special=false)
    {
        overview=paused=confirmReset=false;
        if(demoRun && !demoMode) guideEnabled=!PlayerPrefs.HasKey(TutorialKey);
        demoRun=demoMode || (demoRun && !special && index>unlocked);
        CancelStroke();
        pulses.Clear();
        hitUntil=punchUntil=flashUntil=0;
        simulation.Setup(index,special);
        CampusGridMapper.Apply(simulation);
        pickupIndex=-1;
        cashValue=0;
        reviewOrder=0;
        LoadSplits();
        reloadWorld=true;
        Refresh();
    }

    enum View { Title, HowTo, Game, Logbook, Challenges, Settings, Endless, Credits }
    View screen=View.Title, helpReturn, settingsReturn;
    AudioSource audioSource;
    readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    readonly int[] bestStars=new int[3];
    bool overview,paused,muted,reducedMotion,guideEnabled,reloadWorld;
    bool captureActive=false;
    int reviewOrder;
    string SettingKey(string key) => careerPrefix=="dispatch."?key:careerPrefix+key;
    string BestKey => simulation.challenge?ChallengeKey(simulation.level):CareerBestKey(simulation.level);
    string TutorialKey => SettingKey("CampusRush.ArrowGuide.v3");
    int GuideStep => !simulation.challenge && guideEnabled && simulation.level==0 && !simulation.firstDispatchDone ? 0 : -1;
    string Code(int node) => simulation.names[node]=="Academic Conference Centre" ? "ACC" : simulation.names[node].Split(' ')[0];
    bool InGame => screen==View.Game || screen==View.Settings && settingsReturn==View.Game ||
        screen==View.HowTo && helpReturn==View.Game;
    Rider Current => simulation.riders[simulation.riderIndex];
    bool CanSend => simulation.selected.Count>0 && simulation.CanAssign(Current) &&
        Current.Load+simulation.selected.Count<=Current.capacity;

    void Awake()
    {
        audioSource=gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake=false;
        audioSource.volume=.55f;
#if CAMPUS_CAPTURE
        var qaSlot=System.Environment.GetEnvironmentVariable("CAMPUS_QA_SLOT");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-campusCapture")>=0)
        {
            if (!Guid.TryParse(qaSlot, out var slot)) slot = Guid.NewGuid();
            careerPrefix="qa."+slot.ToString("N")+".";
        }
#endif
        simulation.Sound=Play;
        simulation.Delivered=OnDelivery;
        simulation.FirstDispatch=(order,rider)=>{ if(GuideStep>=0) CloseTutorial(); };
        simulation.Settled=SettleRun;
        for(int i=0;i<2;i++)
        {
            simulation.Setup(i,true);
            challengeTitles[i]=simulation.ShiftName;
            challengeCounts[i]=simulation.orders.Length;
        }
        for(int i=0;i<3;i++) simulation.Setup(i);
        RestoreCareer();
        var sceneName=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        int initialLevel=Array.IndexOf(GameSession.Scenes,sceneName)-1;
        Setup(Mathf.Clamp(initialLevel,0,2));
        guideEnabled=!PlayerPrefs.HasKey(TutorialKey);
        screen=initialLevel==3 ? View.Endless : initialLevel>=0 ? View.Game : View.Title;
        reloadWorld=false;
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLInput.captureAllKeyboardInput=false;
        Application.targetFrameRate=-1;
#else
        Application.targetFrameRate = 60;
#endif
        InitialiseMusic();
        InitialiseCanvas();
#if CAMPUS_CAPTURE
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-campusCapture") >= 0)
            StartCoroutine(RunReport());
#endif
    }
    void SettleRun()
    {
        if(demoRun || captureActive) return;
        if(simulation.endless!=null) { SaveEndless(); return; }
        SaveCareer();
        if(!simulation.challenge) bestStars[simulation.level]=Math.Max(bestStars[simulation.level],simulation.EarnedStars());
        if(!simulation.challenge && simulation.baseRevenue>=simulation.StarTarget(0)) unlocked=Math.Max(unlocked,Math.Min(2,simulation.level+1));
    }

    void CloseTutorial()
    {
        guideEnabled=false;
        if(captureActive || demoRun) return;
        PlayerPrefs.SetInt(TutorialKey,1);
        PlayerPrefs.Save();
    }

    void OnApplicationFocus(bool focus)
    {
        if(!focus && !captureActive && screen==View.Game && simulation.running) SetPaused(true);
    }

    void SetPaused(bool value)
    {
        CancelStroke();
        paused=value;
        Refresh();
    }

    void StartShift()
    {
        simulation.running=true;
        screen=View.Game;
        Refresh();
    }

    void Update()
    {
        feverActive=Arcade.Fever;
        UpdateMusicMix();
        if(captureActive) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        if(ReadTouchControls()) return;
#endif
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(screen==View.Game && !simulation.finished) SetPaused(!paused);
            else if(screen==View.Settings) CloseSettings();
            else if(screen==View.HowTo) screen=helpReturn;
            else screen=View.Title;
            return;
        }
        if(Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.Question))
        {
            if(screen==View.HowTo) screen=helpReturn;
            else if(screen==View.Game && !simulation.finished) OpenHelp();
            return;
        }
        if(screen!=View.Game || paused || simulation.finished) return;
        if(!simulation.running)
        {
            if(Input.GetKeyDown(KeyCode.Space)) StartShift();
            return;
        }
        // Hit-stop freezes the simulation, never pointer-up or other input events.
        bool hitStop=!reducedMotion && Time.unscaledTime<hitUntil;
        float delta=Time.unscaledDeltaTime;
        if(PresentedDraft)
        {
            delta*=.08f;
            if(Input.GetKeyDown(KeyCode.Z)) ChoosePerk(0);
            else if(Input.GetKeyDown(KeyCode.X)) ChoosePerk(1);
            else if(Input.GetKeyDown(KeyCode.C)) ChoosePerk(2);
        }
        else
        {
            GestureInput();
            if(stroke==null) DispatchKeys();
        }
        if(hitStop || simulation.level==0 && !simulation.challenge && !simulation.firstDispatchDone) return;
        int wave=simulation.endless?.Wave??0;
        simulation.Advance(simulation.clock+simulation.ShiftDelta(delta));
        if(PresentedDraft || simulation.finished) CancelStroke();
        if(wave!=(simulation.endless?.Wave??0)) Refresh();
    }
}
