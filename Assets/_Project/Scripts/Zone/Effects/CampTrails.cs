using DongHwa.Common;
using UnityEngine;

namespace DongHwa.Zone
{
    // A small reusable pool for splinters, leaf litter and step debris.
    sealed class CampTrails
    {
        readonly Player hero;
        readonly CampField field;
        readonly SpriteRenderer[] bits=new SpriteRenderer[80];
        readonly Vector2[] speeds=new Vector2[80];
        readonly float[] ttl=new float[80],turn=new float[80];
        readonly System.Random rng=new(431);
        int last;
        Vector2 previous;
        float step;
        bool left;
        float Rand(float lo,float hi)=>(float)rng.NextDouble()*(hi-lo)+lo;
        public CampTrails(Player player,CampField camp)
        {
            hero=player;
            field=camp;
            field.WoodHit+=Splinter;
            previous=player.transform.position;
        }
        void Spot(Vector2 p,Vector2 scale,float angle,Color tint,float life,Vector2 velocity)
        {
            int i=last++%bits.Length;
            var r=bits[i];
            if(!r)
            {
                bits[i]=r=new GameObject("Camp debris").AddComponent<SpriteRenderer>();
                r.sprite=hero.Fx.Pixel;
            }
            r.enabled=true;
            r.transform.position=p;
            r.transform.rotation=Quaternion.Euler(0,0,angle);
            r.transform.localScale=new Vector3(scale.x/r.sprite.bounds.size.x,scale.y/r.sprite.bounds.size.y,1);
            r.color=tint;
            ttl[i]=life;
            speeds[i]=velocity;
            turn[i]=velocity==Vector2.zero?0:Rand(-315,315);
            r.sortingOrder=velocity==Vector2.zero?-8050:930;
        }
        void Splinter(CampProp p,int force)
        {
            GameSound.Play(p.Broken ? "Chop" : "Kick",p.Broken?.74f:.34f,p.Broken?.59f:.78f);
            int n=p.Broken ? 14+force*3 : 5;
            for(int i=0;i<n;i++)
            {
                float side=Rand(-.47f,.47f);
                Vector2 position=p.Center+new Vector2(side*p.Size.x,.2f);
                var tint=i%2==0?new Color32(223,158,82,255):new Color32(134,77,46,255);
                Spot(position,new Vector2(Rand(.09f,.36f),.052f),i*67,tint,Rand(.26f,.57f),new Vector2(side*8,Rand(1,4.8f)));
            }
        }
        public void Draw()
        {
            float dt=Time.deltaTime;
            if (dt<=0) return;
            for(int i=0;i<bits.Length;i++)
            {
                var r=bits[i];
                if(!r || !r.enabled) continue;
                ttl[i]-=dt;
                if(ttl[i]<=0){r.enabled=false;continue;}
                if(speeds[i]!=Vector2.zero)
                {
                    speeds[i].y-=14*dt;
                    r.transform.position+=(Vector3)(speeds[i]*dt);
                    r.transform.Rotate(0,0,turn[i]*dt);
                }
                if(ttl[i]<.19f)
                {
                    var c=r.color;
                    c.a=Mathf.Min(c.a,ttl[i]*5);
                    r.color=c;
                }
            }
            Vector2 p=hero.transform.position,delta=p-previous;
            previous=p;
            if(hero.Dead || field.Paused || delta.sqrMagnitude<.000001f) return;
            step+=delta.magnitude;
            if(step<.72f) return;
            step%=.72f;
            left=!left;
            var d=delta.normalized;
            var mark=p+Vector2.Perpendicular(d)*(left?.135f:-.135f);
            Spot(mark,new Vector2(.108f,.052f),Rand(0,180),new Color32(180,107,54,175),.28f,-d*1.24f+Vector2.up*1.98f);
            if(hero.State==Player.ActionState.Free)
                GameSound.Play("Step",.084f,left?.95f:1.05f);
        }
        public void Dispose()
        {
            field.WoodHit-=Splinter;
            foreach(var r in bits) if(r) Object.Destroy(r.gameObject);
        }
    }
}
