using UnityEngine;
using static DispatchSimulation;

// Attached to the rider root, outside the animated sprite transform.
public sealed class RoadContact : MonoBehaviour
{
    internal Rider rider;
    internal DispatchSimulation simulation;
    internal System.Action<Vector2,int> feedback;
    internal bool blocked;

    void OnTriggerEnter2D(Collider2D other) => Resolve(other);
    void OnTriggerStay2D(Collider2D other) => Resolve(other);

    internal void Resolve(Collider2D other)
    {
        if(blocked || simulation==null || !simulation.running || !other.enabled) return;
        var item=other.GetComponent<RoadObject>();
        if(!item || item.spent) return;
        int tip=0;
        if(item.coffee) simulation.arcade.Coffee(rider);
        else
        {
            tip=simulation.arcade.Scatter(rider);
            if(tip==0) return;
        }
        item.Scatter();
        feedback?.Invoke(other.transform.position,tip);
    }
}
