using UnityEngine;

public sealed class RoadObject : MonoBehaviour
{
    internal bool coffee,spent,reduced;
    internal Vector2[] route;
    internal float offset;
    internal Rigidbody2D body;
    internal SpriteRenderer sprite;
    float age;

    internal void Scatter()
    {
        spent=true;
        GetComponent<Collider2D>().enabled=false;
        body.bodyType=RigidbodyType2D.Dynamic;
        body.gravityScale=0;
        Vector2 side=new Vector2(-transform.up.y,transform.up.x);
        if(route!=null)
        {
            Vector2 path=route[route.Length-1]-route[0];
            side=new Vector2(-path.y,path.x).normalized;
        }
        body.AddForce(side*(offset>.5f?1:-1)*(reduced?.55f:8),ForceMode2D.Impulse);
        if(!reduced) body.angularVelocity=310;
    }

    void Update()
    {
        if(!spent) return;
        age+=Time.deltaTime;
        sprite.color=new Color(1,1,1,1-age/.42f);
        if(age>=.42f) Destroy(gameObject);
    }
}
