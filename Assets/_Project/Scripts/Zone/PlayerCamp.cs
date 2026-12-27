using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Zone
{
    // The camp and the forest share steering, cover and defense. The forest
    // accelerates attacks without editing the character or weapon assets.
    public partial class Player
    {
        bool WoodsCombat => Field?.Woods==true;
        bool UseForestRoutes => InForest && Field==null;
        float DaggerReach => Character.attackRange+(WoodsCombat ? .41f : 0);
        public Vector2 CampCameraKick { get; set; }
        public bool CampRolling => Field!=null && State==ActionState.Roll;
        public float RollCooldown01 => Mathf.Clamp01((rollReady-Time.time)/RollInterval);
        public float DefenseCooldown01 => Mathf.Clamp01((nextDodge-Time.time)/(Crimson ? GuardInterval : dodgeTime+dodgeCooldown));
        public bool CampChargeCovers(Vector2 feet)
        {
            if (Field==null || Dead || !chargedSkill || ChargeTier<=0 ||
                (State!=ActionState.Charging && State!=ActionState.ChargeRelease)) return false;
            return CurrentCharge().Contains(feet,Field);
        }

        public float CampSkillSeconds => SkillCooldownSeconds(0);

        const float RollDuration=.34f, RollInterval=.94f;
        bool CampInvulnerable => CampRolling && Time.time-stateStart<.19f;
        InputAction roll;
        CampRollView campRollView;
        float rollReady, rollIntent, rollAdvance, daggerReady, guardReady, flinchUntil;
        Vector2 rollAim, steering, recoilDir;

        void ResetCampMotion()
        {
            steering=Vector2.zero;
            flinchUntil=rollIntent=0;
            if (Field!=null && body) body.transform.localPosition=Vector3.zero;
            campRollView?.Hide();
        }

        void ResetCampRun()
        {
            rollReady=daggerReady=guardReady=0;
            CampCameraKick=Vector2.zero;
            roll=null;
        }

        void CampSwap(CharacterData next, bool instant)
        {
            // Preserve each form's defense clock and carry movement through a swap.
            // An equipment change has no invincibility frames, even on repeated presses.
            if (Crimson) guardReady=nextDodge;
            else daggerReady=nextDodge;
            var moving=steering;
            Apply(next);
            nextDodge=Crimson ? guardReady : daggerReady;
            steering=moving;
            transformingUntil=0;
            if (instant) return;
            Fx.ChangeForm(transform.position,Transformed,.19f);
            GameSound.Play("Draw", .42f, Transformed ? .89f : 1.17f);
        }

        Vector2 CampSteering(Vector2 command)
        {
            bool reverse=Vector2.Dot(command,steering)<0;
            float rate=reverse ? 31 : command.sqrMagnitude<.001f ? 22 : 15;
            steering=Vector2.MoveTowards(steering,command,Time.deltaTime*rate);
            if (Time.time<flinchUntil) return steering*Mathf.Lerp(1,.27f,(flinchUntil-Time.time)/.12f);
            return steering;
        }

        void CampWalk(Vector2 input,float speed)
        {
            Vector2 before=transform.position;
            Move(input*(Character.moveSpeed*Time.deltaTime*speed));
            strideStep=(Vector2)transform.position-before;
        }

        void CampHeavyStep(Vector2 input)
        {
            float age=Time.time-stateStart;
            // Settle both the aim and the strike position before the blade lands.
            if (State==ActionState.Windup)
            {
                float t=age/windup;
                if (t<(WoodsCombat ? .49f : .36f)) attackAim=CampMeleeAim(facing,heavy.Range);
                float along=Vector2.Dot(input,attackAim);
                if (along>0) input-=attackAim*(along*(WoodsCombat ? .6f : .72f));
                CampWalk(input,WoodsCombat ? Mathf.Lerp(.73f,0,Mathf.InverseLerp(.26f,.71f,t))
                    : Mathf.Lerp(.48f,.08f,Mathf.InverseLerp(.22f,.8f,t)));
                if (t<.56f) PlanHeavyTravel();
            }
            else if (WoodsCombat && BladeStyle==0 && !chargedSkill && State==ActionState.Impact && age>=GuardAfterImpact)
                CampWalk(input,.50f);
            else if (State==ActionState.Recover && WoodsCombat && BladeStyle==0 && !chargedSkill)
                CampWalk(input,Mathf.Lerp(.82f,1f,Mathf.Clamp01(age/.060f)));
            else if (State==ActionState.Recover)
                CampWalk(input,WoodsCombat ? Mathf.Lerp(.62f,1,Mathf.InverseLerp(0,.55f,age/RecoveryDuration))
                    : Mathf.Lerp(.27f,.88f,Mathf.InverseLerp(0,.72f,age/RecoveryDuration)));
        }

        Vector2 CampPreview() => Field.Slide(transform.position,attackAim*(heavyDistance-heavyAdvance));

        Vector2 CampDaggerStep(Vector2 input,bool pressed)
        {
            if (!combo.Active && !pressed && !AttackHeld) return input;
            if (hitPause>0) return Vector2.zero;
            var forward=combo.Active ? attackAim : facing;
            // Blend into the lunge instead of blocking the forward key for an entire attack.
            if (!combo.Active || combo.Step==1 && combo.InWindup ||
                linkedEnemy && !linkedEnemy.Dead && (linkedEnemy.transform.position-transform.position).sqrMagnitude<1.44f)
                input-=forward*Mathf.Max(0,Vector2.Dot(input,forward));
            return input;
        }

        bool CampLink(Vector2 offset)
        {
            if (Field==null) return true;
            return Field.AimAssist && Vector2.Dot(facing,offset.normalized)>(UsingGamepad ? .48f : .81f) &&
                   Field.Clear(transform.position,(Vector2)transform.position+offset);
        }

        Vector2 CampMeleeAim(Vector2 requested,float reach)
        {
            if (Field==null || !Field.AimAssist || !UsingGamepad) return requested;
            float best=.89f;
            Vector2 result=requested;
            foreach (var target in Enemy.Alive)
            {
                if (!target || target.Dead) continue;
                Vector2 delta=target.transform.position-transform.position;
                if (delta.sqrMagnitude>reach*reach) continue;
                float score=Vector2.Dot(delta.normalized,requested)-.012f*delta.magnitude;
                if (score<=best || !Field.Clear(transform.position,target.transform.position)) continue;
                best=score;
                result=Vector2.Lerp(requested,delta.normalized,.66f).normalized;
            }
            return result;
        }

        bool CampRollInput(Vector2 movement)
        {
            roll ??= attack.actionMap.FindAction("CampRoll");
            if (roll==null) return false;
            if (!CampRolling && roll.WasPressedThisFrame())
            {
                UsingGamepad=roll.activeControl?.device is Gamepad;
                // A late tap may wait for the committed hit. Remember both
                // the button and its direction even if the stick recenters.
                rollAim=movement.sqrMagnitude>.04f ? movement.normalized : facing;
                rollIntent=Time.time+(WoodsCombat ? .20f : .14f);
            }
            if (CampRolling)
            {
                float t=Mathf.Clamp01((Time.time-stateStart)/RollDuration);
                if (t>.57f)
                {
                    if (attack.WasPressedThisFrame()) tapUntil=Time.time+.16f;
                    if (skill.WasPressedThisFrame()) skillIntentUntil=Time.time+.16f;
                    if (dodge.WasPressedThisFrame()) bufferedGuardUntil=Time.time+.16f;
                }
                float distance=2.58f*t*(1.58f-.58f*t);
                Vector2 before=transform.position;
                Move(rollAim*(distance-rollAdvance));
                TrailBlood(before,transform.position,t>=1);
                rollAdvance=distance;
                if (t<1) return true;
                campRollView?.Hide();
                if(WoodsCombat && BladeStyle==2)
                {
                    crossUntil=Time.time+.56f;
                }
                Enter(ActionState.Free);
                Fx.Dust(transform.position,-rollAim);
                GameSound.Play("Step",.26f,.85f);
                return false;
            }
            if (Time.time>=rollIntent || Time.time<rollReady || State==ActionState.ChargeRelease ||
                State==ActionState.Impact && Time.time-stateStart<(WoodsCombat ? GuardAfterImpact : .09f) ||
                State==ActionState.Windup && Time.time-stateStart>DefenseCutoff(.54f)) return false;
            departure=transform.position;
            rollReady=Time.time+RollInterval;
            rollAdvance=rollIntent=0;
            counterUntil=tapUntil=skillIntentUntil=bufferedGuardUntil=0;
            counter=holdDeflection=waitingForCharge=false;
            consumedHold=skill.IsPressed();
            StopKnockback();
            ClearCharge();
            ResetMelee();
            Enter(ActionState.Roll);
            StartBloodRoll();
            Fx.Dust(transform.position,-rollAim);
            GameSound.Play("Air",.49f,.77f);
            return true;
        }

        void DrawCampRoll()
        {
            campRollView ??= new CampRollView(body);
            int row=DirectionIndex(rollAim);
            campRollView.Draw(row,rollAim,(Time.time-stateStart)/RollDuration,HoodDown);
            DrawEdge(-1,row);
            if (slash) slash.enabled=false;
            view?.Draw(hoodStride.Row,-1,false);
        }

        float SlamContact => WoodsCombat ? .057f+.014f*ChargeTier : .095f+.025f*ChargeTier;
        // An uncommitted long swing can still be abandoned. Once the last
        // 52 ms begin, finish contact and consume the buffered defense.
        float DefenseCutoff(float previous) => !WoodsCombat ? windup*previous :
            BladeStyle==0 ? Mathf.Max(windup*.69f,windup-.052f) : windup*.69f;
        float GuardAfterImpact => InstantR ? (castPattern==RSkillKind.Dash ? .088f : .038f)
            : chargedSkill ? SlamContact : WoodsCombat ? Mathf.Min(BladeStyle==0?.026f:.044f,heavy.HoldTime) : heavy.HoldTime;
        internal static float CampSlamPause(int tier,CampField field) =>
            field.Woods ? .037f+.012f*tier : .066f+.018f*tier;
        int CampForce(int step) => step switch {
            // The third stab must leave its target inside the follow-up reap.
            1=>1, 2 or 3=>2, 0 when !counter && heavyStep<3=>2, _=>3
        };
        float CampPause(int step) => WoodsCombat ? step switch {
            1=>.022f, 2=>.028f, 3=>.034f, 4=>.038f,
            0 when BladeStyle==2 => heavyStep==3 ? .018f : .012f,
            0 when BladeStyle==1 => counter ? .039f : heavyStep==3 ? .025f : .019f,
            _=>counter || heavyStep==3 ? .048f : heavyStep==2 ? .036f : .031f
        } : step switch {
            1=>.044f, 2=>.058f, 3=>.078f, 4=>.083f,
            _=>counter || heavyStep==3 ? .105f : heavyStep==2 ? .074f : .061f
        };

        void CampStrike(int step,Vector2 origin,Vector2 end,Vector2 aim,float range,float arc,float power)
        {
            if (step==1)
            {
                var travel=end-origin+aim*Mathf.Min(range,1.05f);
                Field.Strike(origin,travel.normalized,travel.magnitude,1.34f,true,power,1,byPlayer:true);
                return;
            }
            if (step==2) arc=Mathf.Min(arc,108);
            if (step==3) arc=Mathf.Min(arc,78);
            Field.Strike(end,aim,range,arc,false,power,CampForce(step),byPlayer:true);
        }

        void CampContact(int step,Vector2 aim,Vector2 origin,int hits)
        {
            int force=CampForce(step);
            if (step is >=1 and <=3) hitPause=CampPause(step);
            if (WoodsCombat)
            {
                // One sound pair per swing. Contact with a crowd adds a higher
                // note and a longer trail, never a stack of bass hits or shakes.
                bool finisher=force==3;
                view?.Kick(aim,finisher ? 3 : step==0 ? 2 : 1);
                if(step==0)
                {
                    if(BladeStyle==2)
                    {
                        GameSound.Play("Blade",.36f,heavyStep==3 ? 1.28f : 1.51f);
                        GameSound.Play("Stab",.22f,1.32f);
                        return;
                    }
                    if(BladeStyle==1)
                    {
                        GameSound.Play(counter?"Steel":"Blade",counter?.48f:.40f,counter?1.52f:1.23f);
                        GameSound.Play("Chop",.16f,1.4f);
                        return;
                    }
                    GameSound.Play("Steel",counter ? .49f : hits>1 ? .39f : .32f,
                        counter ? 1.45f : heavyStep==2 ? 1.37f : heavyStep==3 ? 1.10f : 1.23f);
                    GameSound.Play("Chop",finisher ? .21f : .14f,finisher ? 1.19f : 1.35f);
                    return;
                }
                else if(step==2) GameSound.Play("Kick",.42f,1.18f);
                else if(step==4) GameSound.Play("Steel",.42f,1.28f);
                else GameSound.Play("Stab",.41f,step==3 ? 1.21f : 1.10f);
                if(step!=4 && hits>1) GameSound.Play("Steel",.21f,hits>2 ? 1.23f : 1.10f);
                return;
            }
            view?.Kick(aim,step==0 ? force+4 : force+1);
            if (force==3) Fx.Dust(origin,-aim);
            if (step==0)
            {
                GameSound.Play("Hammer",.54f+heavyStep*.04f, counter ? 1.18f : 1.05f-heavyStep*.09f);
                GameSound.Play("Chop",.50f,1.15f-heavyStep*.09f);
            }
            else if (step==1) GameSound.Play("Stab",.65f,1.12f);
            else if (step==2) GameSound.Play("Kick",.73f,.88f);
            else
            {
                GameSound.Play("Chop",.58f, step==3 ? 1.19f : .91f);
                GameSound.Play(step==3 ? "Stab" : "Steel",.45f,step==3 ? .87f : 1.21f);
            }
        }

        void CampHurt(Vector2 dir)
        {
            recoilDir=dir.normalized;
            flinchUntil=Time.time+.12f;
            view?.Kick(recoilDir,4);
            Fx.Dust(transform.position,recoilDir);
            GameSound.Play("Fall",.29f,1.22f);
        }

        void CampFlinch()
        {
            if (flinchUntil<=0 || CampRolling) return;
            float t=Mathf.Clamp01((flinchUntil-Time.time)/.12f);
            body.transform.localPosition=recoilDir*(Mathf.Sin(t*Mathf.PI)*.085f);
            if (t<=0) flinchUntil=0;
        }
    }
}
