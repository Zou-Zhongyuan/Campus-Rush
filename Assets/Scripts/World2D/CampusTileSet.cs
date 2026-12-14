using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// The stamp is a bottom-up array of real, shared 16 px Tile sub-assets.
// A transparent cell leaves the previous layer of paving or landscaping intact.
public sealed class CampusTileSet : ScriptableObject
{
    [Serializable]
    public class Stamp
    {
        public string name;
        public int width, height;
        public Tile[] cells;
        public Tile this[int x,int y] => cells[x+y*width];
    }

    public Stamp[] stamps;
    Dictionary<string,Stamp> index;
    public Stamp this[string key]
    {
        get
        {
            if(index==null)
            {
                index=new Dictionary<string,Stamp>();
                foreach(var stamp in stamps) index.Add(stamp.name,stamp);
            }
            return index[key];
        }
    }
    public void RefreshIndex() => index=null;
    void OnEnable() => RefreshIndex();
}
