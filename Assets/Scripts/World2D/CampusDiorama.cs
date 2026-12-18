using UnityEngine;

public sealed partial class CampusWorld
{
    DispatchSimulation demo;
    readonly Transform[] walkers=new Transform[12];

    internal void Diorama(bool reduced)
    {
        if(demo==null || demo.finished)
        {
            demo=new DispatchSimulation();
            demo.Setup(2);
            CampusGridMapper.Apply(demo);
            // Start all three couriers inside the title camera's lakeside view.
            demo.riders[0].node=7;
            demo.riders[1].node=6;
            demo.riders[2].node=4;
            demo.running=true;
        }
        if(!reduced)
        {
            demo.Advance(demo.clock+Time.deltaTime*2);
            foreach(var rider in demo.riders)
            {
                if(rider.Load!=0) continue;
                var order=System.Array.Find(demo.orders,o=>o.release<=demo.clock && o.state==0);
                if(order==null) break;
                demo.selected.Add(order);
                demo.Confirm(rider,demo.Plan(rider));
            }
        }
        for(int i=0;i<demo.riders.Length;i++)
        {
            var rider=demo.riders[i];
            var pos=demo.Marker(rider);
            ShowRider(i,rider.art,pos,pos.x<rider.previousMapX,rider.route.Count,false,reduced);
            rider.previousMapX=pos.x;
        }
        for(int i=0;i<walkers.Length;i++)
        {
            if(!walkers[i])
            {
                var person=new GameObject("Campus walker").AddComponent<SpriteRenderer>();
                person.transform.SetParent(terrain.transform);
                person.sprite=terrain.city[i%2==0?108:120];
                person.sortingOrder=10;
                var anim=person.gameObject.AddComponent<Animator>();
                anim.runtimeAnimatorController=pedestrian;
                anim.SetFloat("Speed",1);
                walkers[i]=person.transform;
            }
            var walker=walkers[i];
            walker.GetComponent<Animator>().enabled=!reduced;
            int lanes=CampusGridMapper.Walks.Length,lane=i%lanes;
            int count=1+(walkers.Length-1-lane)/lanes;
            float phase=lane*.37f+(reduced?0:Time.time*.063f);
            float t=(i/lanes+.08f+Mathf.PingPong(phase+.23f,.84f))/count;
            var path=CampusGridMapper.Walks[lane];
            var feet=demo.RoadPosition(path,t,out _);
            walker.position=feet+Vector2.up*.45f;
        }
    }
}
