using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    public partial class Enemy
    {
        const int ActionRow=20;
        const float BodyLife=2.15f;
        bool HasCycle=>facesEast && poses?.Length>=ActionRow+16 && Field?.Woods==true;
        float struckAt=-10,shoeAt=-10;
        int lastBlade=-1,footfall=-1;
        Vector2 hitAxis;
        bool grounded;

        void CatchBlade(float amount,Vector2 dir)
        {
            if(amount<=0 || !HasCycle)return;
            lastBlade=target && target.Transformed?target.BladeStyle:-1;
            hitAxis=dir.sqrMagnitude>.001f ? dir.normalized : target?(Feet-Hero).normalized:Vector2.right;
            struckAt=Time.time;
            // Common death and proc paths, including delayed echoes which never call CampImpact.
            if(target && (Time.time>=shoeAt || amount>=Hp))
            {
                target.Fx.Fleck(Feet+Vector2.up*(Leader?.96f:.61f)*size,hitAxis,lastBlade,amount>=Hp);
                shoeAt=Time.time+.095f;
            }
        }

        int ReadPack(float age)
        {
            const int run=ActionRow,sense=run+4,attack=run+8,hit=run+12;
            if(Dead)
            {
                float t=age/(lastBlade==0?.36f:lastBlade==2?.25f:.30f);
                return hit+(t<.18f?0:t<.59f?1:t<.87f?2:3);
            }
            if(Calling)return sense+(CallProgress<.09f?0:CallProgress<.20f?1:CallProgress<.38f?2:3);
            if(Unaware)
            {
                float u=InverseLerp(watchFrom,watchTo,Time.time);
                if(Shooter)return sense+(u<.38f?0:u<.54f?1:u<.78f?2:3);
                if(Leader)return u<.62f?run+((int)stride&3):u<.82f?sense:sense+1;
                if(Role==PackRole.Flanker && u<.59f)return run+(int)stride;
                if(TwoLunges && u>.73f)return sense+3;
                // One sentry stays upright; the others take turns inspecting the spoor.
                return (packSeat%3) switch
                {
                    1=>u<.23f?sense+1:u<.66f?sense+2:u<.88f?sense+3:sense+2,
                    2=>u<.32f?sense+1:u<.68f?sense:u<.82f?sense+1:sense+2,
                    _=>sense+(u<.44f?0:u<.68f?1:2)
                };
            }
            if(WindingUp)
            {
                float u=Clamp01(age/Preparation);
                if(Shooter)return u<.17f?sense+2:u<.30f?sense+3:u<.52f?attack:attack+1;
                if(Leader)return u<.62f?attack:attack+1;
                if(TwoLunges && !followUp && u<.37f)return sense+3;
                return u<.19f?sense+2:u<.36f?sense+1:attack;
            }
            if(Leaping)
            {
                float f=Clamp01(age/LeapTime);
                if(Shooter)return f<.39f?attack+2:attack+3;
                return attack+(f<(Leader?.12f:.29f)?1:f<.85f?2:3);
            }
            if(Time.time<stunUntil || Time.time<recoilUntil)
            {
                if(Time.time-struckAt<.082f)return hit;
                return Shooter?sense:attack+3;
            }
            if(OffGuard || state==State.Recover)return attack+3;
            if(state==State.Chase)return run+((int)stride&3);
            if(Leader || Shooter)return sense;
            return Repeat(Time.time+packSeat*.31f,2)<.35f?sense+1:sense+2;
        }

        void FinishPackPose(int frame,float age)
        {
            if(!HasCycle)return;
            if(Dead)
            {
                var tint=body.color;
                float settle=SmoothStep(0,1,InverseLerp(.20f,.46f,age));
                tint=Color.Lerp(Color.white,new Color(.84f,.74f,.78f,.75f),settle);
                tint.a*=1-SmoothStep(0,1,InverseLerp(BodyLife-.58f,BodyLife,age));
                body.color=tint;
                if(age>(lastBlade==0?.33f:.26f))
                {
                    body.sortingOrder=-8350;
                    if(!grounded)
                    {
                        grounded=true;
                        if(target)target.Fx.FallMark(Feet,hitAxis,size);
                    }
                }
                return;
            }

            int step=frame-ActionRow;
            if(step>=0 && step<4)
            {
                if(step==1 || step==3)body.transform.localPosition+=Vector3.up*(step==1?.107f:.061f);
                if(step==2 && footfall!=step && !Unaware && (Plated || Leader) && target && Field.InView(Feet))
                    target.Fx.Dust(Feet,-heading);
            }
            footfall=step;
            if(WindingUp || Leaping || Calling)return;
            // Tiny additive motion in the blade direction. Never rotate a locked warning.
            float duration=lastBlade switch{0=>.18f,1=>.11f,2=>.095f,_=>.12f};
            float phase=(Time.time-struckAt)/duration;
            if(phase<0 || phase>=1)return;
            float pull=Sin(PI*Sqrt(phase))*(Plated?.55f:1);
            var axis=lastBlade==2?Vector2.Perpendicular(hitAxis)*((packSeat&1)==0?1:-1):hitAxis;
            body.transform.localPosition+=(Vector3)axis*(pull*(lastBlade==0?.14f:.085f));
            body.transform.localRotation*=Quaternion.Euler(0,0,pull*(lastBlade==0?-10:-7)*axis.x);
        }
    }

    sealed partial class CombatFx
    {
        // Short, low-value garnet streaks behind the readable steel highlights.
        internal void Fleck(Vector2 at,Vector2 axis,int style,bool final)
        {
            int count=ReduceFlashes?1:final?5:style==0?3:2;
            Color stain=new Color32(141,20,45,215);
            for(int i=0;i<count;i++)
            {
                var dir=Turn(axis,((i*53+13)%105)-52);
                Emit(stamps.Lance,at,dir,new Vector2(style==1?.41f:.24f,.069f),stain,
                    .14f+i*.014f,Edge-1,dir*(2.1f+i*.52f)+Up*.8f,gravity:8,to:.18f);
            }
        }

        internal void ArmourChip(Vector2 at,Vector2 force,int style,bool shattered)
        {
            Color iron=shattered?new Color32(173,61,53,255):Brass;
            int chips=ReduceFlashes?1:style==0?4:2;
            for(int i=0;i<chips;i++)
            {
                var ray=Turn(-force,-66+42*i);
                var v=ray*(style==0?3.2f:2.33f)+Up*2;
                Emit(stamps.Stone,at,ray,Square(i==0?.137f:.085f),iron,.33f,Front,v,16,210,1,.32f);
            }
        }

        internal void FallMark(Vector2 at,Vector2 axis,float scale)
        {
            var stain=new Color32(101,13,36,204);
            Emit(stamps.Glow,at,Right,new Vector2(1.68f,.72f)*scale,stain,1.69f,-8440,from:.92f,to:1.12f);
            int n=ReduceFlashes?2:5;
            for(int i=0;i<n;i++)
            {
                var dir=Turn(axis,i*69);
                Emit(stamps.Stone,at+dir*(.33f+i*.087f),dir,new Vector2(.17f,.075f),stain,
                    1.23f,-8439,from:1,to:.51f);
            }
        }
    }
}
