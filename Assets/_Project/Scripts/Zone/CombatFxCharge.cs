using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    sealed partial class CombatFx
    {
        SpriteRenderer[] secondRail;
        bool showingFork;

        void HideExtraGuide()
        {
            if (!showingFork) return;
            Hide(secondRail);
            showingFork=false;
        }

        static Color Moon(Color metal,int index) => Color.Lerp(metal,
            index==1 ? Frost : new Color32(189,159,255,255),.52f);

        // Each fork arm has its own clipped outline and filling edges.
        // The three shared diamonds are drawn only once at the feet.
        void ForkGuide(ChargePattern cut,CampField field,float progress,Color metal)
        {
            if (secondRail==null)
            {
                secondRail=new SpriteRenderer[charge.Length];
                for (int i=0;i<secondRail.Length;i++) secondRail[i]=Layer("Twin moon reach");
            }
            showingFork=true;
            for (int i=1;i<=2;i++)
            {
                var lines=i==1 ? charge : secondRail;
                var aim=i==1 ? cut.First : cut.Second;
                var tint=Moon(metal,i);
                if (CampBoundary(field,cut.Origin,aim,cut.Length,cut.HalfWidth,true,tint,progress,false,branch:i))
                    Hide(lines);
                else ChargeRails(lines,cut.Origin,aim,cut.Length,cut.HalfWidth,tint,cut.Tier,progress);
            }
        }

        public void Release(ChargePattern cut,CampField field)
        {
            Hide(charge);
            HideExtraGuide();
            HideBoundary();
            CastTrace(cut,field);
        }

        // Delayed attacks may resolve while the next charge preview is already up.
        internal void CastTrace(ChargePattern cut,CampField field,Temper? mark=null)
        {
            if (cut.Kind==RSkillKind.Strike)
                Slam(cut.Origin,cut.Aim,cut.Length,cut.HalfWidth,cut.Tier,field);
            else if (cut.Kind==RSkillKind.Ring)
                Spin(cut,field,mark);
            else if (cut.Kind==RSkillKind.Fork)
            {
                Color metal=cut.Tier==3 ? Ember : Steel(cut.Tier);
                Ribbon(cut,field,cut.First,Moon(metal,1),1);
                Ribbon(cut,field,cut.Second,Moon(metal,2),2);
            }
            else Ribbon(cut,field,cut.Aim,Teal,1);
        }

        void Spin(ChargePattern cut,CampField field,Temper? mark)
        {
            // Keep the solid red warning colour exclusive to the wolves.
            Color blade=mark switch
            {
                Temper.Cyclone=>new Color32(226,95,202,255),
                Temper.Shade=>new Color32(150,124,252,255),
                Temper.Plague=>new Color32(240,90,157,255),
                Temper.Rosethorn=>new Color32(255,157,208,255),
                Temper.Shatter or Temper.Coronation=>Brass,
                _=>Teal
            };
            Color rim=mark.HasValue ? Color.Lerp(blade,Silk,.69f) : Frost;
            float sign=Hand(cut.Aim);
            if (CampBoundary(field,cut.Origin,cut.Aim,cut.Length,360,false,mark.HasValue?blade:Silk,1,true,sign)) return;
            var circle=stamps.Arc(360);
            var span=Square(cut.Length/CombatStamps.SectorRadius);
            Emit(circle.guide,cut.Origin,cut.Aim,span,Alpha(rim,mark.HasValue?.49f:.74f),.18f,Ground,to:1,trail:true);
            for (int i=0;i<2;i++)
            {
                var axis=i==0 ? cut.Aim : -cut.Aim;
                Emit(circle.sweep,cut.Origin,axis,span,i==0 ? blade : mark.HasValue ? rim : Silk,
                    .244f,Ground+1,turn:-sign*84,from:.63f,to:1,flip:sign<0,trail:true);
                Emit(circle.edge,cut.Origin,axis,span,rim,.196f,Edge+1,
                    turn:-sign*84,from:.63f,to:1,flip:sign<0,trail:true);
            }
            for (int i=0;i<12;i++)
            {
                Vector2 ray=Turn(cut.Aim,-sign*i*30);
                var tangent=-sign*Vector2.Perpendicular(ray);
                Emit(stamps.Spark,cut.Origin+ray*(cut.Length*.91f),tangent,new Vector2(.47f,.073f),
                    mark.HasValue?blade:Silk,.161f,Edge+2,tangent*2.1f,delay:i*.008f);
            }
        }

        void Ribbon(ChargePattern cut,CampField field,Vector2 aim,Color color,int branch)
        {
            Vector2 origin=cut.Origin;
            float length=cut.Length,radius=cut.HalfWidth;
            if (CampBoundary(field,origin,aim,length,radius,true,color,1,true,branch:branch)) return;
            Vector2 mid=origin+aim*(length*.5f);
            Vector2 side=Vector2.Perpendicular(aim);
            Emit(stamps.Track,mid,aim,new Vector2(length,2*radius),Alpha(color,.83f),
                .166f,Ground,to:1,trail:true);
            Emit(stamps.Lance,mid,aim,new Vector2(length,radius*1.65f),Alpha(color,.52f),
                .205f,Ground+1,to:.96f);
            Emit(stamps.Lance,mid,aim,new Vector2(length,.15f),Silk,.17f,Edge+1,to:.91f);
            for (int i=1;i<=4;i++)
            {
                float t=i*.25f;
                Vector2 tip=origin+aim*(length*t);
                float size=Min(length*.19f,radius*.66f);
                for (int s=-1;s<=1;s+=2)
                {
                    Vector2 spread=side*(s*radius*.64f);
                    Emit(stamps.Lance,tip+(spread-aim*size)*.5f,spread+aim*size,
                        new Vector2((spread+aim*size).magnitude,.10f),i==4 ? Silk : color,
                        .143f,Edge+2,to:.72f,delay:(cut.Kind==RSkillKind.Dash?.13f:.06f)*t);
                }
            }
        }

        public void SwordEcho(Sprite pose,Vector2 feet,RSkillKind kind)
        {
            if (!pose) return;
            Color tint=kind==RSkillKind.Ring ? Silk : Teal;
            Emit(pose,feet,Right,Vector2.one,Alpha(tint,ReduceFlashes?.12f:.31f),.102f,Edge+4,to:1);
        }
    }
}
