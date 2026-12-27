using UnityEngine;
using DongHwa.Common;

namespace DongHwa.Zone
{
    public static class Resonance
    {
        public const float Duration=6;
        // Within each family the order is 01, 02, 03, 12, 13, 23.
        static readonly string[] title={
            "대지 붕괴","단두대","황금 파문","절단선","왕의 행렬","왕의 선고",
            "가시 달","달빛 일섬","거울 호수","찔레 번개","가시 무도회","쌍성",
            "핏빛 잔상","혈풍","붉은 갈증","그늘 소용돌이","밤의 사냥","심장 박동"
        };
        static readonly string[] verse={
            "전방으로 세 번 이어지는 지진","약해진 적에게 떨어지는 도끼날","충격파를 뒤따르는 황금 검우",
            "양 갈래로 뻗는 균열","검이 길을 따라 차례로 낙하","부상당한 적을 처단하는 왕의 검",
            "초승달 끝에 피어나는 가시","한 줄기를 뒤쫓는 두 번째 검광","앞뒤를 가르는 달빛 검기",
            "적을 십자로 꿰뚫는 섬광","두 번 휘감는 가시 고리","엇갈려 날아가는 두 잔상",
            "적과 내 발밑에서 연쇄 폭발","점점 크게 퍼지는 핏빛 칼바람","핏빛 폭발과 체력 2 회복",
            "좌우로 갈라지는 칼날 소용돌이","그림자 베기와 구르기 대기 감소","심장까지 회수되는 칼날과 체력 2 회복"
        };
        public static int Pair(Temper left,Temper right)
        {
            int a=Mathf.Min((int)left,(int)right),b=Mathf.Max((int)left,(int)right);
            if(a<0 || b>=12 || a==b || a/4!=b/4)return -1;
            return a/4*6+b%4-1+((a%4) switch {1=>2,2=>3,_=>0});
        }
        public static string Name(int id)=>title[id];
        public static string Effect(int id)=>verse[id];
        public static string Technique(int blade)=>blade switch{
            0=>"3타·R로 균열 폭파",1=>"베기·반격에 유령 검객",_=>"구르기·혈흔 폭발에 혈검"
        };
        public static int Capacity(int blade)=>blade==2?4:3;
        public static string Condition(int blade)=>blade switch{
            0=>"자세 붕괴 3회",
            1=>"반격 +2  ·  3타 +1",
            _=>"혈흔 폭발 4회"
        };
    }

    public partial class Player
    {
        Temper? firstSeal;
        public int Harmony {get;private set;}=-1;
        public int Notes {get;private set;}
        public float SongLeft {get;private set;}
        public int Songs {get;private set;}
        public int Flourishes {get;private set;}
        float listenAfter,singAfter;
        public int PreviewPair(Temper choice)=>firstSeal.HasValue ? Resonance.Pair(firstSeal.Value,choice) : -1;

        void Unstring()
        {
            ClearAnswers(true);
            firstSeal=null;
            Harmony=-1;
            Notes=Songs=Flourishes=0;
            SongLeft=listenAfter=singAfter=0;
        }

        // Inactive while browsing, crossing cleared ground or watching a royal
        // interlude. A last-hit activation is available in the next encounter.
        void TickSong()
        {
            if(SongLeft<=0 || Field==null || Field.Paused || !Crimson)return;
            foreach(var enemy in Enemy.Alive)
            {
                if(!enemy || enemy.Field!=Field || enemy.Dead || enemy.RoyalScenePlaying || enemy.Unaware)continue;
                SongLeft=Mathf.Max(0,SongLeft-Time.deltaTime);
                return;
            }
        }

