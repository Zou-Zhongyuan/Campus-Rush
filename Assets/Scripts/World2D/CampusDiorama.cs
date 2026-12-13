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
            float t=Mathf.PingPong((reduced?0:Time.time*.049f)+i*.376f,1);
            walker.position=i%4==0?new Vector3(-9,Mathf.Lerp(-9,2,t),0):
                new Vector3(Mathf.Lerp(-21,15,t),i%4==1?-9:i%4==2?3:2,0);
        }
    }
}
