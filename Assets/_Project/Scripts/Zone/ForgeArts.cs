using System;
using UnityEngine;

namespace DongHwa.Zone
{
    public enum Temper
    {
        Shatter, Fault, Headsman, Coronation,
        Moonbeam, Rosethorn, Blitz, Phantom,
        Plague, Shade, Cyclone, Feast
    }

    // One independent shuffle per run. The two smithies hold disjoint hands
    // even if visited backwards or browsed repeatedly without a purchase.
    public static class ForgeArts
    {
        static readonly string[] Names={
            "파쇄","지맥","처형","몰락한 왕관",
            "월광","장미의 가시","섬광","유령 검객",
            "핏빛 개화","그림자 춤","핏바람","심장 사냥"
        };
        static readonly string[] Lines={
            "자세가 무너진 적에게서\n주변으로 충격파가 퍼진다.",
            "세 번째 베기가 지면을 갈라\n검 끝 너머까지 적을 친다.",
            "체력 30% 이하의 적을\n베면 피해가 60% 증가한다.",
            "R 기술을 쓰면 잠시 뒤\n같은 자리에 왕의 검이 떨어진다.",
            "세 번째 베기가 전방으로\n긴 초승달 검기를 날린다.",
            "패링 반격을 적중시키면\n가시가 원형으로 솟아오른다.",
            "패링 반격과 두 번째 베기가\n뒤쪽 적까지 꿰뚫는다.",
            "첫 베기를 따라 유령 검객이\n한 박자 늦게 다시 벤다.",
            "혈흔이 터지면 근처 적도\n핏빛 폭발에 휘말린다.",
            "구르기 후 교차 베기를 쓰면\n출발 지점에도 칼날이 돈다.",
            "세 번째 베기를 마치면\n주변에 칼날 소용돌이가 인다.",
            "혈흔을 네 번 터뜨릴 때마다\n체력을 3 회복한다."
        };
        public static string Name(Temper art)=>Names[(int)art];
        public static string Effect(Temper art)=>Lines[(int)art];
        public static Temper Offer(int seed,int blade,int smith,int side)
        {
            if((uint)blade>=3 || (uint)smith>=2 || (uint)side>=2) throw new ArgumentOutOfRangeException();
            int[] slots={0,1,2,3};
            var random=new System.Random(unchecked(seed*7489+blade*269+5441));
            for(int i=3;i>0;i--)
            {
                int j=random.Next(i+1);
                (slots[i],slots[j])=(slots[j],slots[i]);
            }
            return (Temper)(blade*4+slots[smith*2+side]);
        }
        public static int Price(int smith)=>smith==0 ? 20 : 35;

        public static int Family(RelicId item)=>item switch
        {
            RelicId.Apple or RelicId.Heart or RelicId.Napkin or RelicId.Bell=>0,
            RelicId.Whetstone or RelicId.Knot or RelicId.Crown or RelicId.Thorn=>1,
            RelicId.Hourglass or RelicId.Buckle or RelicId.Thread or RelicId.Boots=>2,
            _=>3
        };

        public static string Tie(RelicId item,int blade,int stacks=1,bool details=false)
        {
            string trigger=blade==0?"자세 붕괴":blade==1?"반격·3타":"혈흔 폭발";
            int family=Family(item);
            string gain=family switch
            {
                0=>"체력 +"+stacks,
                1=>$"피해 +{12*stacks}%",
                2=>$"R 대기 {stacks*.4f:0.0}초 단축",
                _=>blade==0?"충격파":blade==1?"관통 검기":"핏빛 잔상"
            };
            if(details)
                gain+=family switch
                {
                    0=>"   ·   3.5초마다 한 번",
                    2=>"   ·   0.85초마다 한 번",
                    3=>$"   ·   공격력의 {62*stacks}%   ·   0.65초마다 한 번",
                    _=>""
                };
            return trigger+" 시 "+gain;
        }
    }

    public partial class Player
    {
        int seals,feast;
        readonly int[] bonds=new int[4];
        float nextRenewal,nextHaste,nextAfter,nextFlare;
        Vector2 departure;
        public int ArtEvents {get;private set;}
        public int BondEvents {get;private set;}
        public bool Forged(Temper art)=>(seals&(1<<(int)art))!=0;
        public int BondLevel(RelicId item)=>bonds[ForgeArts.Family(item)];
        public string Engraving
        {
            get
            {
                string names="";
                for(int i=BladeStyle*4;i<BladeStyle*4+4;i++)
                    if(Forged((Temper)i))names+=(names==""?"":"   ·   ")+ForgeArts.Name((Temper)i);
                return names;
            }
        }
        internal bool Inscribe(Temper art)
        {
            if(Dead || Harmony>=0 || (uint)art>=12 || (int)art/4!=BladeStyle || Forged(art))return false;
            poses[(int)art]=new InscribedStroke(art);
            seals|=1<<(int)art;
            Harmony=PreviewPair(art);
            firstSeal??=art;
            return true;
        }
        void ResetSteel()
        {
            ReleaseEdge();
            ReleaseStrokes();
            Unstring();
            ArtEvents=BondEvents=seals=feast=0;
            Array.Clear(bonds,0,bonds.Length);
            nextRenewal=nextHaste=nextAfter=nextFlare=0;
        }

