using DongHwa.Common;
using UnityEngine;
using Act = DongHwa.Zone.KingView.Act;

namespace DongHwa.Zone
{
    sealed partial class KingBattle
    {
        const float HuntAt=.60f, BreakAt=.25f;
        const float RaiseTime=1f, WaveTime=.79f;
        KingRift rift;
        bool retired, groundNext, firstRift, changeSide;
        int ordinaryStrikes, charges;
        float brokenAt, previousRange;
        bool paired => charges>0;
        public int RoyalPhase { get; private set; }
        public bool BreakingCrown => RoyalPhase==3 && !self.Dead && !retired && Time.time-brokenAt<.72f;
        public string RoyalCue
        {
            get
            {
                if (retired || self.Dead || RoyalPhase<2) return null;
                if (act is Act.RiftWindup or Act.Rift) return "지면 파열";
                if (BreakingCrown) return "왕관 파손";
                if (paired && !Staggered) return charges==2 ? "연속 돌진  1 / 2" : "연속 돌진  2 / 2";
                if (!firstRift && (act==Act.Call || called || !WindingUp && !Striking)) return "늑대 협공";
                return null;
            }
        }

        // Reserve the floor once the scouts have had time to close. A wolf
        // already mid-attack still completes its own warning and contact.
        bool ReservesOpening => paired || (groundNext && called && act!=Act.Call &&
            (firstRift || Time.time-lastHunt>=.80f));

        void PrepareThrone()
        {
            RoyalPhase=1;
            rift=new KingRift();
        }

        // Hit reactions can cross two thresholds in a single frame. Queue
        // the hunt before breaking the crown, even if the blow jumps past
        // 25%. Never clamp HP or replace a locked tell or a parry stagger.
        void ReadHealth()
        {
            if (RoyalPhase==1 && self.Hp<=self.MaxHp*HuntAt)
            {
                RoyalPhase=2;
                groundNext=true;
            }
            if (RoyalPhase!=2 || !firstRift || self.Hp>self.MaxHp*BreakAt) return;
            RoyalPhase=3;
            brokenAt=Time.time;
            GameSound.Play("Steel",.49f,.69f);
            if (act is not (Act.Rift or Act.RiftWindup)) groundNext=false;
        }

        void StartPair()
        {
            groundNext=false;
            charges=2;
            changeSide=true;
        }

        void ReleaseHunt()
        {
            if (summon!=null) secondWolf=CallWolf(1);
            lastHunt=Time.time;
            // The two scouts move from opposite sides. The king moves with
            // them instead of standing idle until both of them finish.
            Enter(Act.Walk,1);
            FaceHero();
            if (self.Hp>self.MaxHp*BreakAt) BeginFlank(true);
        }

        bool ChooseRoyalAttack()
        {
            if (RoyalPhase<2) return false;
            if (!called)
            {
                called=true;
                Enter(Act.Call,.93f);
                GameSound.Play("Call",.53f,.69f);
                if (summon!=null) firstWolf=CallWolf(-1);
                return true;
            }
            if (!paired && !groundNext)
            {
                if (RoyalPhase<3) return false;
                StartPair();
            }
            if (paired && changeSide)
            {
                changeSide=false;
                if (BeginFlank(true)) return true;
            }
            float range=paired ? 6.6f : KingRift.Radius-.9f;
            if (Delta.sqrMagnitude>range*range || !self.Field.InView(Position,.65f))
            {
                Vector2 before=Position;
                self.Move(aim*(4.95f*Time.deltaTime));
                walked+=(Position-before).magnitude;
                return true;
            }
            if (Enemy.OtherAttacking(self)) return true;
            closeExchanges=repeats=0;
            sweep=followThrough=warned=locked=false;
            pivot=Position;
            if (paired)
            {
                PlanThrust();
                Enter(Act.ThrustWindup,charges==2 ? .86f : .76f);
                GameSound.Play("Blade",.34f,charges==2 ? .88f : 1.05f);
            }
            else
            {
                spent=false;
                Enter(Act.RiftWindup,RaiseTime);
                GameSound.Play("Charge",.38f,.73f);
            }
            return true;
        }

        // A deflection stops the entire sequence, including its change of
        // direction. The shared Deflect path grants the full 1.25 s opening.
        bool FinishRoyalMove(bool parried)
        {
            if (act==Act.Rift)
            {
                firstRift=true;
                ordinaryStrikes=0;
                groundNext=false;
                if (RoyalPhase==3) StartPair();
                else ReadHealth();
                return false;
            }
            if (paired)
            {
                if (parried || --charges==0)
                {
                    charges=0;
                    groundNext=true;
                    if (!parried) Enter(Act.Recover,1.05f);
                }
                else
                {
                    changeSide=true;
                    Enter(Act.Recover,.23f);
                }
                return true;
            }
            if (RoyalPhase==2 && firstRift && ++ordinaryStrikes>=2) groundNext=true;
            return false;
        }

        float WaveArrival(float distance) =>
            (act==Act.RiftWindup ? RaiseTime : 0)-Age+WaveTime*distance/KingRift.Radius;

        public float? IncomingRift
        {
            get
            {
                if(retired || self.Dead || spent || act is not (Act.RiftWindup or Act.Rift)) return null;
                float distance=Delta.magnitude;
                return distance>KingRift.Radius ? null : Mathf.Max(0,WaveArrival(distance));
            }
        }

        void TickRift()
        {
            float range=Delta.magnitude;
            // The guard opens for .18 s. At the outer edge the wave arrives
            // .79 s after the slam, so signal on approach, not on release.
            float remaining=WaveArrival(range);
            if (!spent && !warned && range<=KingRift.Radius && remaining<=.15f)
            {
                warned=true;
                Vector2 contact=range>1.3f ? pivot+Delta.normalized*(range-.65f) : view.Tip;
                hero.Fx.ReadyGlint(contact,true);
            }
            if (act==Act.RiftWindup)
            {
                if (!self.Field.InView(Position,.22f))
                {
                    Enter(Act.Recover,.32f);
                    return;
                }
                if (Phase<1) return;
                Enter(Act.Rift,WaveTime);
                progress=0;
                previousRange=Delta.magnitude;
                hero.Fx.Dust(pivot,aim);
                GameSound.Play("Hammer",.52f,.78f);
            }
            float edge=KingRift.Radius*Phase;
            // Crossings survive long frames, inward rolls and movement
            // behind the wave. Spend the contact even on an invulnerable roll.
            if (!spent && previousRange>=progress && range<=edge)
            {
                spent=true;
                hero.ReceiveStrike(self,16,range>.001f ? Delta/range : aim);
                if (!Striking || hero.Dead) return;
            }
            previousRange=range;
            progress=edge;
            if (Phase<1) return;
            FinishRoyalMove(false);
            Enter(Act.Recover,Furious ? .40f : .88f);
        }
    }
}
