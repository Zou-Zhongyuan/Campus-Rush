using UnityEngine;

public partial class Dispatch
{
    static readonly string[] ShiftTracks={"MorningDormLoop","LunchRushLoop","DinnerPeakLoop"};
    AudioSource music,deliverySource,feverMusic;
    bool feverActive=false;
    float feverMix;
    static readonly int[] Pentatonic={0,2,4,7,9,12};
    AudioLowPassFilter focusFilter;
    bool heardFocus,heardHazard;
    int previousSecond=-1;
    float focusMix;

    void SelectTrack(int index)
    {
        string track=ShiftTracks[index];
        if(music.clip && music.clip.name==track) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        // Web Audio decodes asynchronously. UpdateMusicMix will retry next frame.
        var next=clips[track];
        if(next.loadState!=AudioDataLoadState.Loaded) return;
        music.clip=next;
#else
        music.clip=Resources.Load<AudioClip>("Audio/"+track);
#endif
        music.Play();
    }
    float musicLevel, cueUntil, musicGain=1;

    void UpdateMusicMix()
    {
        if(music==null) return;
        bool shift=screen==View.Game || screen==View.Settings && settingsReturn==View.Game
            || screen==View.HowTo && helpReturn==View.Game;
        SelectTrack(shift ? simulation.level : 2);
        bool active=screen==View.Game && !paused && simulation.running;
        bool focused=active && simulation.focusActive;
        if(focused!=heardFocus) Play(focused?"focus_on":"focus_off",.6f);
        heardFocus=focused;
        focusMix=Mathf.MoveTowards(focusMix,focused?1:0,Time.unscaledDeltaTime*3.5f);
        focusFilter.cutoffFrequency=Mathf.Lerp(22000,1350,Mathf.SmoothStep(0,1,focusMix));
        music.pitch=Mathf.Lerp(1,.94f,focusMix);
        bool hazard=shift && simulation.running && HazardActive;
        if(hazard && !heardHazard) Play("hazard_alert",.7f);
        heardHazard=hazard;
        int second=Mathf.CeilToInt(simulation.limits[simulation.level]-simulation.clock);
        if(active && second<=10 && second>0 && second!=previousSecond) Play("countdown_tick",.45f);
        if(active || !simulation.running) previousSecond=second;
        deliverySource.mute=audioSource.mute;
        deliverySource.volume=audioSource.volume;
        bool cueActive=!muted && audioSource.volume>0 && Time.unscaledTime<cueUntil;
        musicGain=Mathf.MoveTowards(musicGain,cueActive?.55f:1f,Time.unscaledDeltaTime*(cueActive?16f:1.2f));
        feverMix=Mathf.MoveTowards(feverMix,active && feverActive ? 1 : 0,Time.unscaledDeltaTime*3);
        music.volume=musicLevel*musicGain*(1-feverMix);
        feverMusic.volume=musicLevel*musicGain*feverMix;
        feverMusic.mute=music.mute;
        if(feverMix>0 && !feverMusic.isPlaying) feverMusic.Play();
        if(feverMix==0 && feverMusic.isPlaying) feverMusic.Stop();
    }

    void InitialiseMusic()
    {
        reducedMotion=PlayerPrefs.GetInt(SettingKey("display.reduceMotion"),0)!=0;
#if UNITY_WEBGL && !UNITY_EDITOR
        // Preload each small clip once, before the first gesture or delivery.
        foreach(var sound in Resources.LoadAll<AudioClip>("Audio"))
        {
            clips[sound.name]=sound;
            if(sound.loadState==AudioDataLoadState.Unloaded) sound.LoadAudioData();
        }
#endif
        var player=new GameObject("Shift Music");
        player.transform.SetParent(transform,false);
        music=player.AddComponent<AudioSource>();
        feverMusic=player.AddComponent<AudioSource>();
        feverMusic.loop=true;
        feverMusic.volume=0;
        feverMusic.clip=Resources.Load<AudioClip>("Audio/FeverRushOverlay");
        focusFilter=player.AddComponent<AudioLowPassFilter>();
        focusFilter.cutoffFrequency=22000;
        deliverySource=gameObject.AddComponent<AudioSource>();
        deliverySource.playOnAwake=false;
        music.loop = true;
        music.volume=musicLevel=Mathf.Clamp01(PlayerPrefs.GetFloat(SettingKey("mix.music"),.22f));
        audioSource.volume=Mathf.Clamp01(PlayerPrefs.GetFloat(SettingKey("mix.effects"),.55f));
        muted=PlayerPrefs.GetInt(SettingKey("mix.mute"),0)!=0;
        music.mute=audioSource.mute=muted;
        SelectTrack(2);
    }

    void Play(string name,float volume=1f)
    {
        if(!clips.TryGetValue(name,out var clip))
        {
            clip=Resources.Load<AudioClip>("Audio/"+name);
            clips[name]=clip;
        }
        if(clip==null || audioSource==null) return;
        if(!muted && audioSource.volume>0 && (name=="incoming" || name=="deliver" || name=="star" || name=="win" || name=="send"))
            cueUntil=Mathf.Max(cueUntil,Time.unscaledTime+Mathf.Clamp(clip.length,.18f,.7f));
        if(name=="deliver")
        {
            deliverySource.pitch=Mathf.Pow(2,Pentatonic[Mathf.Clamp(simulation.streak-1,0,5)]/12f);
            deliverySource.volume=audioSource.volume;
            deliverySource.mute=audioSource.mute;
            deliverySource.PlayOneShot(clip,volume);
        }
        else audioSource.PlayOneShot(clip,volume);
    }
}
