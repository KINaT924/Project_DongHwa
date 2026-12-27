using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Zone
{
    public enum CampKind
    {
        Tree, Rock, Cart, Fence, Tent, Fire, Barrel,
        Marker, Altar, Standard, Pillar, Briar, Willow, Stump, Cairn, ShrineTree, Rune, Well, Wall, CacheBox, Den, Totem, Landmark, Stream, Arcade, Pennon, Tomb, Saint, HollowOak, RoseGate, Headstones
    }

    // Ground footprints only. The top of a tent must never block an attack.
    public sealed class CampProp
    {
        public readonly CampKind Kind;
        public readonly Vector2 Center, Size;
        internal readonly Rect Box;
        public bool Broken => Health <= 0;
        public bool Fragile => Kind is CampKind.Barrel or CampKind.Fence or CampKind.CacheBox or CampKind.Den or CampKind.Totem;
        public float Health { get; internal set; }

        internal CampProp(CampKind kind,float x,float y,float w,float h)
        {
            Kind=kind;
            Center=new Vector2(x,y);
            Size=new Vector2(w,h);
            Box=new Rect(Center-Size*.5f,Size);
            Health=kind==CampKind.Fence ? 32 : kind==CampKind.Barrel ? 18 :
                kind==CampKind.CacheBox ? 1 : kind==CampKind.Den ? 46 : kind==CampKind.Totem ? 29 : float.PositiveInfinity;
        }
    }

    // One instance per fight. No global navigation, collision or reward state.
    public sealed partial class CampField
    {
        public static readonly Rect Bounds=new(-14,-7.5f,28,15);
        public bool Woods { get; }
        public bool Royal => Woods && Kind==RoomKind.Crown;
        public CampProp GrowthBox { get; private set; }
        public int PursuitSize { get; }
        internal RoomKind Kind { get; }
        internal int Variant { get; }
        public CampField() => props=CampProps();
        public CampField(CampObstacle[] obstacles)
        {
            props=Array.ConvertAll(obstacles,obstacle=>obstacle.CreateProp());
        }
        public CampField(int seed,RoomKind kind,int roomIndex)
        {
            Woods=true;
            Kind=kind;
            Variant=unchecked((seed*397)^(roomIndex*131)) & int.MaxValue;
            props=WoodProps();
            PursuitSize=GrowthBox==null ? 0 : WoodsPursuit.Roll(seed,roomIndex);
        }
        public bool AimAssist { get; set; }=true;
        public bool Flashes { get; set; }=true;
        public bool Paused { get; set; }
        public Camera View { get; set; }
        public event Action<CampProp,int> WoodHit;
        public event Action<Unit,float,Vector2> Wounded;
        internal void Hit(Unit who,float loss,Vector2 direction) => Wounded?.Invoke(who,loss,direction);
        public IReadOnlyList<CampProp> Props => props;

        CampProp[] props;
        static CampProp[] CampProps() => new CampProp[] {
            new(CampKind.Cart,-5,1,3.15f,1.28f),
            new(CampKind.Fence,4,-2,3,.5f),
            new(CampKind.Rock,5.4f,3.3f,2,1.5f),
            new(CampKind.Tent,-10,4.5f,4,2),
            new(CampKind.Fire,-8,-4,1.25f,.85f),
            new(CampKind.Tent,9.5f,0,3.6f,1.8f),
            new(CampKind.Barrel,7.35f,-.8f,.8f,.76f),
            new(CampKind.Barrel,-6.1f,-.35f,.8f,.72f),
            new(CampKind.Tree,-11.6f,-.75f,1.35f,1.1f),
            new(CampKind.Fence,-3.7f,-4.15f,2.6f,.45f),
            new(CampKind.Tree,8.95f,-5.05f,1.15f,.85f),
            new(CampKind.Rock,-.95f,5.75f,1.95f,1),
            new(CampKind.Tree,10.6f,5.3f,1.32f,1.1f),
            new(CampKind.Barrel,-7.43f,4.1f,.86f,.72f)
        };

        public bool InView(Vector2 pos,float margin=.5f)
        {
            if (!View) return true;
            Vector2 d=pos-(Vector2)View.transform.position;
            return Mathf.Abs(d.x)<View.orthographicSize*View.aspect-margin &&
                   Mathf.Abs(d.y)<View.orthographicSize-margin;
        }

        public bool Stand(Vector2 pos,float radius=.42f)
        {
            if(pos.x<PlayArea.xMin || pos.x>PlayArea.xMax || pos.y<PlayArea.yMin || pos.y>PlayArea.yMax) return false;
            foreach(var prop in props)
                if(!prop.Broken && Mathf.Abs(prop.Center.x-pos.x)<prop.Size.x*.5f+radius &&
                    Mathf.Abs(prop.Center.y-pos.y)<prop.Size.y*.5f+radius) return false;
            return true;
        }

        const float Feet=.3f;
        // Catch the last fraction of a boot on a corner while walking with WASD.
        // A dash, recoil or blade lunge still stops at the exact footprint.
        public Vector2 Walk(Vector2 feet,Vector2 command)
        {
            var at=Slide(feet,command);
            if((at-feet).sqrMagnitude>.000001f || command.sqrMagnitude<.000001f ||
                Mathf.Abs(command.x*command.y)>.00001f) return at;
            var side=Vector2.Perpendicular(command).normalized;
            for(int sign=-1;sign<=1;sign+=2)
            {
                var offset=side*(sign*.26f);
                if(!Stand(feet+offset+command,Feet) || !Stand(feet+offset,Feet)) continue;
                var edge=Slide(feet,side*(sign*Mathf.Min(command.magnitude,.26f)));
                if(edge!=feet) return edge;
            }
            return at;
        }

        public Vector2 Slide(Vector2 p, Vector2 delta)
        {
            // Substeps prevent rolling, lunging and knockback through a thin rail.
            int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.16f));
            Vector2 step=delta/steps;
            for(int i=0;i<steps;i++)
            {
                var q=ZoneRun.ClampToRoom(p+step,PlayArea);
                if(Stand(q,Feet)) {p=q; continue;}
                if(Stand(new Vector2(q.x,p.y),Feet)) p.x=q.x;
                if(Stand(new Vector2(p.x,q.y),Feet)) p.y=q.y;
            }
            return p;
        }

        // Segment vs expanded rectangles using the separating axes of the segment and box.
        public bool Clear(Vector2 from,Vector2 to) => Visible(from,to,0);
        public bool DirectApproach(Vector2 from,Vector2 to) =>
            Visible(from,to,Terrain==Reach.Ford?.23f:0);
        bool Visible(Vector2 from,Vector2 to,float pad,CampProp except=null)
        {
            var d=(to-from)*.5f;
            var mid=from+d;
            float dx=Mathf.Abs(d.x), dy=Mathf.Abs(d.y);
            foreach(var p in props)
            {
                if(p==except || p.Broken || pad==0 && p.Kind==CampKind.Stream) continue;
                Vector2 a=p.Center-mid;
                float x=p.Size.x*.5f+pad, y=p.Size.y*.5f+pad;
                if(Mathf.Abs(a.x)>dx+x || Mathf.Abs(a.y)>dy+y) continue;
                if(Mathf.Abs(a.x*d.y-a.y*d.x)<=x*dy+y*dx+.00001f) return false;
            }
            return true;
        }

        public void Strike(Vector2 origin,Vector2 aim,float reach,float widthOrArc,bool rectangular,float damage,int force,
            bool byPlayer=false,Vector2 secondary=default)
        {
            if (Paused || damage<=0 || aim.sqrMagnitude<.001f) return;
            aim.Normalize();
            bool fork=rectangular && secondary.sqrMagnitude>.001f;
            if(fork) secondary.Normalize();
            for(int i=0;i<props.Length+(Objective!=null?1:0);i++)
            {
                var p=i==props.Length?Objective:props[i];
                if(!p.Fragile || p.Broken || !byPlayer && (p.Kind==CampKind.CacheBox || p==Objective)) continue;
                // A long rail should also take hits on either end.
                var q=new Vector2(Mathf.Clamp(origin.x,p.Box.xMin,p.Box.xMax),Mathf.Clamp(origin.y,p.Box.yMin,p.Box.yMax));
                bool InRange(Vector2 point)
                {
                    var v=point-origin;
                    float along=Vector2.Dot(v,aim);
                    bool InLane(Vector2 axis) => Vector2.Dot(v,axis)>=0 && Vector2.Dot(v,axis)<=reach &&
                        Mathf.Abs(Vector2.Dot(v,Vector2.Perpendicular(axis)))<=widthOrArc*.5f;
                    bool hit=rectangular ? InLane(aim) || fork && InLane(secondary) :
                        v.sqrMagnitude<=reach*reach && along>=v.magnitude*Mathf.Cos(widthOrArc*Mathf.Deg2Rad*.5f);
                    return hit && Visible(origin,point,0,p);
                }
                if(!InRange(q) && !InRange(p.Center) &&
                    !InRange(new Vector2(p.Box.xMin,p.Center.y)) && !InRange(new Vector2(p.Box.xMax,p.Center.y))) continue;
                p.Health=Mathf.Max(0,p.Health-damage);
                if(p.Broken) dirty=true;
                WoodHit?.Invoke(p,force);
            }
        }

        // Cache the shortest paths around solid corners. Rebuild only after timber breaks.
        const int MaxCorners=96;
        readonly Vector2[] corners=new Vector2[MaxCorners];
        readonly float[,] distance=new float[MaxCorners,MaxCorners];
        readonly float[] lastLeg=new float[MaxCorners];
        int count;
        bool dirty=true;
        void Rebuild()
        {
            dirty=false;
            count=0;
            foreach(var p in props)
            {
                if (p.Broken) continue;
                var extent=p.Size*.5f+Vector2.one*.47f;
                for(int i=0;i<4;i++)
                {
                    var q=p.Center+new Vector2((i&1)==0?extent.x:-extent.x,(i&2)==0?extent.y:-extent.y);
                    if(Stand(q,.35f)) corners[count++]=q;
                }
            }
            for(int i=0;i<count;i++)
            for(int j=0;j<=i;j++)
                distance[i,j]=distance[j,i]=i==j ? 0 : Visible(corners[i],corners[j],Feet) ?
                    Vector2.Distance(corners[i],corners[j]) : float.PositiveInfinity;
            for(int k=0;k<count;k++)
            for(int i=0;i<count;i++)
            for(int j=0;j<count;j++)
                distance[i,j]=Mathf.Min(distance[i,j],distance[i,k]+distance[k,j]);
        }
        public Vector2 Route(Vector2 from,Vector2 to)
        {
            // A segment even slightly inside the sliding footprint can pin an
            // actor on a wall while the path finder claims the lane is clear.
            // A destination inside a destructible prop has no visible final
            // leg. Resolve it to the near edge before selecting bridge corners.
            if(!Stand(to,Feet))
            {
                var dir=(from-to).normalized;
                if(dir==Vector2.zero)dir=Vector2.down;
                for(int k=1;k<=15;k++)
                {
                    var point=to+dir*(k*.24f);
                    if(!Stand(point,Feet+.055f))continue;
                    to=point;
                    break;
                }
            }
            if(Visible(from,to,Feet)) return (to-from).normalized;
            if(dirty) Rebuild();
            float best=float.PositiveInfinity;
            var next=to;
            for(int j=0;j<count;j++)
                lastLeg[j]=Visible(corners[j],to,Feet) ? Vector2.Distance(to,corners[j]) : float.PositiveInfinity;
            for(int i=0;i<count;i++)
            {
                float first=Vector2.Distance(from,corners[i]);
                if(first<.07f || first>=best || !Visible(from,corners[i],Feet)) continue;
                for(int j=0;j<count;j++)
                {
                    float cost=first+distance[i,j]+lastLeg[j];
                    if(cost>=best) continue;
                    best=cost;
                    next=corners[i];
                }
            }
            return (next-from).normalized;
        }
    }
}
