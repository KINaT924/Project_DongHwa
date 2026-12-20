using UnityEngine;

namespace DongHwa.Zone
{
    // One distance field for the walkable forest, the visible bank and sight lines.
    public static class ForestRoutes
    {
        const int W=1184, H=666;
        static readonly byte[] clearance = Build();

        static byte[] Build()
        {
            var field=new byte[W*H];
            void Stamp(Vector2 p,float radius)
            {
                int r=Mathf.CeilToInt(radius+17);
                for(int y=Mathf.Max(0,(int)p.y-r);y<=Mathf.Min(H-1,(int)p.y+r);y++)
                for(int x=Mathf.Max(0,(int)p.x-r);x<=Mathf.Min(W-1,(int)p.x+r);x++)
                {
                    float d=radius-Mathf.Sqrt((x-p.x)*(x-p.x)+(y-p.y)*(y-p.y));
                    int idx=(H-1-y)*W+x;
                    int value=Mathf.RoundToInt(64+d*4);
                    if (value>field[idx]) field[idx]=(byte)Mathf.Min(value,255);
                }
            }
            void Link(Vector2[] path,float radius)
            {
                for(int j=1;j<path.Length;j++)
                {
                    int steps=Mathf.CeilToInt(Vector2.Distance(path[j-1],path[j])/5);
                    for(int k=0;k<=steps;k++)
                    {
                        var p=Vector2.Lerp(path[j-1],path[j],(float)k/steps);
                        Stamp(p,radius+4*Mathf.Sin(p.x*.064f+p.y*.048f));
                    }
                }
            }
            Link(new Vector2[] {
                new(214,655),new(228,620),new(279,579),new(242,528),new(276,490),
                new(383,473),new(421,452),new(387,398),new(415,372),new(470,350),
                new(601,333),new(624,316),new(605,284),new(683,258),new(805,266),
                new(851,249),new(841,219),new(918,207),new(970,182)
            },48);
            Stamp(new(266,618),61);
            Stamp(new(408,432),65);
            Stamp(new(599,312),58);
            Stamp(new(965,179),70);
            foreach(var trail in WoodlandMask.Trails) Link(trail,31);
            return field;
        }

        public static bool Inside(Vector2 p)
        {
            int x=(int)((p.x+40)*W/80),y=(int)((p.y+22.5f)*H/45);
            return x>=0 && x<W && y>=0 && y<H && clearance[y*W+x]>=64;
        }

        public static Texture2D Texture()
        {
            // Reuse three mossy boulders from the map at its own pixel density.
            // G selects the source, BA locate a texel within that boulder.
            var pixels=new Color32[W*H];
            for(int i=0;i<pixels.Length;i++) pixels[i].r=clearance[i];
            var random=new System.Random(823);
            for(int y=80;y<H;y+=4)
            for(int x=90;x<1040;x+=4)
            {
                int k=(H-1-y)*W+x;
                if(clearance[k]<45 || clearance[k]>62 || (x>884 && y<205)) continue;
                if(random.NextDouble()>.155 || pixels[k].g!=0) continue;
                int type=random.Next(3);
                int width=random.Next(12,25);
                int height=(int)(width*(type==0 ? .59f : .81f));
                int flip=random.Next(2)==1 ? -1 : 1;
                for(int j=-height*2;j<=height/2;j++)
                for(int i=-width;i<=width;i++)
                {
                    int dest=k-j*W+i;
                    if(dest<0 || dest>=pixels.Length) continue;
                    float u=(float)i/width,v=(float)(j+height)/height;
                    if (u*u+(v-1)*(v-1)*6<1 && pixels[dest].g==0) pixels[dest].g=20;
                    if(u*u+v*v>1.04f) continue;
                    pixels[dest].g=(byte)(70+type*80);
                    pixels[dest].b=(byte)(128+u*flip*124);
                    pixels[dest].a=(byte)(128+v*124);
                }
            }
            var map=new Texture2D(W,H,TextureFormat.RGBA32,false,true){wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear};
            map.SetPixels32(pixels);
            map.Apply(false,true);
            return map;
        }

