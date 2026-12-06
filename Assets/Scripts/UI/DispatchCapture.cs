using static DispatchSimulation;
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
        yield return null; // Allow LateUpdate to bind the newly loaded scene.
        yield return new WaitForEndOfFrame();
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(System.IO.Path.Combine(captureFolder, name + ".png"), frame.EncodeToPNG());
        Destroy(frame);
    }

    // Drive nested frame waits here so I/O or simulation failures terminate the CLI with a failure code.
    IEnumerator RunReport()
    {
        var pending = new System.Collections.Generic.Stack<IEnumerator>();
        pending.Push(ReportScreens());
        bool success = true;
        while (pending.Count > 0)
        {
            object wait;
            try
            {
                var step = pending.Peek();
                if (!step.MoveNext()) { pending.Pop(); continue; }
                wait = step.Current;
                if (wait is IEnumerator nested) { pending.Push(nested); continue; }
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                success = false;
                break;
            }
            yield return wait;
        }
        ResetCareer();
        foreach (string key in new[] { "mix.music", "mix.effects", "mix.mute", "display.reduceMotion" })
            PlayerPrefs.DeleteKey(SettingKey(key));
        PlayerPrefs.Save();
        if (success) Debug.Log("CAMPUS_CAPTURE_COMPLETE");
        Application.Quit(success ? 0 : 1);
    }

    IEnumerator ReportScreens()
    {
        while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null;
        Localization.SetChinese(false, false);
        yield return Frame("title");
        Localization.SetChinese(true, false);
        yield return Frame("title-zh");
        Localization.SetChinese(false, false);
        screen = View.Credits;
        yield return Frame("credits");
        screen = View.Title;
        OpenSettings();
        yield return Frame("settings");
        CloseSettings();

        screen = View.Game;
        Setup(0);
        guideEnabled = true;
        yield return Frame("level1-guide");
        guideEnabled = false;
        StartShift();
        startBannerUntil = 0;
        simulation.ReferenceDispatch(5,0,false,3);
        PreviewBatch(1,0,1);
        yield return Frame("level1-dispatch");
        simulation.selected.Clear();
        simulation.ReferenceDispatch(6,1,false,1,2);
        simulation.ReferenceDispatch(27,1,false,4,5);
        simulation.ReferenceDispatch(48,0,false,6);
        simulation.ReferenceDispatch(49,1,false,7,8);
        simulation.VerifyResult();
        yield return Frame("level1-result");

        Setup(1);
        StartShift();
        startBannerUntil = 0;
        simulation.ReferenceDispatch(5,0,false,3);
        simulation.ReferenceDispatch(6,1,false,1,2);
        simulation.Advance(28);
        yield return Frame("level2-crowd");
        PreviewBatch(1,3,4);
        simulation.reversed = true;
        yield return Frame("level2-dispatch");
        simulation.selected.Clear();
        simulation.ReferenceDispatch(28,1,true,4,5);
        simulation.ReferenceDispatch(54,0,false,7);
        simulation.ReferenceDispatch(56,1,false,6);
        simulation.VerifyResult();
        yield return Frame("level2-result");

        Setup(2);
        StartShift();
        startBannerUntil = 0;
        inspectedRider = 0;
        yield return Frame("level3-forecast");
        simulation.ReferenceDispatch(5,2,false,1);
        simulation.ReferenceDispatch(15,0,false,2);
        simulation.ReferenceDispatch(25,2,false,3);
        simulation.ReferenceDispatch(37,1,false,4);
        simulation.ReferenceDispatch(41,2,false,5);
        simulation.ReferenceDispatch(49,0,false,6);
        simulation.Advance(55);
        inspectedRider = -1;
        PreviewBatch(2,7);
        yield return Frame("level3-bridge");
        simulation.selected.Clear();
        simulation.ReferenceDispatch(57,2,false,8);
        simulation.ReferenceDispatch(60,1,false,7);
        simulation.ReferenceDispatch(70,0,false,9);
        simulation.ReferenceDispatch(91,2,false,10);
        simulation.VerifyResult();
        yield return Frame("level3-result");

        BeginEndless(305);
        yield return Frame("endless-rush");
    }

    void PreviewBatch(int rider, params int[] indices)
    {
        simulation.riderIndex = rider;
        foreach (int index in indices) simulation.selected.Add(simulation.orders[index]);
    }

    IEnumerator CaptureReview()
    {
        Application.runInBackground = true;
        captureActive = true;
        reviewing = true;
        captureFolder = System.Environment.GetEnvironmentVariable("CAMPUS_SHOTS");
        if (string.IsNullOrWhiteSpace(captureFolder)) captureFolder = "Builds/ReportScreenshots";
        // The macOS player changes its working directory to the folder containing the app.
        var launchFolder = System.Environment.GetEnvironmentVariable("PWD");
        if (!Path.IsPathRooted(captureFolder) && !string.IsNullOrEmpty(launchFolder) && Path.IsPathRooted(launchFolder))
            captureFolder = Path.Combine(launchFolder, captureFolder);
        try { Directory.CreateDirectory(captureFolder); }
        catch (System.Exception error) { Debug.LogException(error); Application.Quit(1); yield break; }
        var args = System.Environment.GetCommandLineArgs();
        bool legacy = System.Array.Exists(args, arg => arg.StartsWith("-campus") && arg.EndsWith("Review"))
            || !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("CAMPUS_SETTINGS_REVIEW"))
            || !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("CAMPUS_CAREER_REVIEW"));
        if (!legacy)
        {
            yield return RunReport();
            yield break;
        }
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
        simulation.Advance(22.01f);
        yield return new WaitForSecondsRealtime(.1f);
        if(!clips.ContainsKey("incoming") || clips["incoming"]==null || music.volume>=musicLevel*.85f)
            throw new System.Exception("Wave cue did not lower the backing track.");
        float cueEnd=cueUntil;
        simulation.Advance(22.1f);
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
                float frozen=simulation.clock; captureActive=false;
                for(int i=0;i<5;i++) yield return null;
                CloseSettings();
                passed=reducedMotion && music.volume>.6f && audioSource.volume<.4f && simulation.clock==frozen && paused &&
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
            passed=passed && screen==View.Game && simulation.level==0 && !simulation.running && !simulation.challenge;
            for(int i=0;i<3;i++)
            {
                PlayerPrefs.SetFloat(CareerBestKey(i),simulation.stars[i,2]);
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
                    simulation.ReferenceDispatch(5,0,false,3); simulation.ReferenceDispatch(6,1,false,1,2);
                    simulation.ReferenceDispatch(27,1,false,4,5);
                    simulation.ReferenceDispatch(48,0,false,6); simulation.ReferenceDispatch(49,1,false,7,8);
                    simulation.VerifyResult();
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(captureFolder,"splits.txt"),
                        System.Array.ConvertAll(simulation.orders,o=>o.deliveredAt.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
                }
                else
                {
                    // Clearing a special must not unlock a campaign shift or replace its record.
                    Setup(1,true); StartShift();
                    simulation.ReferenceDispatch(5,0,false,1); simulation.ReferenceDispatch(5,1,true,2,3);
                    simulation.ReferenceDispatch(53,0,false,4); simulation.ReferenceDispatch(53,1,true,5,6);
                    simulation.VerifyResult();
                    if(PlayerPrefs.GetFloat(BestKey)!=44 || PlayerPrefs.HasKey(CareerBestKey(1)) ||
                        PlayerPrefs.HasKey(ContractKey(1)) || unlocked!=1 || bestStars[1]!=0)
                        throw new System.Exception("Special dispatch leaked into campaign progress.");
                    for(int i=0;i<simulation.orders.Length;i++) PlayerPrefs.DeleteKey(SplitKey+i);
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
                        if(pass==0) { StartShift(); simulation.Advance(simulation.limits[0]); Setup(0); }
                    }
                }
                passed=true;
            }
            catch(System.Exception error) { Debug.LogException(error); }
            screen=View.Logbook; yield return Frame("logbook-"+phase);
            if(phase=="read" && passed)
            {
                for(int i=0;i<simulation.orders.Length;i++) PlayerPrefs.DeleteKey(SplitKey+i);
                PlayerPrefs.DeleteKey(BestKey+".clock"); PlayerPrefs.DeleteKey(BestKey);
                PlayerPrefs.DeleteKey(ContractKey(0)); PlayerPrefs.Save();
            }
            Debug.Log("Career relaunch "+phase+": "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusCrossingReview")>=0)
        {
            screen=View.Game; Setup(2); StartShift(); startBannerUntil=0;
            simulation.Advance(55); simulation.selected.Add(simulation.orders[7]); simulation.riderIndex=2;
            yield return Frame("bridge-preview"); Debug.Log("CROSSING_POINTER_READY");
            float timeout=Time.realtimeSinceStartup+60;
            while(!simulation.southRoad && Time.realtimeSinceStartup<timeout) yield return null;
            if(!simulation.southRoad) { Debug.LogError("Detour selection timed out."); Application.Quit(1); yield break; }
            yield return Frame("south-preview");
            while(simulation.selected.Count>0 && Time.realtimeSinceStartup<timeout) yield return null;
            simulation.Advance(80);
            bool passed=simulation.orders[7].state==2 && simulation.orders[7].courier==simulation.riders[2].name && simulation.receipts.Count==1;
            Debug.Log("CROSSING_POINTER_PASS "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusGuideReview")>=0)
        {
            screen=View.Game; Setup(0); guideEnabled=true;
            yield return Frame("guide-start");
            Debug.Log("GUIDE_POINTER_READY");
            float timeout=Time.realtimeSinceStartup+60;
            while(!simulation.firstDispatchDone && Time.realtimeSinceStartup<timeout) yield return null;
            if(guidedOrder!=simulation.orders[2] || guidedRider!=simulation.riders[0] || !guideEnabled || simulation.clock!=0)
            { Debug.LogError("First dispatch did not follow the guided route."); Application.Quit(1); yield break; }
            simulation.Advance(10.01f);
            bool passed=guidedOrder.state==2 && guidedOrder.payout==10 && !guideEnabled && !watchingFirst;
            yield return Frame("guide-delivered");
            Debug.Log("GUIDE_POINTER_PASS "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusKeysReview")>=0)
        {
            screen=View.Game; Setup(1,true); StartShift(); startBannerUntil=0;
            yield return Frame("ready"); Debug.Log("KEYS_READY");
            float timeout=Time.realtimeSinceStartup+45;
            while(simulation.orders[2].state==0 && Time.realtimeSinceStartup<timeout) yield return null;
            simulation.Advance(9.01f);
            bool passed=openStop==0 && simulation.riderIndex==1 && simulation.orders[2].state==2 && simulation.orders[1].state==1 && simulation.orders[0].state==0;
            Debug.Log("KEYS_PASS "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusRouteReview")>=0)
        {
            screen=View.Game; Setup(1,true); StartShift(); startBannerUntil=0;
            simulation.selected.Add(simulation.orders[1]); simulation.selected.Add(simulation.orders[2]); simulation.riderIndex=1;
            yield return Frame("route-before");
            Debug.Log($"ROUTE_PIN {reorderPin.center.x:0} {reorderPin.center.y:0}");
            float timeout=Time.realtimeSinceStartup+60;
            while(!simulation.reversed && Time.realtimeSinceStartup<timeout) yield return null;
            if(!simulation.reversed || simulation.selected.Count!=2) { Debug.LogError("Route pin failed to reorder."); Application.Quit(1); yield break; }
            yield return Frame("route-after");
            while(simulation.selected.Count>0 && Time.realtimeSinceStartup<timeout) yield return null;
            simulation.Advance(9.1f);
            bool passed=simulation.orders[2].state==2 && simulation.orders[1].state==1 && simulation.orders[2].deliveredAt==9;
            Debug.Log("ROUTE_POINTER_PASS "+passed); Application.Quit(passed?0:1); yield break;
        }
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-campusPointerReview")>=0)
        {
            screen=View.Game; Setup(2); StartShift(); startBannerUntil=0;
            float timeout=Time.realtimeSinceStartup+90;
            var courier=simulation.riders[2];
            var marker=MapToScreen(simulation.Marker(courier));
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
            simulation.Advance(courier.arrival+.01f);
            if(courier.node!=0 || courier.route.Count!=0 || simulation.baseRevenue!=0)
            { Debug.LogError("Staging pointer review failed."); Application.Quit(1); yield break; }
            Debug.Log("FORECAST_AND_STAGING_POINTER_PASS"); Application.Quit(0); yield break;
        }
        screen=View.Game; Setup(0); StartShift();
        simulation.ReferenceDispatch(5,1,false,1,2); startBannerUntil=0;
        simulation.Advance(5.1f); yield return Frame("double-pickup");
        simulation.Advance(14.1f);
        if(simulation.receipts.Count!=2 || simulation.baseRevenue!=10 || simulation.receipts[0].deliveredAt!=simulation.receipts[1].deliveredAt)
            throw new System.Exception("Simultaneous delivery lost a receipt.");
        yield return Frame("double-delivery");
        Setup(0); screen=View.Title;
        yield return Frame("00-menu");
        OpenSettings(); yield return Frame("settings"); CloseSettings();
        screen=View.Challenges;
        yield return Frame("special-dispatches");
        screen=View.Game; Setup(1,true); StartShift();
        simulation.selected.Add(simulation.orders[1]); simulation.selected.Add(simulation.orders[2]); simulation.riderIndex=1; simulation.reversed=true;
        yield return Frame("exam-lunch-preview");
        screen=View.HowTo;
        yield return Frame("04-help");
        screen=View.Game;
        for (int i=0; i<3; i++)
        {
            Setup(i); StartShift(); startBannerUntil = 0;
            openStop = i==2 ? 2 : 0;
            yield return Frame("L" + (i+1) + "-01-orders");
            if (i<2) simulation.ReferenceDispatch(5,0,false,3);
            else simulation.ReferenceDispatch(5,2,false,1);
            if (i<2) { simulation.Advance(6); simulation.selected.Add(simulation.orders[0]); simulation.selected.Add(simulation.orders[1]); simulation.riderIndex=1; }
            else { simulation.Advance(15); simulation.selected.Add(simulation.orders[1]); simulation.riderIndex=0; }
            openStop=-1;
            yield return Frame("L" + (i+1) + "-02-preview");
            simulation.Confirm(simulation.riders[simulation.riderIndex],simulation.Plan(simulation.riders[simulation.riderIndex]));
            simulation.Advance(i==2?19:10);
            yield return Frame("L" + (i+1) + "-03-route");
            if (i==0)
            {
                simulation.ToggleFocus();
                float reserve=simulation.focusLeft;
                var position=simulation.Marker(simulation.riders[0]);
                OnApplicationFocus(false);
                OnApplicationFocus(true);
                if(!paused || !autoPaused) throw new System.Exception("Lost focus did not keep the shift paused.");
                RequestDeparture(simulation.level,true);
                yield return Frame("leave-confirmation");
                KeepShift();
                if(!paused || screen!=View.Game || !simulation.running) throw new System.Exception("Cancel lost the live shift.");
                yield return Frame("01-pause");
                captureActive=false;
                float frozen=simulation.clock;
                for (int tick=0;tick<10;tick++) yield return null;
                if(simulation.clock!=frozen || simulation.Marker(simulation.riders[0])!=position || reserve!=simulation.focusLeft) throw new System.Exception("Paused dispatch state advanced.");
                SetPaused(false);
                if(paused || autoPaused || replacementShift>=0 || !simulation.focusActive) throw new System.Exception("Resume lost focus state.");
                for(int tick=0;tick<5;tick++) yield return null;
                if(simulation.clock<=frozen || simulation.focusLeft>=reserve) throw new System.Exception("Resumed shift did not advance.");
                captureActive=true;
                simulation.Advance(simulation.limits[i]);
                yield return Frame("02-settlement");
            }
        }
        simulation.VerifyReferenceShifts();
        yield return Frame("03-cleared");
        Debug.Log("CAMPUS_CAPTURE_COMPLETE");
        Application.Quit(0);
    }
}
#endif
