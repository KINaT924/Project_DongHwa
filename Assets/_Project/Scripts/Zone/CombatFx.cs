using UnityEngine;

namespace DongHwa.Zone
{
    // 전투 중에는 새 오브젝트를 만들지 않고, 짧은 궤적과 불꽃을 같은 풀에서 재생한다.
    sealed class CombatFx
    {
        struct Stroke
        {
            public SpriteRenderer line;
            public Vector2 origin, velocity;
            public float start, duration, length, width;
            public Color tint;
        }

        readonly Stroke[] pool = new Stroke[80];
        readonly Transform root = new GameObject("Combat strokes").transform;
        readonly Sprite pixel;
        public Sprite Pixel => pixel;
        int cursor;

        public CombatFx()
        {
            pixel = Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            for (int i=0;i<pool.Length;i++)
            {
                var line = new GameObject("Streak").AddComponent<SpriteRenderer>();
                line.transform.SetParent(root,false);
                line.sprite = pixel;
                line.enabled = false;
                pool[i].line = line;
            }
        }

        void Emit(Vector2 p, Vector2 axis, Vector2 velocity, float length, float width, Color tint, float life, int order=3100)
        {
            ref var s = ref pool[cursor];
            cursor = (cursor+1)%pool.Length;
            s.origin=p;
            s.velocity=velocity;
            s.length=length;
            s.width=width;
            s.tint=tint;
            s.start=Time.time;
            s.duration=life;
            s.line.sortingOrder=order;
            s.line.transform.right=axis;
            s.line.enabled=true;
        }

        public void Draw()
        {
            foreach (var s in pool)
            {
                if (!s.line.enabled) continue;
                float u=(Time.time-s.start)/s.duration;
                if (u>=1) { s.line.enabled=false; continue; }
                var p=s.origin+s.velocity*(s.duration*u*(1-.48f*u));
                s.line.transform.position=p;
                s.line.transform.localScale=new Vector3(s.length*(1-u),s.width*(1-u*u),1);
                var tint=s.tint;
                tint.a*=1-u*u;
                s.line.color=tint;
            }
        }

        public void Burst(Vector2 point, Vector2 aim, bool heavy, bool hurt=false)
        {
            Vector2 center=point+Vector2.up*.63f;
            Color gold=hurt ? new Color(1,.18f,.11f) : new Color(1,.63f,.17f);
            float scale=heavy ? 1.48f : 1;
            for (int i=0;i<(heavy?16:10);i++)
            {
                Vector2 ray=Quaternion.Euler(0,0,137.5f*i+19)*aim;
                Emit(center+ray*.08f,ray,(ray*(4+i%5)+aim*3)*scale,(i%3==0?.57f:.26f)*scale,
                    i%3==0?.065f:.038f,i%3==0?Color.white:gold,.115f+i%4*.032f);
            }
        }

        // A narrow, tapered after-cut follows the completed displacement.
        public void Cut(Vector2 start,Vector2 end,Vector2 aim,int step)
        {
            if(step>1)
            {
                Vector2 center=end+Vector2.up*.58f;
                var tangent=Vector2.Perpendicular(aim);
                if(step==5)
                {
                    Emit(center+aim*1.1f,aim,aim*1.35f,1.78f,.14f,new Color(.38f,.89f,1),.13f);
                    Emit(center+aim*1.1f,aim,aim*1.35f,1.96f,.052f,Color.white,.095f);
                    for(int side=-1;side<=1;side+=2)
                        Emit(center+aim*.86f+tangent*(side*.16f),aim,aim*3+tangent*side,.84f,.027f,Color.white,.105f);
                    return;
                }
                // Steps 2–4 carry their moving arcs in the animation itself.
                return;
            }
            Vector2 normal=Vector2.Perpendicular(aim);
            Vector2 origin=start+Vector2.up*.48f-normal*.14f;
            float span=Vector2.Distance(start,end);
            float tipOffset=Mathf.Lerp(.9f,-.35f,Mathf.Clamp01(span/1.6f));
            Vector2 path=end+Vector2.up*.46f+aim*tipOffset+normal*.09f-origin;
            float length=path.magnitude;
            var tint=new Color(.45f,.93f,.94f,.65f);
            for(int i=0;i<9;i++)
            {
                float u=(i+.5f)/9;
                float width=Mathf.Sin(u*Mathf.PI)*.056f;
                var point=origin+path*u;
                Emit(point,path,-normal*.68f,length*.16f,width,tint,.125f,-6500);
                Emit(point,path,normal*.19f,length*.145f,width*.47f,Color.white,.092f,-6500);
            }
            for(int i=0;i<4;i++)
            {
                var offset=normal*((i%2==0?1:-1)*(.06f+.05f*i));
                Emit(origin+path*(.18f+i*.15f)+offset,aim,offset*2-aim*1.8f,
                    length*.25f,.024f,tint,.105f+.015f*i,-6500);
            }
        }

        public void CutImpact(Vector2 point,Vector2 aim,int step)
        {
            var center=point+Vector2.up*.55f;
            Vector2 edge=Quaternion.Euler(0,0,step%2==0 ? -38 : 38)*aim;
            float size=step==DaggerCombo.Count ? 1.25f : 1;
            Emit(center,edge,Vector2.zero,1.4f*size,.045f,Color.white,.088f);
            for(int i=-2;i<=2;i++)
            {
                Vector2 ray=Quaternion.Euler(0,0,14*i)*edge;
                var velocity=ray*(i%2==0 ? 1 : -1);
                Emit(center+velocity*.12f,ray,velocity*(6+i)*size,.24f*size,.035f,
                    i==0?Color.white:new Color(1,.65f,.35f),.135f);
            }
        }

        public void Dust(Vector2 point, Vector2 aim)
        {
            for (int i=-3;i<=3;i++)
            {
                Vector2 v=Quaternion.Euler(0,0,i*23f)*aim;
                Emit(point+v*.18f,v,v*(3+Mathf.Abs(i)),.22f,.085f,
                    new Color(1,.69f,.35f,.68f),.22f+.03f*i,-7000);
            }
        }

        public void Sweep(Vector2 p, Vector2 aim, float radius, float arc)
        {
            for (int i=0;i<32;i++)
            {
                float u=i/31f;
                Vector2 ray=Quaternion.Euler(0,0,arc*(u-.5f))*aim;
                var tangent=Vector2.Perpendicular(ray);
                float size=radius*arc*Mathf.Deg2Rad/30;
                float width=Mathf.Sin(u*Mathf.PI);
                var center=p+Vector2.up*.6f;
                Emit(center+ray*(radius-.1f),tangent,ray*.6f,size*1.4f,.23f*width,new Color(1,.14f,.08f,.78f),.2f);
                Emit(center+ray*radius,tangent,ray*.6f,size*1.55f,.075f*width,new Color(1,.93f,.67f),.14f);
            }
        }

        public void Clear()
        {
            foreach (var s in pool) if (s.line) s.line.enabled=false;
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
            Object.Destroy(pixel);
        }
    }
}
