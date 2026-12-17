using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Compile the game's actual DispatchKeys and EndlessController against a
// deterministic keyboard. The scene, audio and route planner stay in Unity.
namespace UnityEngine
{
    public enum KeyCode
    {
        Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, Alpha0, Minus, Equals,
        Keypad1, Keypad2, Keypad3, Keypad4, Keypad5, Keypad6, Keypad7, Keypad8, Keypad9, Keypad0,
        KeypadMinus, KeypadPlus, LeftShift, M, F, Tab, Q, R, Space
    }
    public static class Input
    {
        public static KeyCode key;
        public static bool GetKeyDown(KeyCode code) => code == key;
    }
    public static class Mathf
    {
        public static int Min(int a,int b) => Math.Min(a,b);
        public static int Max(int a,int b) => Math.Max(a,b);
    }
}

public sealed class DispatchSimulation
{
    public sealed class Order
    {
        public int pickup,drop,release,due,fee,state;
        public Order(int p,int d,int r,int t,int f)
        { pickup=p; drop=d; release=r; due=t; fee=f; }
    }
    public sealed class Rider
    {
        public readonly List<Order> route=new List<Order>();
        public float readyAt;
        public int Load => route.Count;
    }
    public Order[] orders;
    public readonly List<Order> selected=new List<Order>();
    public readonly Rider[] riders={new Rider()};
    public int riderIndex,level,clock;
    public bool reversed,southRoad;
    public void AutoSelectBestRider() { }
    public void ToggleFocus() => throw new NotSupportedException();
    public object Plan(Rider rider) => throw new NotSupportedException();
    public void Confirm(Rider rider,object plan) => throw new NotSupportedException();
}

public partial class Dispatch
{
    readonly DispatchSimulation simulation=new DispatchSimulation();
    DispatchSimulation.Rider Current => simulation.riders[0];
    bool overview;
    bool CanSend => false;
    void Dash(int index) => throw new NotSupportedException();
    void Play(string name,float volume) { }

    void Press(KeyCode key,params int[] expected)
    {
        Input.key=key;
        DispatchKeys();
        var indices=simulation.selected.Select(o=>Array.IndexOf(simulation.orders,o)+1);
        if(!indices.SequenceEqual(expected))
            throw new Exception($"Key {key} selected [{string.Join(",",indices)}] instead of [{string.Join(",",expected)}]");
    }

    void CheckWave(int seed)
    {
        var game=new EndlessController(seed);
        var canteens=new[]{0,2};
        for(int wave=1;wave<=15;wave++)
        {
            simulation.orders=game.Generate(canteens,5);
            if(simulation.orders.Length!=Math.Min(12,wave+2)) throw new Exception("Unexpected wave size");
            foreach(var o in simulation.orders)
                if(!canteens.Contains(o.pickup) || o.drop==o.pickup || o.drop==1 || o.due<=o.release)
                    throw new Exception($"Invalid order in wave {wave}");
        }
        simulation.clock=0;
        Press(KeyCode.Minus); // Order 11 is not available yet.
        simulation.clock=25;
        for(int i=0;i<12;i++)
        {
            Press((KeyCode)i,i+1);
            Press((KeyCode)(12+i)); // Toggle the same order off with its keypad counterpart.
        }
        Press(KeyCode.Minus,11);
        Press(KeyCode.Equals,11,12);
        Press(KeyCode.Alpha1,11,12);
        Press(KeyCode.KeypadMinus,12);
        Press(KeyCode.KeypadPlus);
        simulation.orders[11].state=1;
        Press(KeyCode.Equals); // An order already in transit cannot be selected again.
    }

    public static void Main()
    {
        foreach(int seed in new[]{0,42,2026}) new Dispatch().CheckWave(seed);
        Console.WriteLine("Verified 45 waves, 24 order keys, release times and two-order selection.");
    }
}
