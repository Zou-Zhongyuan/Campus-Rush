using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static DispatchSimulation;

public sealed partial class CampusWorld
{
    readonly List<RoadObject> objects=new List<RoadObject>();
    readonly List<RoadContact> contacts=new List<RoadContact>();
    float nextCoffee=12;
    bool traffic;
    int wave;
    System.Random random;
    float[] trailTime=new float[3];

    internal void Traffic(DispatchSimulation sim,bool hazard,bool reduced,bool blocked,Action<Vector2,int> feedback)
    {
        if(random==null) random=new System.Random(sim.endless?.Seed??305+sim.level);
        for(int i=0;i<sim.riders.Length;i++)
        {
            var rider=sim.riders[i];
            if(contacts.Count==i)
            {
                var root=new GameObject("Rider sensor "+rider.name);
                root.transform.SetParent(ridersRoot);
                var body=root.AddComponent<Rigidbody2D>();
                body.bodyType=RigidbodyType2D.Kinematic;
                body.useFullKinematicContacts=true;
                var circle=root.AddComponent<CircleCollider2D>();
                circle.isTrigger=true;
                circle.radius=.55f;
                var contact=root.AddComponent<RoadContact>();
                contact.simulation=sim;
                contact.rider=rider;
                contact.feedback=feedback;
                units[i].transform.SetParent(root.transform,true);
                contacts.Add(contact);
            }
            var sensor=contacts[i];
            sensor.blocked=blocked;
            var visual=units[i].transform;
            Vector3 position=visual.position;
            sensor.GetComponent<Rigidbody2D>().position=sim.Marker(rider)+Vector2.up*.4f;
            visual.position=position;
            if(!blocked && !reduced && sim.clock<rider.dashUntil && sim.clock>=trailTime[i])
            {
                trailTime[i]=sim.clock+.045f;
                Burst(sim.Marker(rider)+Vector2.up*.42f,6,sim.arcade.Fever?Color.yellow:Color.cyan,1.5f);
            }
        }
        if(blocked) return;
        int currentWave=sim.endless?.Wave??0;
        if(currentWave!=wave)
        {
            foreach(var item in objects) if(item) Destroy(item.gameObject);
            objects.Clear();
            wave=currentWave;
            nextCoffee=12;
            traffic=false;
            Array.Clear(trailTime,0,trailTime.Length);
        }
        if(hazard && !traffic)
        {
            int[] edges=sim.level==1?new[]{102,201,203}:new[]{2202};
            foreach(int edge in edges)
                for(int i=0;i<6;i++)
                {
                    var item=Spawn(sim.level==2 && i%2==0?122:i%2==0?120:108,false,reduced);
                    item.route=sim.campusRoutes[edge];
                    item.offset=(i+.5f)/6;
                }
        }
        traffic=hazard;
        if(sim.clock>=nextCoffee || sim.arcade.Airdrops>0)
        {
            int count=Math.Max(sim.arcade.Airdrops,1);
            sim.arcade.Airdrops=0;
            nextCoffee=sim.clock+19;
            var edges=sim.campusRoutes.Where(pair=>pair.Key/100<pair.Key%100).OrderBy(_=>random.Next());
            var points=new List<Vector2>();
            foreach(var edge in edges)
            {
                var p=sim.RoadPosition(edge.Value,.5f,out _)+Vector2.up*.4f;
                if(points.Any(old=>Vector2.Distance(old,p)<1.6f)) continue;
                points.Add(p);
                Spawn(0,true,reduced).body.position=p;
                if(points.Count>=count) break;
            }
        }
        objects.RemoveAll(o=>!o);
        foreach(var item in objects)
        {
            if(item.spent) continue;
            item.reduced=reduced;
            if(item.coffee)
            {
                float scale=reduced?1.1f:1.2f+.13f*Mathf.Sin(Time.time*6);
                item.sprite.transform.localScale=Vector3.one*scale;
            }
            else if(!hazard) Destroy(item.gameObject);
            else
            {
                float t=item.offset+(reduced?0:.055f*Mathf.Sin(sim.clock+item.offset*9));
                item.body.position=sim.RoadPosition(item.route,t,out _)+Vector2.up*.45f;
            }
        }
    }

    RoadObject Spawn(int index,bool coffee,bool reduced)
    {
        var obj=new GameObject(coffee?"Golden espresso":"Campus traffic");
        obj.transform.SetParent(ridersRoot);
        var item=obj.AddComponent<RoadObject>();
        item.coffee=coffee;
        item.reduced=reduced;
        item.body=obj.AddComponent<Rigidbody2D>();
        item.body.bodyType=RigidbodyType2D.Kinematic;
        item.body.useFullKinematicContacts=true;
        item.body.gravityScale=0;
        obj.AddComponent<CircleCollider2D>().radius=.48f;
        // Keep the two-tile car centered over the physical bridge lane.
        var art=obj;
        if(!coffee && index==122)
        {
            art=new GameObject("Car");
            art.transform.SetParent(obj.transform,false);
            art.transform.localPosition=Vector3.left*.5f;
        }
        item.sprite=art.AddComponent<SpriteRenderer>();
        item.sprite.sortingOrder=10;
        item.sprite.sprite=coffee?Resources.Load<Sprite>("UiArt/coffee"):terrain.city[index];
        if(coffee || index==122)
        {
            var extra=new GameObject("Detail").AddComponent<SpriteRenderer>();
            extra.transform.SetParent(item.sprite.transform,false);
            extra.sprite=coffee?Resources.Load<Sprite>("UiArt/ring"):terrain.city[123];
            extra.transform.localPosition=coffee?Vector3.zero:Vector3.right;
            extra.sortingOrder=10;
            if(coffee)
            {
                extra.transform.localScale=Vector3.one*.37f;
                extra.color=new Color(1,.8f,.18f);
            }
        }
        else if(!reduced)
        {
            var animator=obj.AddComponent<Animator>();
            animator.runtimeAnimatorController=pedestrian;
            animator.SetFloat("Speed",1);
        }
        objects.Add(item);
        return item;
    }
}
