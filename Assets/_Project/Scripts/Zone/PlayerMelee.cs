using DongHwa.Common;
using UnityEngine;

namespace DongHwa.Zone
{
    // The blade being drawn, the ground marker and the damage all follow the same attack.
    public partial class Player
    {
        const float HeavyChainWindow = .32f, DaggerEndWindow = .48f;
        GreatswordCut heavy;
        int heavyStep;
        float chainUntil, windup, impactHold, heavyDistance;
        bool bufferedCut, sweepPlayed, crossCut;
        float crossUntil;
        internal bool CrossReady => Crimson && BladeStyle==2 && Time.time<crossUntil;
        AudioSource chargeSound;

        float reapStart, retreat, linkedUntil;
        int reapFrame;
        bool reapHit, reapLinked, bufferedReap;
        Vector2 lastStabAim;

        public int HeavyStep => Crimson && !chargedSkill &&
            (State == ActionState.Windup || State == ActionState.Impact || State == ActionState.Recover)
            ? heavyStep : 0;
        public int DaggerStep => combo.Step;
        public bool CanLinkReap => HasArt && linkedUntil > Time.time && SkillCooldown01(0) <= 0;
        public bool LinkedReap => State == ActionState.Reap && reapLinked;
        public bool CounterReady => Crimson && Time.time < counterUntil;

        void BeginHeavy()
        {
            counter = CounterReady;
            crossCut = CrossReady && !counter;
            crossUntil=0;
            heavyStep = !counter && heavyStep is 1 or 2 && Time.time <= chainUntil ? heavyStep + 1 : 1;
            heavy = GreatswordCut.At(heavyStep, Character, WoodsCombat).ForBlade(BladeStyle,heavyStep,WoodsCombat);
            windup = counter ? (WoodsCombat ? .111f : .145f) : crossCut ? heavy.Windup*.74f : heavy.Windup;
            attackAim = CampMeleeAim(facing, heavy.Range);
            PlanHeavyTravel();
            SelectStroke(false);
            direction = DirectionIndex(attackAim);
            bufferedCut = sweepPlayed = false;
            heavyAdvance = counterUntil = 0;
            crimsonFrame = heavy.First;
            Enter(ActionState.Windup);
        }

        void PlanHeavyTravel()
        {
            // Leave room to swing at a point-blank target, even if the player keeps holding attack.
            heavyDistance = counter ? WoodsCombat && BladeStyle==1 ? 1.24f : .45f : crossCut ? 1.08f : heavy.Travel;
            foreach (var target in Enemy.Alive)
            {
                if (!target || target.Dead) continue;
                Vector2 offset = target.transform.position - transform.position;
                if (Field != null && !Field.Clear(transform.position,target.transform.position)) continue;
                float along = Vector2.Dot(attackAim, offset);
                if (along < 0 || along >= heavyDistance + 1.40f) continue;
                if (Mathf.Abs(Vector2.Dot(Vector2.Perpendicular(attackAim), offset)) < .7f)
                    heavyDistance = Mathf.Min(heavyDistance, Mathf.Max(0, along - (target.King ? 1.40f : .75f)));
            }
        }

        float RecoveryDuration => InstantR ? (castPattern==RSkillKind.Dash ? .136f : .223f)
            : chargedSkill ? (WoodsCombat ? .210f : .315f) : heavy.Recovery;

