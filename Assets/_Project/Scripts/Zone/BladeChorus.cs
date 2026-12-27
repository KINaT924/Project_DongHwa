using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    // Harmony chooses the existing pair effect. A second, short-lived layer
    // rewards each weapon's own rhythm without adding another input.
    public partial class Player
    {
        enum Answer { Fault, Ghost, Blood }
        readonly List<(Answer kind,ChargePattern area,float when,float strength)> answers=new(12);
        readonly Vector2[] fractures=new Vector2[2];
        int fissures,bloodSwords;
        float lastBurst;
        readonly HashSet<Enemy> rolledThrough=new();
        bool rollingEdge;
        float rollDamage,rollInk;
        public int RollingHits {get;private set;}
        public int ThirdQuakes {get;private set;}
        public int CastQuakes {get;private set;}
        public int GhostCuts {get;private set;}
        public int GhostCounters {get;private set;}
        public int RollingSwords {get;private set;}
        public int FlyingSwords {get;private set;}
        public int SongHits {get;private set;}
        bool Singing => SongLeft>0 && Harmony>=0 && WoodsCombat && Crimson && !InStory &&
            !Dead && !finishing && !Field.Paused;

        void ClearAnswers(bool reset=false)
        {
            answers.Clear();
            rollingEdge=false;
            rolledThrough.Clear();
            fissures=bloodSwords=0;
            lastBurst=-10;
            Fx?.ClearChorus();
            if(reset)ThirdQuakes=CastQuakes=GhostCuts=GhostCounters=RollingSwords=FlyingSwords=SongHits=RollingHits=0;
        }

        bool InBattle()
        {
            foreach(var e in Enemy.Alive)
                if(e && e.Field==Field && !e.Dead && !e.Unaware && !e.RoyalScenePlaying)return true;
            return false;
        }

        void AnswerSwing(Vector2 at,Vector2 aim,float reach,bool landed)
        {
            if(!Singing || (!landed && !InBattle()))return;
            if(BladeStyle==0)
            {
                if(heavyStep==3){Quake(at,aim,reach,false);return;}
                Vector2 p=Field.Slide(at,aim*Min(reach*.62f,2.65f));
                if(!Field.Clear(at,p))return;
                if(fissures==2){fractures[0]=fractures[1];fissures--;}
                fractures[fissures++]=p;
            }
            else if(BladeStyle==1)MirrorCut(at,aim,reach,counter);
            else bloodSwords=Min(3,bloodSwords+1);
        }

        void AnswerCast(ChargePattern cut,bool landed)
        {
            if(!Singing || (!landed && !InBattle()))return;
            if(BladeStyle==0)Quake(cut.Origin,cut.Aim,cut.Length,true);
            if(BladeStyle==1 && parryCast)MirrorCut(cut.Origin,cut.Aim,cut.Length,true);
        }

        void Quake(Vector2 at,Vector2 aim,float reach,bool cast)
        {
            if(cast)CastQuakes++;else ThirdQuakes++;
            // Always open a seam on the finishing swing, even when this
            // exact contact started the song. Extra cracks remain at their sites.
            Vector2 p=Field.Slide(at,aim*Min(2.15f,reach*.55f));
            if(!Field.Clear(at,p))p=at;
            for(int i=0;i<=fissures;i++)
            {
                bool tip=i==fissures;
                Vector2 center=tip?p:fractures[i];
                if(!Field.Clear(at,center))continue;
                float r=tip?(cast?2.6f:2.2f):1.68f;
                Fx.SplitStone(center,aim,r,Field);
                answers.Add((Answer.Fault,new ChargePattern(center,aim,RSkillKind.Ring,r,0),
                    Time.time+.065f+i*.044f,tip?(cast?.74f:.59f):.31f));
            }
            fissures=0;
        }

        void MirrorCut(Vector2 at,Vector2 aim,float reach,bool riposte)
        {
            if(riposte)GhostCounters++;else GhostCuts++;
            int side=heavyStep==2?-1:1;
            Vector2 delta=Vector2.Perpendicular(aim)*(1.33f*side)-aim*.38f;
            Vector2 origin=Field.Slide(at,delta);
            if(!Field.Clear(at,origin))origin=at;
            float delay=riposte?.115f:.16f;
            float length=Min(6.1f,reach+(riposte?1.1f:.64f));
            var axis=(at+aim*length-origin).normalized;
            int viewRow=DirectionIndex(axis);
            int contact=riposte?56:heavyStep==2?30:9;
            if(combat!=null)
                for(int i=0;i<4;i++)
                    Fx.GhostPose(combat.Crimson(viewRow,contact-4+i*2,HoodDown),origin,axis,i,delay,riposte);
            answers.Add((Answer.Ghost,new ChargePattern(origin,axis,RSkillKind.Strike,length,riposte?1.62f:1.15f),
                Time.time+delay,riposte?.85f:.38f));
        }

        void SendBlood(Vector2 target,Vector2 aim)
        {
            if(!Singing || Time.time<lastBurst+.16f)return;
            lastBurst=Time.time;
            Vector2 at=transform.position;
            if(!Field.Clear(at,target))return;
            int count=Max(1,bloodSwords);
            bloodSwords=0;
            for(int i=0;i<count;i++)
            {
                Vector2 origin=Field.Slide(at,Vector2.Perpendicular(aim)*((i-(count-1)*.5f)*1.1f));
                if(!Field.Clear(at,origin) || !Field.Clear(origin,target))origin=at;
                Vector2 diff=target-origin;
                Vector2 axis=diff.sqrMagnitude>.01f?diff.normalized:aim;
                float length=Min(8f,diff.magnitude+1.35f);
                FlyingSwords++;
                answers.Add((Answer.Blood,new ChargePattern(origin,axis,RSkillKind.Strike,length,.8f),
                    Time.time+.08f+i*.06f,.38f));
            }
        }

        void StartBloodRoll()
        {
            rolledThrough.Clear();
            rollingEdge=BladeStyle==2 && Singing && InBattle();
            if(!rollingEdge)return;
            rollDamage=Power*(.58f+.12f*bloodSwords);
            rollInk=0;
        }

        // Sweep the actual movement in short segments. An enemy crossing the
        // path need not still be standing there when the boots touch down.
        void TrailBlood(Vector2 start,Vector2 end,bool landed)
        {
            if(!rollingEdge || !Singing)return;
            Vector2 delta=end-start;
            float d=delta.magnitude;
            if(d>.0001f && Field.Clear(start,end))
            {
                if(rollInk==0)
                {
                    RollingSwords++;
                    bloodSwords=Min(3,bloodSwords+1);
                }
                Vector2 dir=delta/d;
                if(FloorToInt(rollInk*2)!=FloorToInt((rollInk+d)*2) || rollInk==0)
                    Fx.BloodWake(start,dir);
                rollInk+=d;
                for(int j=Enemy.Alive.Count-1;j>=0;j--)
                {
                    Enemy e=Enemy.Alive[j];
                    if(!e || e.Field!=Field || e.Dead || e.Unaware || e.RoyalScenePlaying || rolledThrough.Contains(e))continue;
                    Vector2 p=e.transform.position;
                    if(!SkillCaster.InStrikeLane(start,dir,d+.55f,1.23f,p,Field))continue;
                    rolledThrough.Add(e);
                    RollingHits++;
                    SongHits++;
                    Fx.WoodsContact(p,dir,dir,0,2,5);
                    e.TakeHit(rollDamage*TargetFactor(e),dir);
                }
            }
            if(!landed)return;
            rollingEdge=false;
            rolledThrough.Clear();
        }

        void TickAnswers()
        {
            if(!Singing)
            {
                if(fissures+answers.Count+bloodSwords>0)ClearAnswers();
                return;
            }
            // If the last target dies first, finish drawing this beat now.
            // There is no delayed damage waiting for the next group.
            bool live=InBattle();
            if(!live)fissures=bloodSwords=0;
            for(int i=answers.Count-1;i>=0;i--)
            {
                var wave=answers[i];
                if(live && wave.when>Time.time)continue;
                answers.RemoveAt(i);
                var cut=wave.area;
                if(wave.kind==Answer.Fault)Fx.RuptureStone(cut,Field);
                else Fx.SpectralStroke(cut,Field,wave.kind==Answer.Ghost);
                if(!live)continue;
                // Never call BladeContact from these hits. An echo cannot make
                // blood, trigger a second echo, or charge the next song.
                for(int j=Enemy.Alive.Count-1;j>=0;j--)
                {
                    Enemy e=Enemy.Alive[j];
                    if(!e || e.Field!=Field || e.Dead || e.Unaware || e.RoyalScenePlaying)continue;
                    Vector2 p=e.transform.position;
                    if(!cut.Contains(p,Field))continue;
                    SongHits++;
                    var push=cut.Push(p);
                    Fx.WoodsContact(p,cut.Aim,push,0,BladeStyle,5);
                    e.TakeHit(Power*wave.strength*TargetFactor(e),push);
                }
            }
        }

        void DrawChorus()
        {
            if(!Singing || !InBattle()){Fx.ClearChorus(!Singing);return;}
            Fx.Chorus(transform.position,BladeStyle,fractures,fissures,bloodSwords,SongLeft);
        }
    }

    sealed partial class CombatFx
    {
        static readonly Color WineEdge=new Color32(255,52,99,255);
        readonly SpriteRenderer[] chorus=new SpriteRenderer[18];
        int drawnChorus;

        internal void ClearChorus(bool cancelDoubles=true)
        {
            if(cancelDoubles && hasDoubles)
            {
                for(int i=0;i<doubles.Length;i++)
                {
                    if(doubles[i].layer)doubles[i].layer.enabled=false;
                    doubles[i].duration=0;
                }
                hasDoubles=false;
            }
            while(drawnChorus>0)
            {
                var sr=chorus[--drawnChorus];
                if(sr)sr.enabled=false;
            }
        }

        internal void Chorus(Vector2 at,int style,Vector2[] marks,int count,int blades,float left)
        {
            int used=0;
            void Place(Sprite sprite,Vector2 center,Vector2 dir,Vector2 size,Color c,int order)
            {
                var sr=chorus[used]??=Layer("Chorus");
                Show(sr,sprite,center,dir,size,c,order);
                used++;
            }
            Color hue=style==0?Brass:style==1?Teal:WineEdge;
            float fade=Clamp01(left*4)*(ReduceFlashes?.55f:1);
            float t=Time.time;
            Place(stamps.Glow,at+Up*.34f,Right,Square(2.34f),Alpha(hue,.58f*fade),Ground);
            for(int i=0;i<3;i++)
            {
                float u=Repeat(t*1.12f+i/3f,1);
                Place(stamps.Spark,at+Up*(.14f+u*1.6f)+Right*(.51f*Sin(i*2.1f+t*2.5f)),Up,
                    new Vector2(.22f,.052f),Alpha(hue,Sin(u*PI)*fade),Front);
            }
            if(style==0)for(int k=0;k<count;k++)
            {
                Vector2 p=marks[k];
                for(int j=0;j<3;j++)
                {
                    Vector2 axis=Turn(Right,27+k*70+j*120);
                    Vector2 elbow=p+axis*.49f;
                    Place(Pixel,(p+elbow)*.5f,axis,new Vector2(.51f,.058f),Alpha(Hot,fade),Edge);
                    Vector2 dir=Turn(axis,-38);
                    Place(stamps.Lance,elbow+dir*.37f,dir,new Vector2(.78f,.085f),Alpha(Brass,fade),Edge);
                }
            }
            if(style==2)for(int i=0;i<blades;i++)
            {
                var ray=Turn(Right,i*120+t*166);
                Vector2 dir=Vector2.Perpendicular(ray);
                Vector2 p=at+Up*.73f+new Vector2(ray.x*.94f,ray.y*.46f);
                int layer=ray.y>0?Edge:Front;
                Place(stamps.Diamond,p,dir,new Vector2(.96f,.19f),Alpha(WineEdge,fade),layer);
                Place(stamps.Lance,p,dir,new Vector2(.78f,.068f),Alpha(Silk,fade),layer+1);
                Place(Pixel,p-dir*.28f,ray,new Vector2(.34f,.057f),Alpha(WineEdge,fade),layer);
                Place(stamps.Lance,p-dir*.53f,dir,new Vector2(.65f,.081f),Alpha(WineEdge,.64f*fade),layer);
            }
            while(drawnChorus>used)chorus[--drawnChorus].enabled=false;
            drawnChorus=used;
        }

        Material moon;
        readonly (SpriteRenderer layer,float start,float duration,Vector2 origin,Vector2 aim,float alpha)[] doubles=new (SpriteRenderer,float,float,Vector2,Vector2,float)[8];
        int nextDouble;
        bool hasDoubles;

        void DrawDoubles()
        {
            if(!hasDoubles)return;
            hasDoubles=false;
            for(int i=0;i<doubles.Length;i++)
            {
                ref var d=ref doubles[i];
                if(!d.layer || d.duration<=0)continue;
                var elapsed=Time.time-d.start;
                if(elapsed>=d.duration){d.layer.enabled=false;d.duration=0;continue;}
                hasDoubles=true;
                if(elapsed<0)continue;
                float u=elapsed/d.duration;
                var c=moon?Color.white:Frost;
                Show(d.layer,d.layer.sprite,d.origin+d.aim*(elapsed*2.1f),Right,Vector2.one,
                    Alpha(c,d.alpha*(1-u*u)),Edge+2);
            }
        }

        internal void GhostPose(Sprite pose,Vector2 at,Vector2 aim,int i,float delay,bool riposte)
        {
            float gap=delay*.5f;
            var p=at+aim*((i-2)*.15f)+Up*.09f;
            float a=(i==3?.38f:riposte?.84f:.7f)*(ReduceFlashes?.65f:1);
            if(i==0)Emit(stamps.Glow,at+Up*.88f,Right,Square(2.72f),Alpha(Teal,a),.32f,Edge,from:.63f,to:1);
            if(!pose)return;
            if(!moon)
            {
                var shader=Resources.Load<Shader>("MoonDouble");
                if(shader && shader.isSupported)moon=new Material(shader);
            }
            var layer=doubles[nextDouble].layer??Layer("Moon double");
            if(moon)layer.sharedMaterial=moon;
            layer.sprite=pose;
            layer.enabled=false;
            doubles[nextDouble]=(layer,Time.time+i*gap,i==3?.15f:gap*1.25f,p,aim,a);
            nextDouble=(nextDouble+1)%doubles.Length;
            hasDoubles=true;
        }

        internal void SplitStone(Vector2 p,Vector2 aim,float radius,CampField field)
        {
            for(int i=0;i<4;i++)
            {
                var ray=Turn(aim,i*90+18);
                var a=p+ray*radius*.46f;
                var b=a+Turn(ray,-32)*radius*.5f;
                if(!field.Clear(p,a))continue;
                Emit(Pixel,(p+a)*.5f,ray,new Vector2(radius*.46f,.075f),Hot,.24f,Edge,from:1,to:1);
                if(field.Clear(p,b))Emit(stamps.Lance,(a+b)*.5f,b-a,new Vector2(radius*.55f,.12f),
                    Brass,.22f,Edge,from:1,to:.88f,delay:.04f);
            }
        }

        internal void RuptureStone(ChargePattern cut,CampField field)
        {
            for(int i=0;i<6;i++)
            {
                var ray=Turn(cut.Aim,i*60);
                Vector2 p=cut.Origin+ray*(cut.Length*.73f);
                if(!field.Clear(cut.Origin,p))continue;
                Emit(stamps.Stone,p,ray,Square(.19f),Brass,.32f,Edge,ray*1.3f+Up*4,16,130);
                Emit(stamps.Lance,p+Up*.22f,Up,new Vector2(1.2f,.16f),Hot,.17f,Edge,Up*1.6f);
            }
        }

        internal void BloodWake(Vector2 p,Vector2 dir)
        {
            var side=Vector2.Perpendicular(dir)*.56f;
            for(int s=-1;s<=1;s+=2)
            {
                Vector2 at=p+side*s+Up*.43f;
                Emit(stamps.Lance,at,dir,new Vector2(1.05f,.139f),WineEdge,.16f,Edge,dir*2.9f,from:1,to:.56f);
                Emit(stamps.Diamond,at+dir*.33f,dir,new Vector2(.53f,.083f),Silk,.098f,Front,dir*3.6f);
            }
        }

        internal void SpectralStroke(ChargePattern cut,CampField field,bool ghost)
        {
            float length=cut.Length;
            while(length>.1f && !field.Clear(cut.Origin,cut.Origin+cut.Aim*length))length-=.12f;
            if(length<.1f)return;
            Color hue=ghost?Teal:WineEdge;
            var center=cut.Origin+cut.Aim*(length*.5f)+Up*.46f;
            Emit(stamps.Lance,center,cut.Aim,new Vector2(length,.34f),hue,.19f,Edge,from:1,to:.85f);
            Emit(stamps.Lance,center,cut.Aim,new Vector2(length,.07f),Frost,.13f,Front,from:1,to:.68f);
            if(!ghost)Emit(stamps.Diamond,center,cut.Aim,new Vector2(.79f,.18f),WineEdge,.18f,Front,
                cut.Aim*(length*4),from:1,to:.45f);
        }
    }
}
