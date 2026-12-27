using UnityEngine;
using DongHwa.Common;

namespace DongHwa.Zone
{
    // Direct contacts include both physical blades. R echoes and relic procs do not build marks.
    public partial class Enemy
    {
        int pressure, wounds;
        float braceUntil, bleedUntil, exposedUntil;
        internal int Pressure => Time.time<braceUntil ? pressure : 0;
        internal int Blood => Time.time<bleedUntil ? wounds : 0;
        internal bool Exposed => Time.time<exposedUntil;
        internal string BladeMark => OffGuard ? "빈틈" : Exposed ? "붕괴" : Pressure>0 ? (Pressure==1?"균열 I":"균열 II") :
            Blood==2 ? "혈흔 II" : Blood==1 ? "혈흔 I" : "";

        internal float CrushGuard(int force)
        {
            if(Exposed)
            {
                exposedUntil=0;
                return 1.42f;
            }
            pressure=Pressure+force;
            braceUntil=Time.time+2.8f;
            if(pressure<3) return 1;
            pressure=0;
            exposedUntil=Time.time+1.85f;
            // The king takes extra damage but keeps his phase and attack state.
            if(!King && !Leaping && !Calling) Interrupt(.64f);
            return 1;
        }

        internal float CutVein(bool special)
        {
            int before=Blood;
            bleedUntil=Time.time+2.4f;
            wounds=before+1;
            if(special && before>0 || wounds>=3)
            {
                wounds=0;
                return special ? 1+before*.14f : 1.39f;
            }
            return 1;
        }
    }

    public partial class Player
    {
        bool parryCast;
        int lastSteelSound=-1;
        bool countedRiposte;
        public int GuardBreaks {get;private set;}
        public int Ripostes {get;private set;}
        public int Ruptures {get;private set;}
        internal float BladeContact(Enemy foe,Vector2 axis,bool special,int force)
        {
            if(!WoodsCombat || !Crimson || foe.Dead || foe.RoyalScenePlaying) return 1;
            float factor;
            switch(BladeStyle)
            {
                case 1:
                    if(!(special?parryCast:counter))return TemperContact(foe,axis,!special && heavyStep==3);
                    factor=special?1.40f:1.28f;
                    if(!countedRiposte){ Ripostes++; countedRiposte=true; }
                    break;
                case 2:
                    factor=foe.CutVein(special);
                    if(factor>1)Ruptures++;
                    break;
                default:
                    factor=foe.CrushGuard(force);
                    if(foe.Exposed)GuardBreaks++;
                    break;
            }
            if(factor>1 || BladeStyle==0 && foe.Exposed)
            {
                Fx.Signature(foe.transform.position,axis,BladeStyle);
                if(Time.frameCount!=lastSteelSound)
                {
                    lastSteelSound=Time.frameCount;
                    GameSound.Play(BladeStyle==0?"Hammer":BladeStyle==1?"Steel":"Chop",.35f,
                        BladeStyle==0?.78f:BladeStyle==1?1.38f:1.14f);
                }
            }
            return factor*TemperContact(foe,axis,BladeStyle==0?foe.Exposed:factor>1,BladeStyle==1);
        }
    }

    sealed partial class CombatFx
    {
        // Trace the interior of the physical lanes. Do not paint through
        // barriers, or across the space between the two fork arms.
        internal void Etch(ChargePattern cut,CampField field,int style,bool counter)
        {
            if(field?.Woods!=true) return;
            Color ink=style==0 ? Brass : style==1 ? counter ? Frost : Teal : new Color(1,.15f,.28f);
            bool ring=cut.Kind==RSkillKind.Ring;
            int count=ring ? 12 : 8;
            int arms=cut.Kind==RSkillKind.Fork ? 2 : 1;
            for(int branch=0;branch<arms;branch++)
            {
                var axis=branch==0 ? cut.First : cut.Second;
                for(int i=0;i<count;i++)
                {
                    float t=(i+.5f)/count;
                    var ray=ring ? Turn(axis,360*t) : axis;
                    var side=Vector2.Perpendicular(ray);
                    float sign=i%2==0?1:-1;
                    float reach=ring ? cut.Length*.79f : t*cut.Length;
                    float span=ring ? 0 : cut.HalfWidth*(style==2 ? Mathf.Sin(t*6.283f)*.56f : style==0 ? .23f : .12f);
                    var point=cut.Origin+ray*reach+side*span*sign;
                    if(!cut.Contains(point,field))continue;
                    Vector2 stroke=style==0 ? (ray+side*sign).normalized : ring ? side : ray;
                    float lag=t*.12f;
                    float scale=style==0?.47f:style==2?.71f:.94f;
                    Emit(style==0?stamps.Spark:stamps.Lance,point,stroke,
                        new Vector2(scale,.07f),Alpha(ink,ReduceFlashes?.36f:.85f),
                        .18f,Ground+3,stroke*.68f,delay:lag,to:.22f);
                }
            }
        }

        internal void Crossing(Vector2 feet,Vector2 axis,float reach,CampField field)
        {
            var crossing=feet+axis*(reach*.54f);
            if(!field.Clear(feet,crossing))return;
            for(int i=-1;i<=1;i+=2)
            {
                var ray=Turn(axis,42*i);
                var length=reach*.96f;
                while(length>.18f && (!field.Clear(feet,crossing+ray*(length*.5f)) ||
                    !field.Clear(feet,crossing-ray*(length*.5f))))length*=.65f;
                Emit(stamps.Lance,crossing,ray,new Vector2(length,.15f),i<0?Silk:Teal,
                    .187f,Front,delay:i<0?0:.055f,from:.88f,to:1.03f);
            }
        }

        internal void Signature(Vector2 feet,Vector2 forward,int weapon)
        {
            var p=feet+Vector2.up*.72f;
            var hue=weapon==0 ? new Color(1,.67f,.26f) : weapon==1 ? new Color(.41f,.95f,1) : new Color(1,.13f,.26f);
            int rays=ReduceFlashes?2:weapon==0?6:4;
            for(int i=0;i<rays;i++)
            {
                Vector2 axis=Turn(forward,weapon==0?i*360f/rays:weapon==1?i*5-7:45+90*i);
                var size=weapon==0?new Vector2(.48f,.14f):new Vector2(weapon==1?1.62f:.92f,.09f);
                Emit(stamps.Lance,p+axis*.14f,axis,size,hue,.21f,Front+1,axis*(weapon==1?5:3),from:1,to:.12f,delay:.042f);
            }
        }
    }
}
