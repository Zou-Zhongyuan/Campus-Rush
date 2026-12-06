#if CAMPUS_CAPTURE
using System.Collections;
using System.IO;
using UnityEngine;

public partial class Dispatch
{
    bool captureActive;
    string captureFolder;

    IEnumerator Frame(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(System.IO.Path.Combine(captureFolder, name + ".png"), frame.EncodeToPNG());
        Destroy(frame);
    }

    IEnumerator CaptureReview()
    {
        Application.runInBackground = true;
        captureActive = true;
        reviewing = true;
        captureFolder = System.Environment.GetEnvironmentVariable("CAMPUS_SHOTS");
        Directory.CreateDirectory(captureFolder);
        muted = true;
        music.mute = audioSource.mute = true;
        float deadline=Time.realtimeSinceStartup+5;
        while(music.timeSamples==0 && Time.realtimeSinceStartup<deadline) yield return null;
        if(music.clip==null || !music.loop || !music.isPlaying || music.timeSamples==0)
            throw new System.InvalidOperationException("Theme failed to start playback.");
        Debug.Log($"Campus Rush theme playing: {music.clip.name}, {music.clip.length:0.0}s.");
        // Exercise one whole release wave through the simulation and the real mixer.
        Setup(0); StartShift(); screen=View.Game; guideEnabled=false;
        float savedLevel=musicLevel, savedEffects=audioSource.volume;
        musicLevel=.4f; audioSource.volume=.55f;
        muted=false; music.mute=audioSource.mute=true;
        Advance(22.01f);
        yield return new WaitForSecondsRealtime(.1f);
        if(!clips.ContainsKey("incoming") || clips["incoming"]==null || music.volume>=musicLevel*.85f)
            throw new System.Exception("Wave cue did not lower the backing track.");
        float cueEnd=cueUntil;
        Advance(22.1f);
        if(cueEnd!=cueUntil) throw new System.Exception("Wave cue repeated.");
        yield return new WaitForSecondsRealtime(1.3f);
        if(!Mathf.Approximately(music.volume,musicLevel)) throw new System.Exception("Music mix did not recover.");
        yield return Frame("pickup-wave");
        Debug.Log("WAVE_MIX_PASS");
        muted=true; musicLevel=savedLevel; music.volume=savedLevel; audioSource.volume=savedEffects;
        Setup(0); screen=View.Title;
        guideEnabled = false;
        string settingsTest=System.Environment.GetEnvironmentVariable("CAMPUS_SETTINGS_REVIEW");
        if(settingsTest=="write" || settingsTest=="read")
        {
            if(!careerPrefix.StartsWith("qa.")) { Debug.LogError("Isolated settings slot required."); Application.Quit(1); yield break; }
            bool passed;
            if(settingsTest=="write")
            {
                float timeout=Time.realtimeSinceStartup+60;
                Debug.Log("SETTINGS_POINTER_READY");
                while((screen!=View.Settings || !reducedMotion || music.volume<.6f || audioSource.volume>.4f)
                    && Time.realtimeSinceStartup<timeout) yield return null;
                yield return Frame("settings-adjusted");
                while(screen==View.Settings && Time.realtimeSinceStartup<timeout) yield return null;
                passed=screen==View.Title && reducedMotion && music.volume>.6f && audioSource.volume<.4f;
            }
            else
            {
                screen=View.Game; Setup(1); StartShift(); SetPaused(true); OpenSettings();
                float frozen=clock; captureActive=false;
                for(int i=0;i<5;i++) yield return null;
                CloseSettings();
                passed=reducedMotion && music.volume>.6f && audioSource.volume<.4f && clock==frozen && paused &&
                    screen==View.Game && !music.isPlaying;
                SetPaused(false); captureActive=true;
                passed=passed && music.isPlaying;
                foreach(string key in new[]{"display.reduceMotion","mix.music","mix.effects"}) PlayerPrefs.DeleteKey(SettingKey(key));
                PlayerPrefs.Save();
            }
            Debug.Log("SETTINGS_"+settingsTest+"_PASS "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusFinaleReview")>=0)
        {
            if(!careerPrefix.StartsWith("qa.")) { Debug.LogError("Isolated career slot required."); Application.Quit(1); yield break; }
            float[] records={46,69,73};
            for(int i=0;i<3;i++) PlayerPrefs.SetFloat(CareerBestKey(i),records[i]);
            RestoreCareer(); screen=View.Finale;
            bool passed=NextCampaignGoal()==0;
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Frame("closest-star");
            Debug.Log("FINALE_POINTER_READY");
            float timeout=Time.realtimeSinceStartup+45;
            while(screen==View.Finale && Time.realtimeSinceStartup<timeout) yield return null;
            passed=passed && screen==View.Game && level==0 && !running && !challenge;
            for(int i=0;i<3;i++)
            {
                PlayerPrefs.SetFloat(CareerBestKey(i),stars[i,2]);
                PlayerPrefs.SetInt(ContractKey(i),i==1?0:1);
            }
            RestoreCareer(); passed=passed && NextCampaignGoal()==1;
            screen=View.Finale; yield return Frame("last-contract");
            PlayerPrefs.SetInt(ContractKey(1),1);
            passed=passed && NextCampaignGoal()==-1;
            yield return Frame("campaign-mastered");
            for(int i=0;i<3;i++) { PlayerPrefs.DeleteKey(CareerBestKey(i)); PlayerPrefs.DeleteKey(ContractKey(i)); }
            PlayerPrefs.Save();
            Debug.Log("FINALE_POINTER_PASS "+passed); Application.Quit(passed?0:1); yield break;
        }
        string phase=System.Environment.GetEnvironmentVariable("CAMPUS_CAREER_REVIEW");
        if(phase=="write" || phase=="read")
        {
            if(!careerPrefix.StartsWith("qa.")) { Debug.LogError("Isolated QA slot required."); Application.Quit(1); yield break; }
            bool passed=false;
            try
            {
                reviewing=false; screen=View.Game;
                if(phase=="write")
                {
                    Setup(0); StartShift();
                    ReferenceDispatch(5,0,false,3); ReferenceDispatch(6,1,false,1,2);
                    ReferenceDispatch(27,1,false,4,5);
                    ReferenceDispatch(48,0,false,6); ReferenceDispatch(49,1,false,7,8);
                    VerifyResult();
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(captureFolder,"splits.txt"),
                        System.Array.ConvertAll(orders,o=>o.deliveredAt.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
                }
                else
                {
                    // Clearing a special must not unlock a campaign shift or replace its record.
                    Setup(1,true); StartShift();
                    ReferenceDispatch(5,0,false,1); ReferenceDispatch(5,1,true,2,3);
                    ReferenceDispatch(53,0,false,4); ReferenceDispatch(53,1,true,5,6);
                    VerifyResult();
                    if(PlayerPrefs.GetFloat(BestKey)!=44 || PlayerPrefs.HasKey(CareerBestKey(1)) ||
                        PlayerPrefs.HasKey(ContractKey(1)) || unlocked!=1 || bestStars[1]!=0)
                        throw new System.Exception("Special dispatch leaked into campaign progress.");
                    for(int i=0;i<orders.Length;i++) PlayerPrefs.DeleteKey(SplitKey+i);
                    PlayerPrefs.DeleteKey(BestKey+".clock"); PlayerPrefs.DeleteKey(BestKey);
                    Setup(0);
                    var saved=System.IO.File.ReadAllLines(System.IO.Path.Combine(captureFolder,"splits.txt"));
                    for(int pass=0;pass<2;pass++)
                    {
                        if(bestStars[0]!=3 || unlocked!=1 || PlayerPrefs.GetFloat(BestKey)!=50 ||
                            PlayerPrefs.GetInt(ContractKey(0))!=1 || previousFinish.Length!=saved.Length)
                            throw new System.Exception("Career totals failed to survive relaunch or retry.");
                        for(int i=0;i<saved.Length;i++)
                            if(previousFinish[i]!=float.Parse(saved[i],System.Globalization.CultureInfo.InvariantCulture))
                                throw new System.Exception("Saved finish time changed for order "+i);
                        if(pass==0) { StartShift(); Advance(limits[0]); Setup(0); }
                    }
                }
                passed=true;
            }
            catch(System.Exception error) { Debug.LogException(error); }
            screen=View.Logbook; yield return Frame("logbook-"+phase);
            if(phase=="read" && passed)
            {
                for(int i=0;i<orders.Length;i++) PlayerPrefs.DeleteKey(SplitKey+i);
                PlayerPrefs.DeleteKey(BestKey+".clock"); PlayerPrefs.DeleteKey(BestKey);
                PlayerPrefs.DeleteKey(ContractKey(0)); PlayerPrefs.Save();
            }
            Debug.Log("Career relaunch "+phase+": "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusCrossingReview")>=0)
        {
            screen=View.Game; Setup(2); StartShift(); startBannerUntil=0;
            Advance(55); selected.Add(orders[7]); riderIndex=2;
            yield return Frame("bridge-preview"); Debug.Log("CROSSING_POINTER_READY");
            float timeout=Time.realtimeSinceStartup+60;
            while(!southRoad && Time.realtimeSinceStartup<timeout) yield return null;
            if(!southRoad) { Debug.LogError("Detour selection timed out."); Application.Quit(1); yield break; }
            yield return Frame("south-preview");
            while(selected.Count>0 && Time.realtimeSinceStartup<timeout) yield return null;
            Advance(80);
            bool passed=orders[7].state==2 && orders[7].courier==riders[2].name && receipts.Count==1;
            Debug.Log("CROSSING_POINTER_PASS "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusGuideReview")>=0)
        {
            screen=View.Game; Setup(0); guideEnabled=true;
            yield return Frame("guide-start");
            Debug.Log("GUIDE_POINTER_READY");
            float timeout=Time.realtimeSinceStartup+60;
            while(!firstDispatchDone && Time.realtimeSinceStartup<timeout) yield return null;
            if(guidedOrder!=orders[2] || guidedRider!=riders[0] || !guideEnabled || clock!=0)
            { Debug.LogError("First dispatch did not follow the guided route."); Application.Quit(1); yield break; }
            Advance(10.01f);
            bool passed=guidedOrder.state==2 && guidedOrder.payout==10 && !guideEnabled && !watchingFirst;
            yield return Frame("guide-delivered");
            Debug.Log("GUIDE_POINTER_PASS "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusKeysReview")>=0)
        {
            screen=View.Game; Setup(1,true); StartShift(); startBannerUntil=0;
            yield return Frame("ready"); Debug.Log("KEYS_READY");
            float timeout=Time.realtimeSinceStartup+45;
            while(orders[2].state==0 && Time.realtimeSinceStartup<timeout) yield return null;
            Advance(9.01f);
            bool passed=openStop==0 && riderIndex==1 && orders[2].state==2 && orders[1].state==1 && orders[0].state==0;
            Debug.Log("KEYS_PASS "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusRouteReview")>=0)
        {
            screen=View.Game; Setup(1,true); StartShift(); startBannerUntil=0;
            selected.Add(orders[1]); selected.Add(orders[2]); riderIndex=1;
            yield return Frame("route-before");
            Debug.Log($"ROUTE_PIN {reorderPin.center.x:0} {reorderPin.center.y:0}");
            float timeout=Time.realtimeSinceStartup+60;
            while(!reversed && Time.realtimeSinceStartup<timeout) yield return null;
            if(!reversed || selected.Count!=2) { Debug.LogError("Route pin failed to reorder."); Application.Quit(1); yield break; }
            yield return Frame("route-after");
            while(selected.Count>0 && Time.realtimeSinceStartup<timeout) yield return null;
            Advance(9.1f);
            bool passed=orders[2].state==2 && orders[1].state==1 && orders[2].deliveredAt==9;
            Debug.Log("ROUTE_POINTER_PASS "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusPointerReview")>=0)
        {
            screen=View.Game; Setup(2); StartShift(); startBannerUntil=0;
            float timeout=Time.realtimeSinceStartup+90;
            var courier=riders[2];
            var marker=MapToScreen(Marker(courier));
            Debug.Log($"Pointer review: select courier at {marker.x:0} {marker.y-12:0}");
            yield return Frame("forecast-start");
            while(forecastOffset!=1 || openStop!=2)
            {
                if(Time.realtimeSinceStartup>timeout) { Debug.LogError("Forecast pointer review timed out."); Application.Quit(1); yield break; }
                yield return null;
            }
            yield return Frame("forecast-located");
            while(!courier.repositioning)
            {
                if(Time.realtimeSinceStartup>timeout) { Debug.LogError("Staging pointer review timed out."); Application.Quit(1); yield break; }
                yield return null;
            }
            Advance(courier.arrival+.01f);
            if(courier.node!=0 || courier.route.Count!=0 || income!=0)
            { Debug.LogError("Staging pointer review failed."); Application.Quit(1); yield break; }
            Debug.Log("FORECAST_AND_STAGING_POINTER_PASS"); Application.Quit(0); yield break;
        }
        screen=View.Game; Setup(0); StartShift();
        ReferenceDispatch(5,1,false,1,2); startBannerUntil=0;
        Advance(5.1f); yield return Frame("double-pickup");
        Advance(14.1f);
        if(receipts.Count!=2 || income!=10 || receipts[0].deliveredAt!=receipts[1].deliveredAt)
            throw new System.Exception("Simultaneous delivery lost a receipt.");
        yield return Frame("double-delivery");
        Setup(0); screen=View.Title;
        yield return Frame("00-menu");
        OpenSettings(); yield return Frame("settings"); CloseSettings();
        screen=View.Challenges;
        yield return Frame("special-dispatches");
        screen=View.Game; Setup(1,true); StartShift();
        selected.Add(orders[1]); selected.Add(orders[2]); riderIndex=1; reversed=true;
        yield return Frame("exam-lunch-preview");
        screen=View.HowTo;
        yield return Frame("04-help");
        screen=View.Game;
        for (int i=0; i<3; i++)
        {
            Setup(i); StartShift(); startBannerUntil = 0;
            openStop = i==2 ? 2 : 0;
            yield return Frame("L" + (i+1) + "-01-orders");
            if (i<2) ReferenceDispatch(5,0,false,3);
            else ReferenceDispatch(5,2,false,1);
            if (i<2) { Advance(6); selected.Add(orders[0]); selected.Add(orders[1]); riderIndex=1; }
            else { Advance(15); selected.Add(orders[1]); riderIndex=0; }
            openStop=-1;
            yield return Frame("L" + (i+1) + "-02-preview");
            Confirm(riders[riderIndex],Plan(riders[riderIndex]));
            Advance(i==2?19:10);
            yield return Frame("L" + (i+1) + "-03-route");
            if (i==0)
            {
                ToggleFocus();
                float reserve=focusLeft;
                var position=Marker(riders[0]);
                OnApplicationFocus(false);
                OnApplicationFocus(true);
                if(!paused || !autoPaused) throw new System.Exception("Lost focus did not keep the shift paused.");
                RequestDeparture(level,true);
                yield return Frame("leave-confirmation");
                KeepShift();
                if(!paused || screen!=View.Game || !running) throw new System.Exception("Cancel lost the live shift.");
                yield return Frame("01-pause");
                captureActive=false;
                float frozen=clock;
                for (int tick=0;tick<10;tick++) yield return null;
                if(clock!=frozen || Marker(riders[0])!=position || reserve!=focusLeft) throw new System.Exception("Paused dispatch state advanced.");
                SetPaused(false);
                if(paused || autoPaused || replacementShift>=0 || !focusActive) throw new System.Exception("Resume lost focus state.");
                for(int tick=0;tick<5;tick++) yield return null;
                if(clock<=frozen || focusLeft>=reserve) throw new System.Exception("Resumed shift did not advance.");
                captureActive=true;
                Advance(limits[i]);
                yield return Frame("02-settlement");
            }
        }
        VerifyReferenceShifts();
        yield return Frame("03-cleared");
        Debug.Log("CAMPUS_CAPTURE_COMPLETE");
        Application.Quit(0);
    }
}
#endif