        void TickHeavy()
        {
            float age = Time.time - stateStart;
            bool slam = chargedSkill;
            if (State == ActionState.Windup)
            {
                float u = Mathf.Clamp01(age / windup);
                crimsonFrame = heavy.Prepare(u);
                float advance = Mathf.SmoothStep(0, heavyDistance, Mathf.InverseLerp(.56f, 1, u));
                Move(attackAim * (advance - heavyAdvance));
                heavyAdvance = advance;
                if (!sweepPlayed && windup-age <= .155f)
                {
                    if (WoodsCombat)
                        GameSound.Play("Air",.47f,counter ? 1.32f : heavyStep==3 ? .98f : heavyStep==2 ? 1.21f : 1.12f);
                    else GameSound.Play("Air", .61f, counter ? 1.2f : heavyStep == 3 ? .76f : heavyStep == 2 ? .93f : .85f);
                    sweepPlayed = true;
                }
                if (u < 1) return;
                AdvancePhase(ActionState.Impact, windup);
                crimsonFrame = heavy.Contact;
                Vector2 pivot = transform.position;
                Fx.Heavy(pivot, attackAim, heavy.Range, heavy.Arc, heavyStep, Field);
                Fx.Dust(pivot, -attackAim);
                if(crossCut) Fx.Crossing(pivot,attackAim,heavy.Range,Field);
                bool hit = ResolveHit(0, pivot, attackAim);
                // Local hit-stop only. Never slow down enemy telegraphs, input or menus.
                impactHold = heavy.HoldTime + (hit ? Field!=null ? CampPause(0) : heavyStep == 3 ? .085f : .045f : 0);
                if (heavyStep == 3 && !WoodsCombat)
                {
                    GameSound.Play("Slam", hit ? .74f : .50f, .94f);
                    view?.Kick(attackAim, hit ? 7 : 4);
                }
                return;
            }
            if (State == ActionState.Impact)
            {
                if (InstantR && castPattern==RSkillKind.Dash) TickDash(age);
                if (age < impactHold) return;
                AdvancePhase(ActionState.Recover, impactHold);
                age = Time.time - stateStart;
            }
            bool connect = !finishing && (bufferedCut || AttackHeld);
            bool linking = !slam && heavyStep < 3 && (connect || queuedCharge);
            float cancel = linking ? (WoodsCombat ? (BladeStyle==0?GreatswordCut.HeavyLink:.065f) : .09f) : 0;
            float finish = RecoveryDuration - cancel;
            // Finish the return pose before the faster rising cut begins.
            float t = age / (WoodsCombat && BladeStyle==0 && linking ? finish : RecoveryDuration);
            crimsonFrame = InstantR
                ? (castPattern==RSkillKind.Dash ? 31 : 10)+Mathf.Min(9,(int)(t*10))
                : slam
                ? GreatswordCut.Charge + 11 + Mathf.Min(6, (int)(t*7))
                : heavy.Return(t);

            if (age < finish) return;
            float carry = Mathf.Clamp(age - finish, 0, .05f);
            if (slam) ClearCharge();
            chainUntil = Time.time + HeavyChainWindow;
            bufferedCut = false;
            Enter(ActionState.Free);
            if (queuedCharge && CanCharge) BeginCharge();
            else if (connect)
            {
                BeginHeavy();
                stateStart -= carry;
            }
        }

        float ReapRange => (Skill(0).range + (reapLinked ? .35f : 0) + (WoodsCombat ? .90f : 0))
            * ChargePattern.RangeScale(castLevel);
        float ReapArc => Skill(0).arc + (reapLinked ? 25 : 0) + (WoodsCombat ? 45 : 0);

        void BeginReap()
        {
            CaptureRSlot();
            // Tap R on the third hit or as it settles to turn it into the finisher.
            reapLinked = CanLinkReap;
            attackAim = reapLinked && CampLink(lastStabAim) ? lastStabAim : facing;
            reapStart = Time.time;
            reapHit = bufferedReap = false;
            retreat = linkedUntil = 0;
            combo.Cancel();
            linkedEnemy = null;
            reapFrame = 0;
            StartCooldown(0, Skill(0));
            Enter(ActionState.Reap);
            GameSound.Play("Air", .48f, reapLinked ? .91f : 1.08f);
        }

        void TickReap()
        {
            float elapsed = Time.time - reapStart;
            float tick = reapLinked ? .0135f : .016f;
            if (WoodsCombat) tick *= .82f;
            float frame = elapsed / tick;
            if (!reapHit && frame >= DaggerCombo.ReapContact)
            {
                reapFrame = DaggerCombo.ReapContact;
                reapHit = true;
                Vector2 pivot = transform.position;
                Fx.Reap(pivot, attackAim, ReapRange, ReapArc, reapLinked, Field);
                if (ResolveHit(4, pivot, attackAim))
                {
                    if (!WoodsCombat) view?.Kick(attackAim, reapLinked ? 5 : 3);
                    reapStart += Field != null ? CampPause(4) : .045f;
                }
                return;
            }
            reapFrame = Mathf.Clamp((int)frame, reapHit ? DaggerCombo.ReapContact : 0, DaggerCombo.ReapFrames-1);
            if (reapHit)
            {
                float back = Mathf.SmoothStep(0, reapLinked ? 1.10f : .76f, Mathf.InverseLerp(13, 25, frame));
                Move(-attackAim * (back - retreat));
                retreat = back;
            }
            if (frame >= DaggerCombo.ReapFrames) Enter(ActionState.Free);
        }

