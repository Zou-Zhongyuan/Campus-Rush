using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

// Direct references keep both editable Assets/Data files in the player build.
public sealed class ShiftData : ScriptableObject
{
    public TextAsset config, schedule;
    [Serializable] internal class Definition
    {
        public string id, name;
        public int limit, count;
        public int[] stars;
    }
    [Serializable] class Catalog { public Definition[] shifts = Array.Empty<Definition>(); }

    internal bool TryLoad(int level,bool special,string[] nodes,int[] canteens,out Definition definition,
        out DispatchSimulation.Order[] manifest)
    {
        definition=null; manifest=null;
        if(!config || !schedule) return false;
        Catalog catalog;
        try { catalog=JsonUtility.FromJson<Catalog>(config.text); }
        catch(ArgumentException) { return false; }
        string id=(special?"S":"")+(level+1);
        var matches=catalog?.shifts?.Where(s=>s!=null && s.id==id).ToArray();
        if(matches==null || matches.Length!=1) return false;
        var shift=matches[0];
        if(string.IsNullOrWhiteSpace(shift.name) || shift.count<=0 || shift.limit<=0 ||
            shift.stars?.Length!=3 || shift.stars[0]<=0 || shift.stars[0]>=shift.stars[1] || shift.stars[1]>=shift.stars[2]) return false;
        var orders=new List<DispatchSimulation.Order>();
        foreach(string line in schedule.text.Split('\n').Skip(1))
        {
            var row=line.Trim().Split(',');
            if(row[0]!=id) continue;
            if(row.Length!=7 || !int.TryParse(row[1],out int number) || number!=orders.Count+1 ||
                !int.TryParse(row[2],out int release) || !int.TryParse(row[5],out int fee) ||
                !int.TryParse(row[6],out int due) || release<0 || release>=due || due>shift.limit || fee<=0) return false;
            int pickup=Array.IndexOf(nodes,row[3]), drop=Array.IndexOf(nodes,row[4]);
            if(!canteens.Contains(pickup) || drop<0 || pickup==drop) return false;
            orders.Add(new DispatchSimulation.Order(pickup,drop,release,due,fee));
        }
        if(orders.Count!=shift.count || orders.Sum(o=>(long)o.fee)<shift.stars[2]) return false;
        definition=shift; manifest=orders.ToArray();
        return true;
    }
}
