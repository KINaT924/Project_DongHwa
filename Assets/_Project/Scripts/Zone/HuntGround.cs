using DongHwa.Common;
using UnityEngine;

namespace DongHwa.Zone
{
    // The small targets sit on clear ground. They do not block movement or
    // gate the room. Their state lives with the field, not its temporary art.
    public sealed partial class CampField
    {
        public Woodland Region {get;private set;}
        public CampProp Objective {get;private set;}
        public Vector2[] Snares {get;private set;}=System.Array.Empty<Vector2>();
        public int Sprung {get;internal set;}
        public int Brood {get;internal set;}
        public bool Rallying => Objective is { Kind:CampKind.Totem, Broken:false };
        public bool Nesting => Objective is { Kind:CampKind.Den, Broken:false } && Brood<3;
        bool prepared;
        float safeSince=float.PositiveInfinity;
        public float TravelScale => 1f+.36f*Mathf.SmoothStep(0f,1f,Mathf.Clamp01((Time.time-safeSince)/.38f));
        internal void SetSafe(bool clear)
        {
            if(!clear || Royal || !Woods) safeSince=float.PositiveInfinity;
            else if(float.IsInfinity(safeSince)) safeSince=Time.time;
        }

        static bool HasDen(TrialMap.Node room) => room.Kind==RoomKind.Patrol || room.Kind==RoomKind.Hunt && room.Depth>=8;
        public bool ArmedTraps => Sprung!=(1<<Snares.Length)-1;

        public void PrepareHunt(TrialMap.Node node,int fromDoor=-1)
        {
            if(prepared || !Woods) return;
            prepared=true;
            Region=node.Region;
            LayReach(node);
            SetLandmark(node.Site);
            bool right=(Variant&1)==0;
            Vector2 Spot(float x,float y,float gap)
            {
                var anchor=new Vector2(right?x:-x,y);
                for(int i=0;i<100;i++)
                {
                    float angle=i*2.399963f;
                    var spot=anchor+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(Mathf.Sqrt(i)*.36f);
                    if(Mathf.Abs(spot.y)<4.2f && Mathf.Abs(spot.x)<7 && Stand(spot,gap)) return spot;
                }
                return Vector2.zero;
            }
            if(Kind is RoomKind.Armor or RoomKind.Elite)
            {
                Snares=new[]{Spot(2.9f,1.65f,.68f),Spot(-2.9f,-1.65f,.68f)};
                return;
            }
            bool den=HasDen(node);
            bool banner=Kind is RoomKind.Rally or RoomKind.Camp || Kind==RoomKind.Ambush && node.Depth>=8;
            if(!den && !banner) return;
            var point=Spot(2.85f,1.55f,1.12f);
            if(Terrain!=Reach.Clearing && fromDoor>=0)
            {
                Vector2 outward=TrialMap.Axis[fromDoor];
                Vector2 tangent=Vector2.Perpendicular(outward);
                var start=Exits[fromDoor]-outward*1.6f;
                float best=float.PositiveInfinity;
                for(int k=0;k<120;k++)
                {
                    float side=(k%2==0?1:-1)*(2.35f+k/20*.7f);
                    float into=3.18f+(k/2%10)*.34f;
                    Vector2 candidate=start+tangent*side-outward*into;
                    if(!Stand(candidate,1.33f) || !Clear(start,candidate))continue;
                    if(Site!=ForestSite.None && (candidate-SitePoint).sqrMagnitude<5)continue;
                    float cost=Mathf.Abs(into-4.2f)+Mathf.Abs(side-(right?3.65f:-3.65f))*.32f;
                    if(cost>=best)continue;
                    best=cost;
                    point=candidate;
                }
            }
            Objective=new CampProp(den?CampKind.Den:CampKind.Totem,point.x,point.y,den?1.9f:1.1f,1f);
        }

        internal void FinishHunt()
        {
            if(Objective!=null) Objective.Health=0;
            Sprung=(1<<Snares.Length)-1;
        }

