using static DispatchSimulation;
using System;
using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    // Array indices match the displayed order numbers, including 12-order Endless waves.
    static readonly (KeyCode row, KeyCode pad)[] OrderKeys = {
        (KeyCode.Alpha1,KeyCode.Keypad1), (KeyCode.Alpha2,KeyCode.Keypad2),
        (KeyCode.Alpha3,KeyCode.Keypad3), (KeyCode.Alpha4,KeyCode.Keypad4),
        (KeyCode.Alpha5,KeyCode.Keypad5), (KeyCode.Alpha6,KeyCode.Keypad6),
        (KeyCode.Alpha7,KeyCode.Keypad7), (KeyCode.Alpha8,KeyCode.Keypad8),
        (KeyCode.Alpha9,KeyCode.Keypad9), (KeyCode.Alpha0,KeyCode.Keypad0),
        (KeyCode.Minus,KeyCode.KeypadMinus), (KeyCode.Equals,KeyCode.KeypadPlus)
    };
    static readonly Func<KeyCode,bool> KeyDown=Input.GetKeyDown;

    internal static bool OrderPressed(int index,Func<KeyCode,bool> pressed)
    {
        if(index<0 || index>=OrderKeys.Length) return false;
        var keys=OrderKeys[index];
        return pressed(keys.row) || pressed(keys.pad);
    }

    int pickupIndex=-1;
    bool Pending(Order o) => o.release<=simulation.clock && o.state==0;
    bool manualRiderChoice;

    void ChooseRider(int index)
    {
        simulation.riderIndex=index;
        manualRiderChoice=true;
    }

    void ClearSelection()
    {
        simulation.selected.Clear();
        manualRiderChoice=simulation.southRoad=simulation.reversed=false;
    }

    void ToggleOrder(Order order)
    {
        if(!Pending(order)) return;
        var selected=simulation.selected;
        if(!selected.Remove(order))
        {
            if(selected.Count>=2 || !simulation.riders.Any(r=>Fits(r,selected.Count+1))) return;
            selected.Add(order);
        }
        simulation.southRoad=simulation.reversed=false;
        if(selected.Count==0) manualRiderChoice=false;
        else if(!manualRiderChoice || !Fits(Current,selected.Count))
        {
            manualRiderChoice=false;
            simulation.AutoSelectBestRider();
        }
        Play("select",.65f);
    }
    void Send()
    {
        if(!CanSend) return;
        simulation.Confirm(Current,simulation.Plan(Current));
        Play("send",.8f);
    }
    void DispatchKeys()
    {
        if(Input.GetKeyDown(KeyCode.LeftShift))
        {
            int moving=Array.FindIndex(simulation.riders,r=>r.route.Count>0 && r.readyAt<=simulation.clock);
            Dash(Current.route.Count>0 && Current.readyAt<=simulation.clock || moving<0?simulation.riderIndex:moving);
        }
        if(Input.GetKeyDown(KeyCode.M)) overview=!overview;
        if(Input.GetKeyDown(KeyCode.F)) simulation.ToggleFocus();
        if(Input.GetKeyDown(KeyCode.Tab)) ChooseRider((simulation.riderIndex+1)%simulation.riders.Length);
        if(Input.GetKeyDown(KeyCode.Q))
        {
            var stops=simulation.orders.Where(Pending).Select(o=>o.pickup).Distinct().ToArray();
            if(stops.Length>0) pickupIndex=stops[(Array.IndexOf(stops,pickupIndex)+1)%stops.Length];
        }
        for(int i=0;i<simulation.orders.Length;i++)
            if(Pending(simulation.orders[i]) && OrderPressed(i,KeyDown))
                ToggleOrder(simulation.orders[i]);
        if(Input.GetKeyDown(KeyCode.R) && (simulation.selected.Count==2 || Current.Load>0 && simulation.level==2))
            simulation.reversed=!simulation.reversed;
        if(Input.GetKeyDown(KeyCode.Space)) Send();
    }
}
