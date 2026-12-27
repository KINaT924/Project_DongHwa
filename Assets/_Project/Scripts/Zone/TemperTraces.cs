using UnityEngine;

namespace DongHwa.Zone
{
    sealed partial class CombatFx
    {
        // Embellishments only. Reuse the damage geometry and the existing particle pool.
        internal void SealTrace(ChargePattern cut,CampField field,Temper mark)
        {
            var axis=cut.Aim;
            var side=Vector2.Perpendicular(axis);
            var at=cut.Origin;
            if(mark==Temper.Fault || mark==Temper.Shatter)
            {
                Etch(cut,field,0,false);
                return;
            }
            if(mark==Temper.Blitz || mark==Temper.Moonbeam)
            {
                Filament(cut,field,mark==Temper.Moonbeam,false);
                return;
            }
            if(mark==Temper.Phantom)
            {
                Emit(stamps.Glow,at+axis*.53f,Up,new Vector2(2.1f,1),Alpha(Teal,.43f),.22f,Edge,axis*2);
                return;
            }
            if(mark==Temper.Coronation)
            {
                for(int i=0;i<5;i++)
                {
                    float t=(i+.5f)/5;
                    var point=cut.Kind==RSkillKind.Ring ? at+Turn(axis,360*t)*cut.Length*.53f :
                        at+(cut.Kind==RSkillKind.Fork && i%2==1?cut.Second:cut.First)*(cut.Length*t);
                    if(!cut.Contains(point,field))continue;
                    float lag=t*.11f;
                    Emit(stamps.Lance,point+Up*.87f,Up,new Vector2(2.36f,.22f),Hot,.22f,Front,-Up*4.4f,from:1,to:.42f,delay:lag);
                    Emit(stamps.Lance,point+Up*1.47f,Right,new Vector2(.85f,.16f),Brass,.22f,Front,-Up*4.4f,from:1,to:.42f,delay:lag);
                }
                return;
            }
            bool thorn=mark==Temper.Rosethorn;
            bool spin=mark is Temper.Shade or Temper.Cyclone;
            Color wine=mark==Temper.Shade?new Color(.75f,.47f,1):new Color(1,.33f,.69f);
            int rays=ReduceFlashes?6:14;
            for(int i=0;i<rays;i++)
            {
                var ray=Turn(axis,360f*i/rays);
                var point=at+ray*(cut.Length*(thorn?.68f:spin?.84f:.48f));
                if(!cut.Contains(point,field))continue;
                var vector=spin?Vector2.Perpendicular(ray):thorn?(Up+ray*.35f).normalized:ray;
                Emit(stamps.Lance,point,vector,new Vector2(thorn?1.87f:1.14f,.17f),
                    i%3==0 ? Silk : wine,thorn?.33f:.22f,thorn?Front:Edge+3,
                    vector*(thorn?1.4f:spin?2f:3f),turn:spin?48:0,from:1,to:.18f,delay:spin?i*.004f:i*.007f);
            }
        }

        // Small, tapered strokes leave red attack telegraphs visible through overlapping echoes.
        void Filament(ChargePattern cut,CampField field,bool moon,bool resonating)
        {
            var side=Vector2.Perpendicular(cut.Aim);
            int steps=ReduceFlashes?5:10;
            Color ice=Alpha(moon?Frost:Teal,ReduceFlashes?.45f:.88f);
            for(int i=0;i<steps;i++)
            {
                float t=(i+.5f)/steps;
                float y=2*t-1;
                float curve=1-y*y;
                var center=cut.Origin+cut.Aim*(t*cut.Length);
                var tip=cut.Origin+cut.Aim*(cut.Length*(.72f+curve*.22f))+side*(y*cut.HalfWidth);
                if(cut.Contains(center,field))
                    Emit(stamps.Lance,center,cut.Aim,new Vector2(cut.Length*1.75f/steps,.045f+curve*.055f),
                        ice,.19f,Ground+3,from:1,to:.45f,delay:t*.042f);
                for(int k=-1;k<=1;k+=2)
                {
                    if(moon && k<0)continue;
                    var p=moon?tip:center+side*(k*cut.HalfWidth*curve*.82f);
                    if(!cut.Contains(p,field))continue;
                    var tangent=moon?side*cut.HalfWidth-cut.Aim*(.44f*y*cut.Length):
                        cut.Aim*cut.Length-side*(3.28f*y*k*cut.HalfWidth);
                    Emit(stamps.Lance,p,tangent.normalized,new Vector2(tangent.magnitude*(moon?3.5f:1.85f)/steps,.092f),
                        ice,.22f,Edge+1,cut.Aim*.6f,from:1,to:.37f,delay:moon?.036f:t*.065f);
                    if(resonating && i%3==1 && !ReduceFlashes)
                        Emit(stamps.Spark,p,side,new Vector2(.36f,.085f),Silk,.21f,Edge+2,side*k*1.3f,delay:.06f);
                }
            }
        }

        internal void ChordTrace(ChargePattern cut,CampField field,Temper art,int blade)
        {
            if(blade==1 && cut.Kind!=RSkillKind.Ring)
            {
                Filament(cut,field,art==Temper.Moonbeam,true);
                return;
            }
            if(art==Temper.Coronation || art==Temper.Rosethorn) SealTrace(cut,field,art);
            Color hue=blade==0?Brass:blade==1?Frost:new Color32(255,109,149,255);
            bool ring=cut.Kind==RSkillKind.Ring;
            int count=ReduceFlashes?8:16;
            for(int i=0;i<count;i++)
            {
                float t=(i+.5f)/count;
                var ray=ring?Turn(cut.Aim,t*360):cut.Aim;
                var side=Vector2.Perpendicular(ray);
                int sign=i%2==0?1:-1;
                var p=ring?cut.Origin+ray*(cut.Length*.81f):
                    cut.Origin+ray*(t*cut.Length)+side*(cut.HalfWidth*.52f*sign);
                if(!cut.Contains(p,field))continue;
                var axis=blade==0?(ray+side*(sign*.58f)).normalized:side;
                Emit(stamps.Lance,p,axis,new Vector2(blade==0?1.24f:cut.Length*.53f,.125f),
                    Alpha(hue,ReduceFlashes?.48f:.94f),.25f,Ground+4,
                    blade==0?ray*1.2f:side*2.5f,turn:blade==0?0:38,from:1,to:.2f,delay:t*.068f);
                if(i%3==0 && !ReduceFlashes)
                    Emit(stamps.Spark,p,Up,new Vector2(.38f,.14f),Silk,.28f,Edge,Up*2,delay:.05f);
            }
        }

        internal void Toll(Vector2 at,bool bell)
        {
            if(bell)
            {
                Emit(stamps.Ring,at,Right,new Vector2(5.4f,3.8f),Frost,.55f,Edge,from:.12f,to:1);
                Emit(stamps.Ring,at,Right,new Vector2(4,2.6f),Teal,.63f,Edge,from:.08f,to:1,delay:.18f);
            }
            else
            {
                for(int i=-1;i<=1;i++)
                    Emit(stamps.Lance,at+Right*i*.69f+Up,Up,new Vector2(2.7f,.19f),
                        Ember,.24f,Front,-Up*4f,delay:.04f*(i+1));
            }
        }
    }
}