        // Echoes use ChargePattern.Contains, including cover. They don't
        // accumulate marks or recursively trigger more sigils.
        void Imprint(Vector2 at,Vector2 axis,float reach,float width,float strength,float delay,Temper? seal=null,bool chord=false)
        {
            var kind=width==0?RSkillKind.Ring:RSkillKind.Strike;
            Echo(new ChargePattern(at,axis,kind,reach,width),Power*strength,delay,seal:seal,chord:chord);
            if(seal.HasValue)ArtEvents++;
        }
        void AwakenSwing(Vector2 at,Vector2 axis,float reach,float arc,bool landed)
        {
            if(!WoodsCombat || seals==0 || !Crimson)return;
            AnswerSwing(at,axis,reach,landed);
            if(heavyStep==3)
            {
                if(Forged(Temper.Fault)) Imprint(at,axis,6.8f,1.05f,2.05f,.16f,Temper.Fault);
                if(Forged(Temper.Moonbeam)) Imprint(at,axis,7.4f,1.30f,1.55f,.09f,Temper.Moonbeam);
                if(Forged(Temper.Cyclone)) Imprint(at,axis,3.2f,0,1.22f,.14f,Temper.Cyclone);
            }
            if((heavyStep==2 || counter) && Forged(Temper.Blitz))
                Imprint(at,axis,6.25f,.64f,1.15f,.065f,Temper.Blitz);
            if(heavyStep==1 && Forged(Temper.Phantom))
            {
                Echo(new ChargePattern(at,axis,RSkillKind.Strike,reach+.65f,0),Power*1.12f,.23f,arc,Temper.Phantom);
                ArtEvents++;
            }
            if(crossCut && Forged(Temper.Shade))Imprint(departure,axis,3.25f,0,1.7f,.12f,Temper.Shade);
        }

        float TemperContact(Enemy foe,Vector2 axis,bool trigger,bool riposte=false)
        {
            float factor=1;
            if(Forged(Temper.Headsman) && foe.Hp<=foe.MaxHp*.30f)
            {
                factor=1.6f;
                ArtEvents++;
            }
            if(!trigger)return factor;
            PlayNote(foe,axis,riposte);
            if(BladeStyle==2)SendBlood(foe.transform.position,axis);
            Vector2 point=foe.transform.position;
            if(Forged(Temper.Feast) && ++feast>=4)
            {
                feast=0;
                if(Hp<MaxHp){Heal(3);Fx.Mend(transform.position);ArtEvents++;}
            }
            if(Time.time>=nextFlare)
            {
                if(Forged(Temper.Shatter)) Imprint(point,axis,2.75f,0,1.45f,.12f,Temper.Shatter);
                if(Forged(Temper.Plague)) Imprint(point,axis,2.2f,0,.91f,.115f,Temper.Plague);
                if(Forged(Temper.Rosethorn) && riposte)
                    Imprint(transform.position,axis,3.95f,0,2.10f,.14f,Temper.Rosethorn);
                nextFlare=Time.time+.18f;
            }
            if(bonds[0]>0 && Hp<MaxHp && Time.time>=nextRenewal)
            {
                nextRenewal=Time.time+3.5f;
                Heal(bonds[0]);Fx.Mend(transform.position);BondEvents++;
            }
            if(bonds[1]>0){factor*=1+.12f*bonds[1];BondEvents++;}
            if(bonds[2]>0 && Time.time>=nextHaste && CampSkillSeconds>0)
            {
                nextHaste=Time.time+.85f;
                var timer=Timers();
                timer[0].ReadyAt=Mathf.Max(Time.time,timer[0].ReadyAt-.4f*bonds[2]);
                BondEvents++;
            }
            if(bonds[3]>0 && Time.time>=nextAfter)
            {
                nextAfter=Time.time+.65f;
                float strength=.62f*bonds[3];
                if(BladeStyle==1)Imprint(transform.position,axis,5f,.84f,strength,.17f);
                else Imprint(point,axis,BladeStyle==0?2.4f:1.7f,0,strength,.16f);
                BondEvents++;
            }
            return factor;
        }
    }
}
