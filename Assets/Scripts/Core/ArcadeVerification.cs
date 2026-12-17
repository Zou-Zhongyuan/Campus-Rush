#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static DispatchSimulation;

public static class ArcadeVerification
{
    static void Check(bool valid,string detail)
    {
        if(!valid) throw new InvalidOperationException("V3 arcade regression: "+detail);
    }
    static void Near(float actual,float expected,string detail) =>
        Check(Mathf.Abs(actual-expected)<.002f,$"{detail} expected {expected}, got {actual}");

    static DispatchSimulation Shift(int level)
    {
        var sim=new DispatchSimulation{arcadeMode=true};
        sim.Setup(level);
        CampusGridMapper.Apply(sim);
        sim.running=true;
        return sim;
    }

    public static void Run()
    {
        KeyboardOrders();
        Routes();
        Boosts();
        Rewards();
        Perks();
        Debug.Log("V3 verified slingshot routing, Turbo Dash, 2D overlap and scatter, espresso, Fever and six perks.");
    }

    static void KeyboardOrders()
    {
        var endless=new EndlessController(42);
        Order[] wave=null;
        for(int i=0;i<10;i++) wave=endless.Generate(new[]{0,2},5);
        Check(wave.Length==12,"full Endless wave");
        var row=new[]{KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Alpha3,KeyCode.Alpha4,KeyCode.Alpha5,
            KeyCode.Alpha6,KeyCode.Alpha7,KeyCode.Alpha8,KeyCode.Alpha9,KeyCode.Alpha0,KeyCode.Minus,KeyCode.Equals};
        for(int n=0;n<wave.Length;n++)
        {
            var pad=n==11?KeyCode.KeypadPlus:n==10?KeyCode.KeypadMinus:KeyCode.Keypad0+(n+1)%10;
            for(int i=0;i<wave.Length;i++)
            {
                Check(Dispatch.OrderPressed(i,k=>k==row[n])==(n==i),"number row "+(n+1));
                Check(Dispatch.OrderPressed(i,k=>k==pad)==(n==i),"keypad "+(n+1));
            }
        }
        Check(!Dispatch.OrderPressed(12,k=>true),"order out of range");
        Debug.Log("Verified keyboard and keypad mappings for all 12 Endless orders.");
    }

    static void Routes()
    {
        var sim=Shift(1);
        sim.Advance(28);
        var stroke=new Slingshot(sim,1);
        Check(stroke.Collect(sim.orders[3]) && stroke.Collect(sim.orders[4]) && !stroke.Collect(sim.orders[0]),"capacity");
        stroke.Visit(2);
        stroke.Visit(1);
        var lulu=sim.riders[1];
        var preview=sim.Estimates(lulu,sim.Plan(lulu)).ToArray();
        Near(preview[0].eta,37,"first stop");
        Near(preview[1].eta,53.95f,"return through dismissal");
        Check(stroke.Launch() && !stroke.Launch(),"single launch");
        sim.Advance(54);
        Near(sim.orders[3].deliveredAt,preview[1].eta,"ETA at delivery");
        var returning=sim.Marker(lulu);
        var redirect=new Slingshot(sim,1);
        Check(redirect.Collect(sim.orders[5]) && redirect.Launch(),"redirect");
        Near(Vector2.Distance(returning,sim.Marker(lulu)),0,"continuous redirect");
        var tap=new Slingshot(sim);
        Check(tap.Collect(sim.orders[6]) && tap.Launch(),"auto dispatch");
    }

    static void Boosts()
    {
        var sim=Shift(2);
        var rider=sim.riders[2];
        sim.ReferenceDispatch(60,2,false,8);
        sim.Advance(61);
        var p=sim.Marker(rider);
        Check(sim.arcade.Dash(rider) && !sim.arcade.Dash(rider),"Dash lock");
        Near(rider.readyAt,68,"cooldown");
        Near(rider.dashUntil,62.8f,"duration");
        Near(Vector2.Distance(sim.Marker(rider),p),0,"Dash does not teleport");
        float distance=sim.roads[2,22];
        sim.Advance(62);
        Near(sim.EdgeProgress(2,22,rider.speed,60,rider)*distance,rider.speed*(.45f+2.1f),"bridge immunity");
        CheckPhysics(sim,rider);
        Near(sim.arcade.Charge,25,"espresso charge");
        Near(rider.readyAt,62,"espresso reset");
        float predicted=rider.arrival;
        sim.Advance(predicted+.001f);
        Near(sim.orders[7].deliveredAt,predicted,"boosted ETA");
    }

