#if CAMPUS_CAPTURE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class Dispatch
{
    string captureFolder;
    RectTransform captureHover;

    IEnumerator Frame(string name)
    {
        // Wait for scene changes, a layout pass and the staggered star animation.
        for(int i=0;i<5;i++) yield return null;
        if(simulation.finished && screen==View.Game) yield return new WaitForSecondsRealtime(.55f);
        yield return new WaitForEndOfFrame();
        if(screen==View.Game && simulation.running && !simulation.finished && !paused && !PresentedDraft)
            CheckMapUI(name);
        if(name=="title" || name=="level1-start" || name=="level1-dispatch" ||
            name=="slingshot" || name=="level3-forecast") CheckCouriers(name);
        var frame=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(captureFolder,name+".png"),frame.EncodeToPNG());
        Destroy(frame);
        Debug.Log("CAPTURE "+name+" "+Screen.width+"x"+Screen.height);
        foreach(var label in page.GetComponentsInChildren<TMPro.TextMeshProUGUI>())
            if(label.isTextOverflowing || label.isTextTruncated)
                throw new InvalidOperationException("Text overflow in "+name+": "+label.text);
    }

    // Export the assembled daytime scene at one original plan texel per
    // screen pixel. Screen-space overlays are outside this camera pass.
    void CampusPlan()
    {
        const int width=1448,height=1086;
        var cam=world.GetComponent<Camera>();
        var previous=cam.targetTexture;
        var active=RenderTexture.active;
        var position=cam.transform.position;
        var size=cam.orthographicSize;
        var actors=new List<SpriteRenderer>();
        foreach(var sprite in world.terrain.GetComponentsInChildren<SpriteRenderer>())
            if(sprite.name=="Campus walker" || sprite.GetComponentInParent<Animator>()) actors.Add(sprite);
        actors.AddRange(world.ridersRoot.GetComponentsInChildren<SpriteRenderer>());
        actors.RemoveAll(sprite=>sprite.forceRenderingOff);
        var target=RenderTexture.GetTemporary(width,height,24);
        var frame=new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            foreach(var sprite in actors) sprite.forceRenderingOff=true;
            cam.targetTexture=target;
            cam.transform.position=(Vector3)CampusGridMapper.Plan(width*.5f,height*.5f)+Vector3.back*10;
            cam.orthographicSize=height/42f;
            cam.aspect=(width/18f)/(height/21f);
            cam.Render();
            RenderTexture.active=target;
            frame.ReadPixels(new Rect(0,0,width,height),0,0);
            frame.Apply();
            Color lake=frame.GetPixel(850,height-560);
            Color roof=frame.GetPixel(1115,height-225);
            if(lake.b<=lake.r || roof.r<=roof.b || (lake-roof).maxColorComponent<.12f)
                throw new InvalidOperationException("Missing daytime campus layers in camera capture.");
            File.WriteAllBytes(Path.Combine(captureFolder,"campus-plan.png"),frame.EncodeToPNG());
            Debug.Log($"CAPTURE campus-plan {width}x{height}");
        }
        finally
        {
            foreach(var sprite in actors) sprite.forceRenderingOff=false;
            cam.targetTexture=previous;
            cam.transform.position=position;
            cam.orthographicSize=size;
            cam.ResetAspect();
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(target);
            Destroy(frame);
        }
    }

    void CheckCouriers(string name)
    {
        bool title=name=="title";
        var units=world.ridersRoot.GetComponentsInChildren<SpriteRenderer>();
        if(units.Length!=(title?3:simulation.riders.Length))
            throw new InvalidOperationException("Missing or multipart courier in "+name);
        for(int i=0;i<units.Length;i++)
        {
            var unit=units[i];
            var sprite=Resources.Load<Sprite>("CampusArt/"+(title?unit.name:simulation.riders[i].art));
            var pos=Map(unit.bounds.center);
            if(!sprite || unit.sprite!=sprite || pos.x<(title?504:0) || pos.x>W || pos.y<0 || pos.y>H)
                throw new InvalidOperationException("Missing or off-screen courier in "+name);
            for(int j=0;j<i;j++)
                if(unit.bounds.Intersects(units[j].bounds)) throw new InvalidOperationException("Couriers overlap in "+name);
            if(!title && !Array.Exists(docks[i].GetComponentsInChildren<Image>(),img=>img.sprite==sprite && img.preserveAspect))
                throw new InvalidOperationException("Incorrect portrait in "+name);
        }
    }

    void CheckMapUI(string name)
    {
        var roofs=new List<Rect>();
        for(int i=0;i<simulation.names.Length;i++)
        {
            if(simulation.names[i]=="Junction") continue;
            string code=Code(i);
            var tag=(RectTransform)page.Find("Roof "+code);
            int count=FullMap?Array.FindAll(simulation.orders,o=>o.pickup==i && Pending(o)).Length:0;
            string expected=count>0?$"{code} · {count}":code;
            if(!tag || tag.GetComponentInChildren<TMPro.TMP_Text>().text!=expected)
                throw new InvalidOperationException($"Missing roof label {expected} in {name}");
            var bounds=Centered(Center(tag),tag.rect.width,tag.rect.height);
            if(roofs.Exists(other=>other.Overlaps(bounds)))
                throw new InvalidOperationException($"Overlapping roof label {code} in {name}");
            roofs.Add(bounds);
        }
        var visible=new List<Rect>();
        foreach(var pair in bubbles)
        {
            if(!Pending(pair.Key)) continue;
            var card=pair.Value;
            var box=Centered(Center(card),card.rect.width*card.localScale.x,card.rect.height*card.localScale.y);
            if(box.xMin<0 || box.yMin<105 || box.xMax>W || box.yMax>H-114 || visible.Exists(r=>r.Overlaps(box)))
                throw new InvalidOperationException("Clipped or overlapping order in "+name);
            for(int i=0;i<simulation.names.Length;i++)
                if(simulation.names[i]!="Junction" && box.Overlaps(RoofClearance(i)))
                    throw new InvalidOperationException("Order covers "+Code(i)+" in "+name);
            visible.Add(box);
        }
        if(GuideStep>0)
        {
            if(!guideCard || !guideCard.gameObject.activeInHierarchy)
                throw new InvalidOperationException("Missing interactive guide in "+name);
            var box=Centered(Center(guideCard),guideCard.rect.width,guideCard.rect.height);
            if(box.xMin<0 || box.xMax>W || box.yMin<105 || box.yMax>H-121 ||
                roofs.Exists(r=>r.Overlaps(box)) || visible.Exists(r=>r.Overlaps(box)) ||
                box.Overlaps(Centered(Center(dispatchStrip),StripWidth,54)) ||
                docks.Exists(d=>box.Overlaps(Centered(Center(d),d.rect.width*d.localScale.x,d.rect.height*d.localScale.y))))
                throw new InvalidOperationException("Guide obscures map UI in "+name);
            foreach(var text in guideCard.GetComponentsInChildren<TMPro.TMP_Text>())
                if(!text.enableWordWrapping) throw new InvalidOperationException("Guide wrapping disabled in "+name);
        }
    }

    void Tap(Vector2 point)
    {
        PointerDown(point);
        TrackPointer(point,true);
    }

    void TapOrder(int index)
    {
        var order=simulation.orders[index];
        var point=Center(bubbles[order]);
        int before=simulation.selected.Count;
        bool removing=simulation.selected.Contains(order);
        PointerDown(point);
        if(pendingBubble!=order || stroke!=null || simulation.selected.Count!=before)
            throw new InvalidOperationException("Bubble press changed the existing selection.");
        TrackPointer(point+Vector2.right*9,true);
        if(stroke!=null || order.state!=0 || simulation.selected.Count!=before+(removing?-1:1) ||
            simulation.selected.Contains(order)==removing)
            throw new InvalidOperationException("Click did not toggle exactly one pending order.");
    }

    void ClickControl(string caption)
    {
        var button=Array.Find(page.GetComponentsInChildren<Button>(),b=>b.name==caption);
        if(!button || !button.IsInteractable()) throw new InvalidOperationException("Missing button "+caption);
        if(!button.GetComponentInChildren<TMPro.TMP_Text>().enableWordWrapping)
            throw new InvalidOperationException("Button wrapping disabled on "+caption);
        var click=new PointerEventData(EventSystem.current) {
            position=RectTransformUtility.WorldToScreenPoint(null,button.transform.position)
        };
        var hits=new List<RaycastResult>();
        EventSystem.current.RaycastAll(click,hits);
        if(hits.Count==0 || hits[0].gameObject!=button.gameObject)
            throw new InvalidOperationException("Blocked button "+caption);
        ExecuteEvents.Execute(button.gameObject,click,ExecuteEvents.pointerClickHandler);
    }

    IEnumerator GuideFrame(string name,int step)
    {
        if(GuideStep!=step) throw new InvalidOperationException("Unexpected guide step in "+name);
        yield return Frame(name);
        Localization.SetChinese(true,false);
        yield return Frame(name+"-zh");
        Localization.SetChinese(false,false);
        yield return null;
        yield return null;
    }

    IEnumerator VerifyTwoClicks(int index,string name)
    {
        Tap(Center(docks[index]));
        TapOrder(0);
        if(!manualRiderChoice || simulation.riderIndex!=index) throw new InvalidOperationException("First click changed rider");
        TapOrder(1);
        if(!manualRiderChoice || simulation.riderIndex!=index || !CanSend || simulation.firstDispatchDone)
            throw new InvalidOperationException("Second click changed rider or sent the pair");
        yield return Frame(name);
        ClickControl("Swap / R");
        if(!simulation.reversed) throw new InvalidOperationException("Swap failed");
        ClickControl("Send / Space");
        if(manualRiderChoice || Current.Load!=2 || simulation.selected.Count!=0 ||
            simulation.orders[0].courier!=Current.name || simulation.orders[1].courier!=Current.name)
            throw new InvalidOperationException("Two-click dispatch failed in "+name);
        Debug.Log("Verified two clicks and one send with "+Current.name+" in "+name);
    }

    IEnumerator RunReport()
    {
        captureActive=true;
        Application.runInBackground=true;
        captureFolder=Environment.GetEnvironmentVariable("CAMPUS_SHOTS")??"Builds/ReportScreenshots";
        var pending=new Stack<IEnumerator>();
        pending.Push(ReportScreens());
        while(pending.Count>0)
        {
            object wait;
            try
            {
                var step=pending.Peek();
                if(!step.MoveNext()) { pending.Pop(); continue; }
                wait=step.Current;
                if(wait is IEnumerator nested) { pending.Push(nested); continue; }
            }
            catch(Exception error)
            {
                Debug.LogException(error);
                Application.Quit(1);
                yield break;
            }
            yield return wait;
        }
        CaptureComplete();
        Application.Quit(0);
    }

    static void CaptureComplete() => Debug.Log("CAMPUS_CAPTURE_COMPLETE");

    IEnumerator ReportScreens()
    {
        Directory.CreateDirectory(captureFolder);
        Localization.SetChinese(false,false);
        yield return new WaitForSecondsRealtime(.8f);
        yield return Frame("title");
        CampusPlan();
        Localization.SetChinese(true,false);
        yield return Frame("title-zh");
        OpenSettings();
        yield return Frame("settings-zh");
        Localization.SetChinese(false,false);
        yield return Frame("settings");
        screen=View.Credits;
        yield return Frame("credits");
        screen=View.Logbook;
        yield return Frame("campaign");
        screen=View.Endless;
        yield return Frame("seed");
        screen=View.Challenges;
        yield return Frame("special");
        OpenHelp();
        yield return Frame("guide");
        Localization.SetChinese(true,false);
        yield return Frame("guide-zh");
        ClickControl(ReplayText);
        Localization.SetChinese(false,false);
        yield return GuideFrame("level1-guide",0);
        SetPaused(true);
        yield return Frame("pause");
        ClickControl(ReplayText);
        yield return Frame("reopened-guide");
        ClickControl(SkipText);
        yield return Frame("level1-skipped");
        if(!simulation.running || GuideStep>=0) throw new InvalidOperationException("Intro skip failed");
        var from=Center(bubbles[simulation.orders[2]]);
        PointerDown(from);
        TrackPointer(from+Vector2.right*10,false);
        if(stroke==null || !dragged || simulation.firstDispatchDone)
            throw new InvalidOperationException("Drag threshold did not start a preview");
        TrackPointer(from+Vector2.right*11,true);
        if(!simulation.firstDispatchDone) throw new InvalidOperationException("Bubble swipe failed");
        yield return Frame("level1-after-swipe");
        PointerDown(Center(docks[1]));
        TrackPointer(Center(bubbles[simulation.orders[0]]),false);
        TrackPointer(Center(bubbles[simulation.orders[1]]),true);
        if(Current.art!="cargo" || Current.Load!=2 || stroke!=null)
            throw new InvalidOperationException("Held rider swipe did not dispatch two orders.");
        Debug.Log("Verified pointer-down on Lulu, swipe through both D1 bubbles, and release.");
        RestartGuide();
        StartShift();
        yield return GuideFrame("level1-start",1);
        TapOrder(2);
        TapOrder(2);
        if(simulation.firstDispatchDone || simulation.selected.Count!=0)
            throw new InvalidOperationException("Toggle triggered an early dispatch");
        TapOrder(2);
        Tap(Center(docks[1]));
        if(simulation.selected.Count!=1 || Current.art!="cargo") throw new InvalidOperationException("Card lost order");
        Tap(Map(RiderPoint(0)+Vector2.up*CampusWorld.RiderLift));
        if(!manualRiderChoice || Current.art!="swift") throw new InvalidOperationException("Map selection failed");
        yield return GuideFrame("level1-naiwa",2);
        ClickControl("Clear");
        if(manualRiderChoice || GuideStep!=1) throw new InvalidOperationException("Clear failed");
        TapOrder(2);
        yield return null;
        yield return null;
        simulation.Advance(5);
        ClickControl("Send / Space");
        simulation.Advance(7);
        yield return GuideFrame("level1-batch",3);
        Tap(Center(docks[1]));
        TapOrder(0);
        Tap(Center(docks[0])+Vector2.right*130);
        if(Current.art!="cargo" || !manualRiderChoice) throw new InvalidOperationException("DASH changed rider");
        yield return GuideFrame("level1-one-selected",3);
        TapOrder(1);
        if(!manualRiderChoice || Current.art!="cargo") throw new InvalidOperationException("Lulu was replaced");
        yield return GuideFrame("level1-dispatch",4);
        ClickControl("Send / Space");
        if(Current.Load!=2 || GuideStep!=-1 || manualRiderChoice) throw new InvalidOperationException("Lulu pair not sent");
        Debug.Log("Verified bubble click, toggle, clear, map and card choice, swipe threshold, four guide steps and Lulu dispatch.");
        RestartGuide();
        StartShift();
        yield return Frame("level1-guide-replay");
        ClickControl(SkipText);
        if(GuideStep>=0 || !simulation.running) throw new InvalidOperationException("Map skip failed");
        RestartGuide();
        StartShift();
        simulation.ReferenceDispatch(5,0,false,3);
        Preview(1,0,1);
        overview=true;
        yield return new WaitForSecondsRealtime(.9f);
        yield return Frame("level1-overview");
        overview=false;
        yield return new WaitForSecondsRealtime(.9f);
        StartStroke(1,null,Center(docks[1]));
        Sweep(Center(bubbles[simulation.orders[0]]));
        Sweep(Center(bubbles[simulation.orders[1]]));
        Sweep(RoofPoint(2));
        if(simulation.selected.Count!=2) throw new InvalidOperationException("Swipe missed an order.");
        yield return Frame("slingshot");
        if(!stroke.Launch()) throw new InvalidOperationException("Swipe launch failed.");
        stroke=null;
        simulation.ReferenceDispatch(27,1,false,4,5);
        yield return new WaitForSecondsRealtime(.95f);
        simulation.Advance(36.02f);
        if(!Arcade.Fever) throw new InvalidOperationException("Missing golden rush.");
        yield return new WaitForSecondsRealtime(.17f);
        yield return Frame("fever");
        simulation.ReferenceDispatch(49,0,false,6);
        simulation.ReferenceDispatch(49,1,false,7,8);
        simulation.Advance(54.1f);
        if(!PresentedDraft) throw new InvalidOperationException("Missing perk draft.");
        yield return Frame("perks");
        ChoosePerk(0);
        FinishReportShift();
        yield return Frame("level1-result");

        Setup(1);
        StartShift();
        yield return Frame("level2-start");
        simulation.ReferenceDispatch(5,0,false,3);
        simulation.ReferenceDispatch(6,1,false,1,2);
        simulation.Advance(28);
        // Let the batch receipts and building pulse clear the courtyard.
        yield return new WaitForSecondsRealtime(.95f);
        yield return Frame("level2-crowd");
        overview=true;
        yield return new WaitForSecondsRealtime(.9f);
        yield return Frame("level2-overview");
        overview=false;
        yield return new WaitForSecondsRealtime(.9f);
        Preview(1,4,3);
        yield return Frame("level2-dispatch");
        simulation.selected.Clear();
        simulation.ReferenceDispatch(28,1,true,4,5);
        simulation.Advance(37.03f);
        yield return new WaitForSecondsRealtime(.95f);
        Dash(1);
        float before=simulation.comboTips;
        for(int tick=0;tick<19;tick++)
        {
            simulation.Advance(simulation.clock+.04f);
            yield return new WaitForFixedUpdate();
        }
        if(simulation.comboTips<=before) throw new InvalidOperationException("Player trigger did not scatter traffic.");
        Debug.Log("Verified OnTriggerEnter2D in the player, scatter tips RM"+(simulation.comboTips-before));
        yield return Frame("dash");
        simulation.ReferenceDispatch(55,0,false,7);
        simulation.ReferenceDispatch(56,1,false,6);
        FinishReportShift();
        yield return Frame("level2-result");

        Setup(2);
        StartShift();
        yield return Frame("level3-forecast");
        Localization.SetChinese(true,false);
        yield return Frame("level3-zh");
        Localization.SetChinese(false,false);
        simulation.Advance(12);
        yield return Frame("level3-two-available");
        yield return VerifyTwoClicks(2,"level3-feidudu");
        Setup(2);
        StartShift();
        yield return Frame("level3-restart");
        simulation.ReferenceDispatch(5,2,false,1);
        simulation.ReferenceDispatch(15,0,false,2);
        simulation.ReferenceDispatch(26,2,false,3);
        simulation.ReferenceDispatch(37,1,false,4);
        simulation.ReferenceDispatch(42,2,false,5);
        simulation.ReferenceDispatch(52,0,false,6);
        simulation.Advance(60);
        while(PresentedDraft) ChoosePerk(1);
        Preview(2,7);
        yield return new WaitForSecondsRealtime(.95f);
        yield return Frame("level3-bridge");
        if(!simulation.CrossingChoice(Current) || PresentedDraft || !HazardActive)
            throw new InvalidOperationException("Missing bridge preview");
        simulation.selected.Clear();
        simulation.ReferenceDispatch(60,2,false,8);
        simulation.ReferenceDispatch(60,1,false,7);
        simulation.ReferenceDispatch(78,0,false,9);
        simulation.ReferenceDispatch(91,2,false,10);
        FinishReportShift();
        yield return Frame("level3-result");
        Localization.SetChinese(true,false);
        yield return Frame("results-zh");
        Localization.SetChinese(false,false);
        BeginEndless(305);
        yield return Frame("endless-rush");
        yield return VerifyTwoClicks(2,"endless-feidudu");
        BeginEndless(305);
        yield return Frame("endless-restart");
        simulation.Advance(5.1f);
        yield return Frame("endless-wave");
        captureHover=bubbles[simulation.orders[0]];
        yield return Frame("endless-hover");
        captureHover=null;
        for(int i=0;i<3;i++) simulation.ReferenceDispatch(5.1f,i,false,i+1);
        simulation.Advance(simulation.limits[2]);
        if(!PresentedDraft || simulation.TotalRevenue<=0) throw new InvalidOperationException("Missing first wave revenue");
        ChoosePerk(0);
        simulation.Advance(simulation.limits[2]);
        if(!simulation.finished || simulation.endless.Wave!=2) throw new InvalidOperationException("Missing Endless results");
        yield return Frame("endless-result");
        Localization.SetChinese(true,false);
        yield return Frame("endless-result-zh");
        Localization.SetChinese(false,false);

        // Layout stress fixture, isolated in the capture build. Generate a
        // full 12-order wave and release every card before the first deadline.
        BeginEndless(305);
        for(int i=1;i<10;i++)
        {
            foreach(var order in simulation.orders) order.state=2;
            simulation.Advance(simulation.clock+.01f);
            if(!PresentedDraft) throw new InvalidOperationException("Missing wave draft");
            ChoosePerk(0);
        }
        simulation.Advance(25.1f);
        Refresh();
        yield return Frame("endless-layout-test");
        if(foodPositions.Count!=12) throw new InvalidOperationException("Expected twelve visible cards");
#if UNITY_STANDALONE && !UNITY_EDITOR
        Home();
        for(int i=0;i<5;i++) yield return null;
        var quit=Array.Find(page.GetComponentsInChildren<Button>(),button=>button.name==T("Quit"));
        if(!quit || !quit.IsInteractable()) throw new InvalidOperationException("Missing Quit button");
        var click=new PointerEventData(EventSystem.current) {
            position=RectTransformUtility.WorldToScreenPoint(null,quit.transform.position)
        };
        var hits=new List<RaycastResult>();
        EventSystem.current.RaycastAll(click,hits);
        if(hits.Count==0 || hits[0].gameObject!=quit.gameObject)
            throw new InvalidOperationException("Quit button is blocked");
        Debug.Log("Testing title screen Quit");
        Application.quitting+=CaptureComplete;
        ExecuteEvents.Execute(quit.gameObject,click,ExecuteEvents.pointerClickHandler);
        yield return new WaitForSecondsRealtime(2);
        Application.quitting-=CaptureComplete;
        throw new InvalidOperationException("Quit button did not close the player");
#endif
    }

    static Vector2 Center(RectTransform rect) => new Vector2(rect.anchoredPosition.x,-rect.anchoredPosition.y);

    void FinishReportShift()
    {
        simulation.Advance(simulation.limits[simulation.level]);
        if(!simulation.finished || simulation.EarnedStars()!=3 || Array.Exists(simulation.orders,o=>o.payout!=o.fee))
            throw new InvalidOperationException("Capture run did not deliver on time: "+simulation.ShiftName);
        Debug.Log($"Arcade {simulation.ShiftName} cleared, base RM{simulation.baseRevenue}, tips RM{simulation.comboTips}.");
    }

    void Preview(int rider,params int[] indices)
    {
        simulation.riderIndex=rider;
        foreach(int i in indices) simulation.selected.Add(simulation.orders[i]);
    }
}
#endif