        void PlayNote(Enemy enemy,Vector2 axis,bool riposte)
        {
            if(Harmony<0 || Time.time<listenAfter)return;
            // One note per physical contact window, even if an entire pack breaks.
            listenAfter=Time.time+.12f;
            if(SongLeft<=0)
            {
                Notes+=riposte?2:1;
                if(Notes<Resonance.Capacity(BladeStyle))return;
                Songs++;
                Notes=0;
                SongLeft=Resonance.Duration;
                singAfter=0;
                Fx.AwakenChord(transform.position,axis,BladeStyle);
                GameSound.Play("Steel",.36f,1.26f);
            }
            if(Time.time<singAfter)return;
            singAfter=Time.time+.54f;
            Flourishes++;
            Vector2 at=transform.position,point=enemy.transform.position;
            Vector2 side=Vector2.Perpendicular(axis);
            float hp=enemy.Hp/enemy.MaxHp;
            void Pulse(Vector2 center,float r,float power,float delay,Temper art)
            {
                if(Field.Clear(at,center)) Imprint(center,axis,r,0,power,delay,art,chord:true);
            }
            void Beam(Vector2 origin,Vector2 aim,float length,float width,float power,float delay,Temper art)
            {
                if(Field.Clear(at,origin))Imprint(origin,aim,length,width,power,delay,art,chord:true);
            }
            void Mend()
            {
                if(Hp>=MaxHp)return;
                Heal(2);
                Fx.Mend(at);
            }
            switch(Harmony)
            {
                case 0:
                    for(int i=1;i<=3;i++)
                        Pulse(at+axis*(1.64f*i),1.55f,.71f,.065f*i,Temper.Fault);
                    break;
                case 1:
                    Pulse(point,1.94f,hp<=.5f?2.48f:1.38f,.15f,Temper.Headsman);
                    break;
                case 2:
                    Pulse(at,3.45f,.69f,.06f,Temper.Shatter);
                    Pulse(point,2.66f,.86f,.24f,Temper.Coronation);
                    break;
                case 3:
                    for(int d=-1;d<=1;d+=2)
                        Beam(at,(axis+side*(.32f*d)).normalized,5.5f,1.05f,.84f,.11f,Temper.Fault);
                    break;
                case 4:
                    for(int i=0;i<3;i++)
                        Pulse(at+axis*(1.6f+1.4f*i),1.68f,.68f,.09f+i*.115f,Temper.Coronation);
                    break;
                case 5:
                    Beam(at,axis,5,1.85f,hp<=.45f?2.55f:1.42f,.19f,Temper.Coronation);
                    break;
                case 6:
                    Beam(at,axis,5.6f,1.05f,.68f,.09f,Temper.Moonbeam);
                    Pulse(point,2.34f,.66f,.21f,Temper.Rosethorn);
                    break;
                case 7:
                    Beam(at,axis,6.8f,.86f,.72f,.06f,Temper.Blitz);
                    Beam(at,axis,6.8f,1.33f,.62f,.18f,Temper.Moonbeam);
                    break;
                case 8:
                    for(int d=-1;d<=1;d+=2)Beam(at,axis*d,6.2f,1.47f,1.08f,.10f,Temper.Moonbeam);
                    break;
                case 9:
                    Beam(at,axis,6.5f,.95f,.76f,.08f,Temper.Blitz);
                    for(int d=-1;d<=1;d+=2)Beam(point,side*d,3.2f,.86f,.45f,.13f,Temper.Blitz);
                    break;
                case 10:
                    Pulse(at,2.76f,.65f,.09f,Temper.Rosethorn);
                    Pulse(at,3.41f,.74f,.30f,Temper.Rosethorn);
                    break;
                case 11:
                    for(int d=-1;d<=1;d+=2)
                        Beam(at+side*(1.24f*d),(axis-side*(.42f*d)).normalized,6,.86f,.76f,d<0?.06f:.17f,Temper.Blitz);
                    break;
                case 12:
                    Pulse(at,2.43f,.67f,.055f,Temper.Shade);
                    Pulse(point,2.13f,.52f,.17f,Temper.Plague);
                    break;
                case 13:
                    Pulse(point,1.91f,.55f,.08f,Temper.Plague);
                    Pulse(point,3.25f,.63f,.22f,Temper.Cyclone);
                    break;
                case 14:
                    Pulse(point,2.57f,.94f,.12f,Temper.Plague);
                    Mend();
                    break;
                case 15:
                    for(int d=-1;d<=1;d+=2)Pulse(at+axis*1.48f+side*(1.4f*d),2.19f,.68f,.14f,Temper.Cyclone);
                    break;
                case 16:
                    Beam(at,axis,4.55f,1.4f,1.16f,.085f,Temper.Shade);
                    rollReady=Mathf.Max(Time.time,rollReady-.58f);
                    break;
                case 17:
                    Pulse(point,1.85f,.46f,.07f,Temper.Cyclone);
                    Pulse(at,2.32f,.53f,.24f,Temper.Feast);
                    Mend();
                    break;
            }
        }
    }

    sealed partial class CombatFx
    {
        internal void AwakenChord(Vector2 at,Vector2 axis,int blade)
        {
            Color ink=blade==0?Brass:blade==1?Frost:new Color32(255,109,149,255);
            int count=ReduceFlashes?4:9;
            for(int i=0;i<count;i++)
            {
                var ray=Turn(axis,i*360f/count);
                Emit(stamps.Lance,at+ray*.93f,ray,new Vector2(.76f,.068f),ink,.28f,Edge,ray*2.7f,from:1,to:.15f);
            }
        }
    }
}
