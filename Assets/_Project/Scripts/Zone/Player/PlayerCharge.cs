using System.Collections.Generic;
using DongHwa.Common;
using UnityEngine;

namespace DongHwa.Zone
{
    public partial class Player
    {
        // Freeze the equipped pattern and grade for this press. The two
        // charged attacks keep the last aim shown before releasing R.
        RSkillKind castPattern;
        int castLevel;
        const float DashTime=.16f;
        readonly HashSet<Enemy> dashTargets=new();
        Vector2 dashOrigin;
        bool dashFinished;
        float dashTravel,dashPower,echoAt;
        bool InstantR => chargedSkill && castPattern is RSkillKind.Ring or RSkillKind.Dash;

        void CaptureRSlot()
        {
            crossUntil=0;
            parryCast=WoodsCombat && BladeStyle==1 && CounterReady;
            castPattern=RSkill;
            castLevel=RLevel;
            SelectStroke(true);
        }

        ChargePattern CurrentCharge() =>
            new(chargedSkill,transform.position,attackAim,ChargeTier,Field,castPattern,castLevel);

        ChargePattern DashCut(float reach) =>
            new(chargedSkill,dashOrigin,attackAim,1,Field,castPattern,castLevel,reach);

        void BeginInstant()
        {
            attackAim=facing;
            direction=DirectionIndex(attackAim);
            consumedHold=true;
            holdDeflection=false;
            echoAt=0;
            dashRefund=castPattern==RSkillKind.Dash && castLevel>=2 && !bonusDash;
            bonusDash=false;
            StartCooldown(0,chargedSkill);
            Enter(ActionState.Impact);
            GameSound.Play("Air",.51f,castPattern==RSkillKind.Ring ? 1.05f : 1.28f);
            if (castPattern==RSkillKind.Ring)
            {
                crimsonFrame=9;
                var ring=new ChargePattern(chargedSkill,transform.position,attackAim,1,Field,castPattern,castLevel);
                Fx.Release(ring,Field);
                Fx.Etch(ring,Field,BladeStyle,parryCast);
                int hits=skills.Strike(ring,chargedSkill,SkillPower,UseForestRoutes,false,Field);
                FinishArt(ring,SkillPower,hits>0);
                impactHold=hits==0 ? .038f : .057f;
                if (hits!=0) InstantContact();
                return;
            }

            // Stop at the first footprint that a boot cannot occupy. A dash
            // is straight and must not slide around a trunk or through wood
            // that breaks on the final hit.
            StopKnockback();
            dashFinished=false;
            dashTargets.Clear();
            dashOrigin=transform.position;
            dashPower=SkillPower;
            impactHold=DashTime;
            dashTravel=0;
            float reach=DashCut(float.MaxValue).Length;
            int steps=Mathf.CeilToInt(reach/.095f);
            for (int i=1;i<=steps;i++)
            {
                float distance=reach*i/steps;
                Vector2 at=dashOrigin+attackAim*distance;
                if (Field!=null ? !Field.Stand(at,.30f) : InForest ? !ForestMap.CanStand(at)
                    : ZoneRun.ClampToRoom(at,WalkBounds)!=at) break;
                dashTravel=distance;
            }
            var trace=DashCut(dashTravel+.41f);
            Fx.Release(trace,Field);
            Fx.Etch(trace,Field,BladeStyle,parryCast);
            TickDash(0);
        }

        void TickDash(float elapsed)
        {
            float t=Mathf.Clamp01(elapsed/DashTime);
            crimsonFrame=26+Mathf.Min(4,(int)(t*5));
            if (finishing) return;
            float distance=dashTravel*t*(1.52f-.52f*t);
            Vector2 destination=dashOrigin+attackAim*distance;
            Move(destination-(Vector2)transform.position);
            // Evaluate all crossed positions even on a long frame. Each unit
            // can be cut only once. The fang bonus belongs to this entire cast.
            bool first=dashTargets.Count==0;
            int hits=skills.Strike(DashCut(distance+.41f),chargedSkill,dashPower,UseForestRoutes,false,
                Field,dashTargets,breakProps:t>=1);
            if (first && hits>0) InstantContact();
            if(t>=1 && !dashFinished)
            {
                dashFinished=true;
                FinishArt(DashCut(distance+.41f),dashPower,dashTargets.Count>0);
                dashRefund=false;
            }
        }

        void InstantContact()
        {
            SpendFang();
            GameSound.Play("Steel",.41f,castPattern==RSkillKind.Ring ? 1.16f : 1.39f);
            view?.Kick(attackAim,2);
        }

        Vector2 InstantFacing()
        {
            if (castPattern==RSkillKind.Dash || State!=ActionState.Recover) return attackAim;
            float t=Mathf.Clamp01((Time.time-stateStart)/RecoveryDuration);
            float theta=(attackAim.x<0 ? 1 : -1)*2*Mathf.PI*t;
            return attackAim*Mathf.Cos(theta)+Vector2.Perpendicular(attackAim)*Mathf.Sin(theta);
        }

        void DrawChargeTrace()
        {
            int contact=GreatswordCut.Charge+GreatswordCut.Slam;
            if (InstantR)
            {
                contact=castPattern==RSkillKind.Dash ? 30 : 9;
                if (Time.time>=echoAt && (State==ActionState.Impact || castPattern==RSkillKind.Ring))
                {
                    Fx.SwordEcho(body.sprite,transform.position,castPattern);
                    echoAt=Time.time+.03f;
                }
            }
            Fx.BladeTrail(transform.position,hoodStride.Row,crimsonFrame,chargedSkill ? contact : heavy.Contact);
        }
    }
}