        public static string Omen(TrialMap.Node room) => room.FinalApproach ?
            "나뭇가지 너머로 짐승의 숨소리가 들린다" : room.Kind switch
        {
            RoomKind.Armor or RoomKind.Elite=>"풀숲에 쇠 이빨이 보인다",
            _ when HasDen(room)=>"굴 안에서 여러 마리의 숨소리가 들린다",
            RoomKind.Rally or RoomKind.Camp=>"찢어진 군기가 펄럭인다",
            RoomKind.Ambush when room.Depth>=8=>"붉은 깃발 아래로 발소리가 모인다",
            RoomKind.Crossing=>"검붉은 물이 흘러든다",
            _=>null
        };
    }

    public partial class ZoneRun
    {
        float nextBrood;
        Vector2? denEntry;
        void BreakObjective(CampProp site)
        {
            denEntry=null;
            player.Fx.Burst(site.Center,Vector2.up,true);
            GameSound.Play("Hammer",.48f,.72f);
            tip=site.Kind==CampKind.Den?"굴이 무너졌다   ·   남은 늑대를 처치하라":"군기가 꺾였다   ·   적의 공격력 약화";
            nextStatus=0;
            messageUntil=Time.time+2.1f;
        }

        void TickHunt()
        {
            if(Open || Camp.Paused || Map.Rooms[RoomIndex].Cleared) return;
            for(int i=0;i<Camp.Snares.Length;i++)
            {
                if((Camp.Sprung&(1<<i))!=0) continue;
                var at=Camp.Snares[i];
                Enemy caught=null;
                foreach(var enemy in Enemy.Alive)
                {
                    if(!enemy || enemy.Dead || enemy.Field!=Camp || enemy.King ||
                        enemy.Role==PackRole.Elite && enemy.Leaping)continue;
                    if(((Vector2)enemy.transform.position-at).sqrMagnitude<.72f*.72f){caught=enemy;break;}
                }
                if(!caught && (player.CampRolling || ((Vector2)player.transform.position-at).sqrMagnitude>.51f*.51f))continue;
                Camp.Sprung|=1<<i;
                GameSound.Play("Steel",.58f,.71f);
                player.Fx.Burst(at,Vector2.up,true);
                if(caught)
                {
                    caught.TakeHit(38,Vector2.zero);
                    if(!caught.Dead) caught.Snare();
                    if(Open) return;
                }
                else player.TakeHit(5,Vector2.zero);
            }
            if(!Camp.Nesting || Time.time<nextBrood || Enemy.Alive.Count>=ZoneRules.MaxAlive ||
               PursuitActive || Enemy.Alive.Count==0) return;
            if(!denEntry.HasValue)
            {
                Vector2 center=Camp.Objective.Center;
                for(int i=0;i<10;i++)
                {
                    float t=i*2.399963f;
                    var p=center+new Vector2(Mathf.Cos(t),Mathf.Sin(t))*1.68f;
                    if(!Camp.InView(p,.7f) || !Camp.Clear(center,p) || ArrivalBlocked(p))continue;
                    denEntry=p;
                    player.Fx.Rustle(p,.55f);
                    break;
                }
                nextBrood=Time.time+(denEntry.HasValue?.55f:.29f);
                return;
            }
            Vector2 spot=denEntry.Value;
            denEntry=null;
            nextBrood=Time.time+.3f;
            if(ArrivalBlocked(spot) || !Camp.InView(spot,.5f))return;
            SpawnPack(spot,PackRole.Hunter,Map.Rooms[RoomIndex].Depth);
            Camp.Brood++;
            nextBrood=Time.time+2.25f;
        }
    }

    public partial class Enemy
    {
        internal void Snare(float duration=1.08f)
        {
            if(Dead || King)return;
            StopKnockback();
            if(Calling)BreakCall();
            Interrupt(duration);
        }
    }
}