    static void CheckPhysics(DispatchSimulation sim,Rider rider)
    {
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject Actor(string name)
            {
                var actor=new GameObject(name);
                SceneManager.MoveGameObjectToScene(actor,scene);
                actor.AddComponent<Rigidbody2D>().gravityScale=0;
                actor.AddComponent<CircleCollider2D>().radius=.5f;
                return actor;
            }
            var root=Actor("Courier");
            root.GetComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Kinematic;
            var trigger=root.GetComponent<CircleCollider2D>();
            trigger.isTrigger=true;
            var contact=root.AddComponent<RoadContact>();
            contact.rider=rider;
            contact.simulation=sim;
            foreach(bool pickup in new[]{false,true})
            {
                var other=Actor("Traffic");
                var col=other.GetComponent<CircleCollider2D>();
                var item=other.AddComponent<RoadObject>();
                item.body=other.GetComponent<Rigidbody2D>();
                item.body.position=Vector2.right*.5f;
                item.coffee=pickup;
                var physics=scene.GetPhysicsScene2D();
                Check(physics.Simulate(.02f),"isolated 2D step");
                // Edit mode does not dispatch MonoBehaviour trigger messages.
                Check(trigger.Distance(col).isOverlapped,"actual trigger overlap");
                contact.Resolve(col);
                contact.Resolve(col);
                physics.Simulate(.02f);
                Check(item.spent && item.body.velocity.magnitude>0 && !col.enabled,"one-shot impulse");
            }
            Near(sim.comboTips,1,"single scatter reward");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    static void Rewards()
    {
        var sim=Shift(0);
        sim.ReferenceDispatch(5,0,false,3);
        sim.ReferenceDispatch(6,1,false,1,2);
        sim.ReferenceDispatch(27,1,false,4,5);
        sim.Advance(36);
        Check(sim.arcade.Fever && sim.streak==5,"fifth on-time delivery");
        Near(sim.arcade.FeverEnd,46,"ten seconds");
        Near(sim.arcade.Cooldown,3.5f,"Fever cooldown");
        Near(sim.EdgeArrival(0,1,1,36,sim.riders[0]),36+3/1.55f,"Fever speed");
        var extra=new Order(0,2,0,39,5){payout=5,deliveredAt=37,tips=1};
        sim.arcade.Delivery(extra,sim.riders[0]);
        Near(extra.tips,8,"double combo and clutch");
        sim.Advance(46);
        Check(!sim.arcade.Fever,"Fever expiry");
        sim=Shift(0);
        sim.ReferenceDispatch(10,0,false,3);
        sim.Advance(20);
        Check(sim.orders[2].tips==3 && sim.arcade.Charge==30,"clutch");
        sim.ReferenceDispatch(30,0,false,1);
        sim.Advance(51);
        Check(sim.arcade.Charge==0 && sim.streak==0,"late order resets streak");
    }

    static void Perks()
    {
        var sim=Shift(1);
        var arcade=sim.arcade;
        var rider=sim.riders[0];
        arcade.Apply(Perk.Thermal);
        Check(rider.EffectiveCapacity==2 && sim.orders[0].due==34 && sim.orders[3].due==58,"thermal box");
        arcade.Apply(Perk.Airhorn);
        Near(arcade.Cooldown,4.2f,"airhorn");
        Check(arcade.ClearTip==2,"airhorn reward");
        arcade.Apply(Perk.Shortcut);
        Near(sim.EdgeArrival(1,2,1,28,sim.riders[1]),28+9/(1-.45f*.25f),"shortcut");
        Near(sim.EdgeArrival(1,2,1,0,rider,true),9/1.4f,"empty return");
        arcade.Apply(Perk.Motor);
        Near(sim.EdgeArrival(0,1,1,0,rider),6/1.22f,"motor");
        sim.ReferenceDispatch(0,0,false,1);
        Check(arcade.Dash(rider),"motor dash");
        Near(rider.dashUntil,2.4f,"upgraded duration");
        arcade.Apply(Perk.Espresso);
        arcade.Coffee(rider);
        Check(arcade.Airdrops==3 && arcade.Charge==30,"airdrop");
        arcade.Apply(Perk.Vip);
        sim.focusLeft=0;
        var order=new Order(0,1,0,10,6){payout=6,tips=3,deliveredAt=9};
        arcade.Delivery(order,rider);
        Near(order.tips,9,"VIP batch");
        Near(sim.focusLeft,3,"VIP focus");
        sim=Shift(0);
        sim.baseRevenue=42;
        sim.arcade.Delivery(order,sim.riders[0]);
        for(int i=0;i<2;i++)
        {
            Check(sim.arcade.Choices.Distinct().Count()==3,"three distinct perks");
            sim.arcade.Choose(i);
        }
        Check(sim.arcade.Choices==null,"two milestone drafts");
        sim=Shift(2);
        sim.StartEndless(305);
        foreach(var o in sim.orders) o.state=2;
        sim.Advance(1);
        Check(sim.endless.Wave==2 && sim.arcade.Choices.Length==3,"Endless draft");
        string cue=null;
        sim.Sound=(name,volume)=>cue=name;
        sim.Advance(sim.limits[2]);
        Check(sim.finished && cue=="win","Endless wave two settlement");
        sim=Shift(2);
        sim.StartEndless(305);
        sim.Sound=(name,volume)=>cue=name;
        sim.Advance(sim.limits[2]);
        Check(sim.finished && cue=="late","Endless wave one settlement");
    }
}
#endif