        // A single pass for the whole swing. Step 0 belongs to the current form, 1–3 to
        // the dagger string and 4 to R. The cut and all its contacts share a single hit-stop.
        bool ResolveHit(int step, Vector2 origin, Vector2 aim)
        {
            Vector2 end = transform.position;
            int hits = 0;
            float nearest = float.PositiveInfinity;
            bool reap = step == 4;
            float power = reap ? SkillPower : Power;
            float range = Character.attackRange, arc = Character.attackArc;
            if (Crimson)
            {
                power *= heavy.Power * (counter ? 1.65f : crossCut ? 1.24f : 1f);
                range = heavy.Range;
                arc = heavy.Arc;
            }
            else if (reap)
            {
                power *= Skill(0).damageMultiplier * (reapLinked ? 1.5f : 1f) * ChargePattern.DamageScale(castLevel);
                if (reapLinked && HasRelic(RelicId.Boots)) power *= 1.30f;
                range = ReapRange;
                arc = ReapArc;
            }
            else if (step == 1 && Time.time < threadedUntil)
            {
                power *= 1.40f;
                threadedUntil = 0;
            }
            // The woods bonus belongs to the three basic attacks. Reap uses
            // its own skill, link and relic multipliers across room changes.
            if (WoodsCombat && HasArt && !reap)
            {
                power *= 1.30f;
                range = DaggerReach;
            }

            for (int i = Enemy.Alive.Count - 1; i >= 0; i--)
            {
                var enemy = Enemy.Alive[i];
                Vector2 point = enemy.transform.position;
                if (UseForestRoutes && !ForestRoutes.Clear(end, point)) continue;
                if (!DaggerCombo.InReach(step, origin, end, aim, point, range, arc)) continue;
                if (Field != null && !Field.Clear(end, point)) continue;
                var delta = point - end;
                Vector2 push = step > 0 || delta.sqrMagnitude < .0001f ? aim : delta.normalized;
                if (WoodsCombat)
                {
                    if (step>0 && Field.Flashes && hits==0) view?.Impact(step, point, push);
                    Fx.WoodsContact(point,aim,push,step,heavyStep,hits);
                }
                else if (step > 0)
                {
                    if (Field?.Flashes!=false) view?.Impact(step, point, push);
                    Fx.CutImpact(point, aim, step);
                }
                else Fx.Burst(point, push, true);
                float signature=Crimson && !reap ? BladeContact(enemy,push,false,heavyStep==3?2:1) : 1;
                enemy.TakeHit(power*TargetFactor(enemy)*signature, push);
                if (step == 1 || step == 2)
                {
                    enemy.Recoil(push, 0, step == 2 ? .38f : .17f, step == 2 ? .43f : 0);
                    if (!enemy.Dead && delta.sqrMagnitude < nearest)
                    {
                        nearest = delta.sqrMagnitude;
                        linkedEnemy = enemy;
                    }
                }
                else if (Crimson)
                {
                    enemy.Recoil(push, heavyStep == 3 ? 8.5f : 3.1f,
                        counter ? .58f : heavyStep == 3 ? .42f : heavyStep == 2 ? .47f : .32f);
                }
                else if (step == 3) enemy.Recoil(push, 3.3f, .22f);
                else if (reap) enemy.Recoil(push, reapLinked ? 8f : 5f, Skill(0).stun);
                if (Field != null && !enemy.King)
                    enemy.CampImpact(push,CampForce(step),CampPause(step));
                hits++;
            }
            // Test every enemy against the barricade before this strike can destroy it.
            if (Field != null) CampStrike(step,origin,end,aim,range,arc,power);
            if(Crimson && BladeStyle==2 && !reap && WoodsCombat)
                Echo(new ChargePattern(end,aim,RSkillKind.Strike,range+.18f,0),power*GreatswordCut.TwinFollowUp,.105f,arc*.85f);
            if(!reap)AwakenSwing(end,aim,range,arc,hits>0);
            if (hits==0) return false;
            // Shared by all contacts in the swing, including kills.
            if(Crimson && counter && HasRelic(RelicId.Glove)) Timers()[0].ReadyAt-=HasRelic(RelicId.Thimble)?4:2;
            if (Crimson && counter && HasRelic(RelicId.Thimble)) SetWard(true);
            if (reap) SpendFang();
            if (step == 3 || Crimson && heavyStep == 3)
            {
                ChargeFang();
                if (HasRelic(RelicId.Knot))
                {
                    var timers = Timers();
                    timers[0].ReadyAt = Mathf.Max(Time.time, timers[0].ReadyAt - .6f);
                }
            }
            if (Field != null)
                CampContact(step, aim, end, hits);
            else if (step > 0)
            {
                if (!reap) hitPause = step == 3 ? .065f : step == 2 ? .05f : .036f;
                GameSound.Play(step == 2 ? "Kick" : step == 1 ? "Stab" : "Chop", .66f, step == 3 ? 1.18f : 1f);
            }
            else if (Crimson)
            {
                view?.Kick(aim, counter ? 7 : 4 + heavyStep);
                GameSound.Play("Hammer", .57f, heavyStep == 3 ? .85f : 1f);
                GameSound.Play("Chop", .55f, 1.13f - heavyStep*.08f);
            }
            return true;
        }

        void ResetMelee()
        {
            crossUntil=0;
            crossCut=false;
            heavyStep = reapFrame = 0;
            linkedUntil = chainUntil = 0;
            sweepPlayed = bufferedCut = bufferedReap = reapHit = reapLinked = false;
        }
    }
}