        public static float Ray(Vector2 origin,Vector2 dir,float distance)
        {
            for(float t=.09f;t<distance;t+=.09f)
                if(!ForestMap.CanStand(origin+dir*t)) return t-.045f;
            return distance;
        }

        public static bool Clear(Vector2 from,Vector2 to)
        {
            Vector2 d=to-from;
            float n=d.magnitude;
            return n<.001f || Ray(from,d/n,n)>=n;
        }
    }

    // All pursuing wolves share one reverse breadth-first search. Refresh only when
    // the player enters another cell. A cell is 0.4 world units.
    sealed class PackRoutes
    {
        const int W=200,H=113;
        readonly int[] queue=new int[W*H], parent=new int[W*H];
        readonly bool[] open=new bool[W*H];
        readonly int[] steps={1,-1,W,-W};
        int goal=-1;
        static int Cell(Vector2 p) => Mathf.Clamp((int)((p.x+40)*2.5f),0,W-1)
            +W*Mathf.Clamp((int)((p.y+22.5f)*2.5f),0,H-1);
        static Vector2 Center(int i)=>new((i%W+.5f)*.4f-40,(i/W+.5f)*.4f-22.5f);

        public PackRoutes()
        {
            for(int i=0;i<open.Length;i++) open[i]=ForestMap.CanStand(Center(i));
        }

        int Nearest(Vector2 p)
        {
            int c=Cell(p);
            if(open[c]) return c;
            for(int j=-1;j<=1;j++)
            for(int i=-1;i<=1;i++)
            {
                int k=c+i+j*W;
                if(k>=0 && k<open.Length && open[k] && ForestRoutes.Clear(p,Center(k))) return k;
            }
            return -1;
        }

        public void Refresh(Vector2 p)
        {
            int c=Nearest(p);
            if(c==goal || c<0) return;
            goal=c;
            System.Array.Fill(parent,-1);
            parent[c]=queue[0]=c;
            int tail=1;
            for(int head=0;head<tail;head++)
            {
                int here=queue[head];
                foreach(int offset in steps)
                {
                    int next=here+offset;
                    if(next<0 || next>=parent.Length || !open[next] || parent[next]>=0) continue;
                    parent[next]=here;
                    queue[tail++]=next;
                }
            }
        }

        public Vector2 Direction(Vector2 p)
        {
            int c=Nearest(p);
            if(c<0 || parent[c]<0) return Vector2.zero;
            int next=parent[c];
            for(int i=0;i<4 && parent[next]!=next;i++)
            {
                int ahead=parent[next];
                if(!ForestRoutes.Clear(p,Center(ahead))) break;
                next=ahead;
            }
            return (Center(next)-p).normalized;
        }

        public bool Spawn(Vector2 camera,int sequence,out Vector2 position)
        {
            // Search only connected, off-camera cells with room for the entire sprite.
            int best=-1;
            float score=float.MaxValue;
            for(int i=0;i<parent.Length;i++)
            {
                if(parent[i]<0) continue;
                Vector2 p=Center(i), d=p-camera;
                if(Mathf.Abs(d.x)<11.6f && Mathf.Abs(d.y)<7.65f) continue;
                float value=(p-Center(goal)).sqrMagnitude;
                if(value>22*22) continue;
                value+=Mathf.Repeat((i+sequence*71)*.618034f,1)*60;
                if(value>=score) continue;
                bool free=true;
                foreach(var wolf in Enemy.Alive)
                    if(((Vector2)wolf.transform.position-p).sqrMagnitude<1.4f){free=false;break;}
                if(free){best=i;score=value;}
            }
            position=best<0?default:Center(best);
            return best>=0;
        }
    }
}
