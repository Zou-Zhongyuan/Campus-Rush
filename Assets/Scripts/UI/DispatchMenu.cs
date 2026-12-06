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
        SectionBanner(new Rect(282,252,556,72),T("Leave this shift?"));
        GUI.Label(new Rect(308,342,504,70),
            F($"The current run of {DisplayShiftName} will end without a result. Your saved records are safe."));
        if(GUI.Button(new Rect(308,435,235,48),T("Keep shift"))) KeepShift();
        if(GUI.Button(new Rect(565,435,245,48),returnToTitle?T("Return to title"):
            replacementShift==simulation.level?T("Restart shift"):T("Switch shift")))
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
        GUI.Label(new Rect(304,y,156,30),F($"{label}  {Mathf.RoundToInt(level*100)}%"));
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
        SectionBanner(new Rect(261,133,598,108),autoPaused?T("Paused while you were away"):T("Shift paused"));
        GUI.Label(new Rect(302,260,510,44), F($"{DisplayShiftName}   /   RM{simulation.TotalRevenue:0.##} earned"),sectionLabel);
        if (GUI.Button(new Rect(302,320,510,48), T("Resume shift"))) SetPaused(false);
        if (GUI.Button(new Rect(302,379,510,48), T("Restart this shift")))
        {
            RequestDeparture(simulation.level);
        }
        if (GUI.Button(new Rect(302,438,510,48), T("Back to title")))
        {
            RequestDeparture(simulation.level,true);
        }
        if(GUI.Button(new Rect(302,526,510,48),T("Settings"))) OpenSettings();
    }

    void OpenSettings()
    {
        confirmReset=false; settingsReturn=screen; screen=View.Settings;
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
        GUI.Box(new Rect(258,36,604,744),GUIContent.none);
        SectionBanner(new Rect(261,39,598,68),T("Settings"));
        GUI.Label(new Rect(302,113,510,30),music.clip.name=="MorningDormLoop"?T("Morning Dorm Loop   ·   84 BPM"):
            music.clip.name=="LunchRushLoop"?T("Lunch Rush Loop   ·   116 BPM"):"Grimy Luxury Boom Bap   ·   88 BPM",orderTitle);
        MixSlider(T("Music"),music,"mix.music",154);
        MixSlider(T("Effects"),audioSource,"mix.effects",197);
        if(GUI.Button(new Rect(302,239,248,42),muted?T("Unmute audio"):T("Mute audio")))
        {
            muted=!muted; music.mute=audioSource.mute=muted;
            PlayerPrefs.SetInt(SettingKey("mix.mute"),muted?1:0);
        }
        GUI.enabled=!muted;
        if(GUI.Button(new Rect(564,239,248,42),T("Preview delivery sound"))) Play("deliver",.55f);
        GUI.enabled=true;
        if(GUI.Button(new Rect(302,291,510,42),Screen.fullScreen?T("Use windowed display"):T("Use fullscreen display")))
            Screen.fullScreen=!Screen.fullScreen;
        if(GUI.Button(new Rect(302,343,510,42),reducedMotion?T("Reduced motion   ·   On"):T("Reduced motion   ·   Off")))
        {
            reducedMotion=!reducedMotion;
            PlayerPrefs.SetInt(SettingKey("display.reduceMotion"),reducedMotion?1:0);
        }
        if(GUI.Button(new Rect(302,395,510,42),T("settings.language")))
            Localization.SetChinese(!Localization.Chinese);
        DeskHeader(new Rect(302,465,510,34),T("Demo & Save Tools"));
        if(GUI.Button(new Rect(302,515,510,42),demoMode?T("Demo Mode (Unlock All Shifts) · On"):T("Demo Mode (Unlock All Shifts) · Off")))
        {
            demoMode=!demoMode;
            if(demoMode) demoRun=true;
        }
        GUI.Label(new Rect(302,556,510,24),T("settings.demoRecords"),orderDetails);
        if(!confirmReset)
        {
            if(GUI.Button(new Rect(302,592,510,42),T("Reset Career & Tutorial"))) confirmReset=true;
        }
        else
        {
            GUI.Label(new Rect(302,582,510,32),T("Erase records and restart the guided first shift?"));
            if(GUI.Button(new Rect(302,620,246,40),T("Confirm reset"))) ResetCareer();
            if(GUI.Button(new Rect(566,620,246,40),T("Cancel"))) confirmReset=false;
        }
        if(GUI.Button(new Rect(302,694,510,48),paused?T("Back to pause menu"):T("Back to title"))) CloseSettings();
    }
}
