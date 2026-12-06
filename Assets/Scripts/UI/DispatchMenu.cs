using static DispatchSimulation;
using UnityEngine;

public partial class Dispatch
{
    bool paused;
    bool muted, reducedMotion;
    View settingsReturn;
    string SettingKey(string key) => careerPrefix=="dispatch."?key:careerPrefix+key;
    int replacementShift=-1;
    bool returnToTitle;
    bool wasPaused;
    bool autoPaused;

    void OnApplicationFocus(bool hasFocus)
    {
        if(!hasFocus) heldDispatchKeys.Clear();
        if(!hasFocus && simulation.running && !simulation.finished && screen==View.Game && !paused)
        {
            SetPaused(true);
            autoPaused=true;
        }
    }

    void RequestDeparture(int destination,bool title=false)
    {
        if(simulation.running && (simulation.firstDispatchDone || simulation.clock>0 || simulation.selected.Count>0))
        {
            replacementShift=destination; returnToTitle=title; wasPaused=paused;
            SetPaused(true);
            return;
        }
        LeaveShift(destination,title,paused && !title);
    }

    void LeaveShift(int destination,bool title,bool start)
    {
        replacementShift=-1; returnToTitle=false;
        if(paused) SetPaused(false);
        if(simulation.endless!=null && !title) BeginEndless(simulation.endless.Seed);
        else Setup(destination,simulation.challenge && !title);
        screen=title?View.Title:View.Game;
        if(start) StartShift();
    }

    void KeepShift()
    {
        replacementShift=-1; returnToTitle=false;
        SetPaused(wasPaused);
    }

    void DeparturePrompt()
    {
        MenuBackground();
        GUI.Box(new Rect(279,249,562,272),GUIContent.none);
        SectionBanner(new Rect(282,252,556,72),"Leave this shift?");
        GUI.Label(new Rect(308,342,504,70),
            $"The current run of {simulation.ShiftName} will end without a result. Your saved records are safe.");
        if(GUI.Button(new Rect(308,435,235,48),"Keep shift")) KeepShift();
        if(GUI.Button(new Rect(565,435,245,48),returnToTitle?"Return to title":
            replacementShift==simulation.level?"Restart shift":"Switch shift"))
            LeaveShift(replacementShift,returnToTitle,wasPaused && !returnToTitle);
    }
    void SetPaused(bool value)
    {
        if(value) { EndDrag(false); heldDispatchKeys.Clear(); }
        if(!value) autoPaused=false;
        paused = value;
        if (paused) music.Pause();
        else { music.UnPause(); PlayerPrefs.Save(); }
    }

    void MixSlider(string label,AudioSource source,string key,float y)
    {
        float level=source==music?musicLevel:source.volume;
        GUI.Label(new Rect(304,y,156,30),$"{label}  {Mathf.RoundToInt(level*100)}%");
        float volume=GUI.HorizontalSlider(new Rect(478,y+10,330,20),level,0,1);
        if(Mathf.Approximately(volume,level)) return;
        if(source==music) { musicLevel=volume; music.volume=volume*musicGain; }
        else source.volume=volume;
        PlayerPrefs.SetFloat(SettingKey(key),volume);
    }

    void PauseMenu()
    {
        if(replacementShift>=0) { DeparturePrompt(); return; }
        MenuBackground();
        GUI.Box(new Rect(258,130,604,550), GUIContent.none);
        SectionBanner(new Rect(261,133,598,108),autoPaused?"Paused while you were away":"Shift paused");
        GUI.Label(new Rect(302,260,510,44), simulation.ShiftName + "   /   RM" + simulation.TotalRevenue.ToString("0.##") + " earned",sectionLabel);
        if (GUI.Button(new Rect(302,320,510,48), "Resume shift")) SetPaused(false);
        if (GUI.Button(new Rect(302,379,510,48), "Restart this shift"))
        {
            RequestDeparture(simulation.level);
        }
        if (GUI.Button(new Rect(302,438,510,48), "Back to title"))
        {
            RequestDeparture(simulation.level,true);
        }
        if(GUI.Button(new Rect(302,526,510,48),"Audio & display")) OpenSettings();
    }

    void OpenSettings()
    {
        settingsReturn=screen; screen=View.Settings;
        if(paused) music.UnPause();
        Play("click",.5f);
    }

    void CloseSettings()
    {
        PlayerPrefs.Save();
        if(paused) music.Pause();
        screen=settingsReturn;
    }

    void SettingsMenu()
    {
        MenuBackground();
        GUI.Box(new Rect(258,120,604,574),GUIContent.none);
        SectionBanner(new Rect(261,123,598,78),"Audio & display");
        GUI.Label(new Rect(302,212,510,30),music.clip.name=="MorningDormLoop"?"Morning Dorm Loop   ·   84 BPM":
            music.clip.name=="LunchRushLoop"?"Lunch Rush Loop   ·   116 BPM":"Grimy Luxury Boom Bap   ·   88 BPM",orderTitle);
        MixSlider("Music",music,"mix.music",262);
        MixSlider("Effects",audioSource,"mix.effects",313);
        if(GUI.Button(new Rect(302,362,248,42),muted?"Unmute audio":"Mute audio"))
        {
            muted=!muted; music.mute=audioSource.mute=muted;
            PlayerPrefs.SetInt(SettingKey("mix.mute"),muted?1:0);
        }
        GUI.enabled=!muted;
        if(GUI.Button(new Rect(564,362,248,42),"Preview delivery sound")) Play("deliver",.55f);
        GUI.enabled=true;
        if(GUI.Button(new Rect(302,446,510,42),Screen.fullScreen?"Use windowed display":"Use fullscreen display"))
            Screen.fullScreen=!Screen.fullScreen;
        if(GUI.Button(new Rect(302,505,510,42),reducedMotion?"Reduced motion   ·   On":"Reduced motion   ·   Off"))
        {
            reducedMotion=!reducedMotion;
            PlayerPrefs.SetInt(SettingKey("display.reduceMotion"),reducedMotion?1:0);
        }
        if(GUI.Button(new Rect(302,602,510,48),paused?"Back to pause menu":"Back to title")) CloseSettings();
    }
}
