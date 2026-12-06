using UnityEngine;

public partial class Dispatch
{
    AudioSource music;
    float musicLevel, cueUntil, musicGain=1;

    void UpdateMusicMix()
    {
        if(music==null) return;
        bool cueActive=!muted && audioSource.volume>0 && Time.unscaledTime<cueUntil;
        musicGain=Mathf.MoveTowards(musicGain,cueActive?.55f:1f,Time.unscaledDeltaTime*(cueActive?16f:1.2f));
        music.volume=musicLevel*musicGain;
    }

    void InitialiseMusic()
    {
        reducedMotion=PlayerPrefs.GetInt(SettingKey("display.reduceMotion"),0)!=0;
        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>("Audio/GrimyLuxuryBoomBap");
        music.loop = true;
        music.volume=musicLevel=Mathf.Clamp01(PlayerPrefs.GetFloat(SettingKey("mix.music"),.22f));
        audioSource.volume=Mathf.Clamp01(PlayerPrefs.GetFloat(SettingKey("mix.effects"),.55f));
        muted=PlayerPrefs.GetInt(SettingKey("mix.mute"),0)!=0;
        music.mute=audioSource.mute=muted;
        if (music.clip != null) music.Play();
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
        audioSource.PlayOneShot(clip,volume);
    }
}
