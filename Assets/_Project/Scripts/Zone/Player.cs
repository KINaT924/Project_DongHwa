using System;
using DongHwa.Common;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Zone
{
    // 움직임과 조준을 독립적으로 읽고 공격 시작 시점에만 방향을 잠근다.
    [DefaultExecutionOrder(-20)] // Resolve this frame's guard input before enemy contact.
    public partial class Player : Unit
    {
        [Header("Character")]
        [Tooltip("변신 전 주인공")]
        [SerializeField] CharacterData baseCharacter;
        [Tooltip("변신 연출 시간. 이 동안 무적이고 행동할 수 없다")]
        [SerializeField] float transformTime = .52f;

        [Header("Stats")]
        [SerializeField] float attackPower = 10f; // 기본 공격력. 실제 피해 = attackPower × 캐릭터 attackMultiplier
        [SerializeField] float maxHp = 100f;

        [Header("Attack")]
        [Tooltip("변신 캐릭터의 공격 범위 표시")]
        [SerializeField] SpriteRenderer slash;
        int direction = 7;           // 지금 몸이 향한 방향(0~7). 처음은 남동
        Vector2 storyStep;

        [Header("Dagger / 기본 주인공")]
        [Tooltip("동쪽부터 반시계 방향으로 8장. 한 장에 해당 방향의 단검 연계·회피·착지·타격 효과")]
        [SerializeField] Texture2D[] combatSheets;
        [SerializeField] Texture2D crimsonSheet, loweredSheet;
        [SerializeField] TextAsset combatLayout;
        CombatFrames combat;
        GameplayInput controls;
        SkillCaster skills;
        Camera aimCamera;
        CharacterData redHood;
        bool Crimson => Transformed && Character == redHood;
        public enum ActionState { Free, Combo, Dodge, Guard, Windup, Impact, Recover, Charging, ChargeRelease, Reap, Roll }
        public ActionState State { get; private set; }
        public Vector2 Facing => facing;
        public int ChargeTier { get; private set; }
        public float ChargeProgress { get; private set; }
        public bool UsingGamepad { get; internal set; }
        float bufferedGuardUntil, skillIntentUntil, tapUntil, hurtUntil;
        SkillData chargedSkill;
        bool queuedCharge, waitingForCharge, consumedHold;
        float releaseDuration;
        int releaseFrame;
        const float ParryDot=.1f;
        float GuardInterval => WoodsCombat && BladeStyle==1 ? .53f : .64f;
        internal static readonly float ParryAngle = 2*Mathf.Acos(ParryDot)*Mathf.Rad2Deg;
        float ParryWindow => WoodsCombat ? BladeStyle==1 ? .255f : BladeStyle==0 ? .22f : .18f : .18f;
        public bool Parrying => State == ActionState.Guard && Time.time < stateStart+ParryWindow;
        float stateStart, counterUntil, heavyAdvance;
        bool counter, holdDeflection;
        int crimsonFrame;
        void Enter(ActionState state)
        {
            State=state;
            stateStart=Time.time;
        }

        // A frame can straddle two phases. Carry the unused fraction forward so
        // each windup and each follow-through does not cost an extra frame.
        void AdvancePhase(ActionState state, float phaseLength)
        {
            float carry = Mathf.Clamp(Time.time - stateStart - phaseLength, 0, .05f);
            Enter(state);
            stateStart -= carry;
        }
        readonly DaggerCombo combo = new();
        DaggerView view;
        DefeatView defeat;
        float defeatAt;
        StrideView stride,hoodStride;
        Vector2 strideStep;
        public int VisualHeading => (Crimson?hoodStride:stride)?.Row ?? direction;
        internal CombatFx Fx { get; private set; }
        float hitPause, clockDelay;

        Vector2 attackOrigin, attackAim;
        float cutDistance;
        Enemy linkedEnemy;
        float dodgeProgress = 1f;
        const float DodgeAttackBuffer = .12f;
        bool queuedAfterDodge, landingCut;
        bool HasArt => !Transformed;

        [Header("Dodge")]
        [SerializeField] float dodgeDistance = 3f;  // 회피 한 번에 움직이는 거리
        [SerializeField] float dodgeTime = 0.2f;    // 회피에 걸리는 시간(이 동안 무적)
        [SerializeField] float dodgeCooldown = 0.6f; // 회피가 끝난 뒤 다음 회피까지

        // 체력이 0이 되면 알린다(ZoneRun이 판 종료를 처리한다).
        public event Action Died;
        public HeroSlots Slots { get; } = new();
        public CharacterData Character { get; private set; } // 지금 모습(기본 캐릭터 또는 변신한 주인공)
        public CharacterData BaseCharacter => baseCharacter;
        public Vector3 CameraOffset => view?.CameraOffset ?? Vector3.zero;
        public bool HoodDown { get => hoodStride.HoodDown; set => hoodStride.HoodDown = value; }
        public bool InStory { get; set; }
        bool runEnded;
        // 연출 중에는 실제 이동량만 보행 시트에 전달한다. 입력과 전투 타이머는 건드리지 않는다.
        internal void StoryPose(Vector2 look, Vector2 step = default)
        {
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
            facing = dir.normalized;
            direction = DirectionIndex(dir);
            storyStep = walk ? Vector2.ClampMagnitude(dir, 2.7f * Time.deltaTime) : Vector2.zero;
=======
>>>>>>> Stashed changes
            facing = look.normalized;
            direction = DirectionIndex(facing);
            strideStep = step;
        }

        internal void FaceGate(Vector2 look)
        {
            StoryPose(look);
            hoodStride.Reset(facing);
        }

        internal void TakeStorySword()
        {
            if (Crimson) return;
            Slots.Join(redHood);
            Apply(redHood);
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
        }

        public bool Transformed => Character != baseCharacter;

        const float CenterHeight = 0.6f; // 발밑에서 몸 중심까지 높이. 임시 공격 표시(slash)의 기준점

        InputAction attack, dodge, skill;
        Vector2 facing = Vector2.right; // 조준 방향(길이 1)
        Vector2 dodgeDir;
        float nextAttack, nextDodge, dodgeUntil, transformingUntil;
        // 사용한 순간의 대기 시간을 보존한다. 도중에 모래시계를 얻어도 게이지가 되감기지 않는다.
        struct SkillTimer { public float ReadyAt, Duration; }
        readonly Dictionary<CharacterData, SkillTimer[]> skillTimers = new();

        bool Dodging => Time.time < dodgeUntil;
        bool Transforming => Time.time < transformingUntil;
        float Power => (attackPower + (HasRelic(RelicId.Whetstone) ? 1 : 0))
            * Character.attackMultiplier * (HasRelic(RelicId.Heart) && Hp<=MaxHp*.35f?1.25f:1) * (FangTier > 0 ? 1.05f : 1);

        protected override void Awake()
        {
            base.Awake();
            MaxHp = Hp = maxHp;
            if (!baseCharacter)
            {
                Debug.LogWarning("[DongHwa] Player의 Base Character가 비어 있어 기본값을 씁니다. 인스펙터에서 Data/Characters/Hero 를 연결하세요.", this);
                baseCharacter = ScriptableObject.CreateInstance<CharacterData>();
                baseCharacter.color = body.color;
            }
            stride=new StrideView(body);
            hoodStride=new StrideView(body,true);
            Apply(baseCharacter);
            Fx = new CombatFx();
            skills=new SkillCaster(Fx){Source=this};
            if (combatLayout && combatSheets?.Length == 8 && Array.TrueForAll(combatSheets, sheet => sheet != null))
            {
                combat = new CombatFrames(combatSheets,crimsonSheet,loweredSheet,combatLayout);
                view = new DaggerView(body,combat);
            }
        }

        public void BindInput(GameplayInput input, CharacterData hood)
        {
            controls=input;
            roll=null;
            aimCamera=Camera.main;
            redHood=hood;
            attack=input["Attack"];
            dodge=input["Guard"];
            skill=input["Skill"];
        }

        // 결과 표시 중에 남은 투사체나 새 입력으로 전투가 이어지지 않게 한다.
        internal void FinishRun()
        {
            if (runEnded) return;
            runEnded = true;
            CancelActions();
            ClearRoomEffects();
            StopKnockback();
        }

        // 기본 캐릭터로 돌아가 체력, 합류 목록, 기술 대기 시간, 회피와 변신을 초기화한다.
        public void ResetRun()
        {
<<<<<<< Updated upstream
            runEnded = false;
=======
<<<<<<< HEAD
            ResetCampRun();
            GuardBreaks=Ripostes=Ruptures=0;
            if(BladeStyle!=0) SetBlade(0);
=======
            runEnded = false;
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
            skills.Clear();
            Slots.Clear();
            skillTimers.Clear();
            ResetRelics();
            Apply(baseCharacter);
            hurtUntil = transformingUntil = nextAttack = nextDodge = 0;
            Hp = MaxHp;
        }

        // 체력을 amount만큼 회복한다(최대 체력을 넘지 않음).
        bool blockHeldAttack;
        internal System.Func<bool> ArmoryPointer;
        bool AttackHeld => !blockHeldAttack && attack.IsPressed();

        // 마지막 적에게 닿은 동작은 마무리한다. 누르고 있던 버튼으로 빈 방에서 새 공격을 시작하지 않는다.
        public void RoomCleared()
        {
            blockHeldAttack = attack != null && attack.IsPressed();
            combo.DropQueued();
            linkedUntil=0;
            bufferedCut = queuedCharge = waitingForCharge = queuedAfterDodge = bufferedReap = false;
            tapUntil = skillIntentUntil = 0;
        }

        public void Heal(float amount) => Hp = Mathf.Min(MaxHp, Hp + amount);
        // 체력을 최대 체력의 ratio(0~1) 비율로 맞춘다. 0이 들어와도 최소 1은 남긴다(구역 시작부터 죽지 않게).
        public void SetHpRatio(float ratio) => Hp = Mathf.Max(1f, MaxHp * Mathf.Clamp01(ratio));

        // ---- 변신 (슬롯 0~2) ----

        // 슬롯(0부터)을 골라 변신하거나 기본 캐릭터로 돌아간다. 성공하면 transformTime초 동안 변신 연출(무적·행동 불가).
        // 죽었거나, 변신 연출 중이거나, HeroSlots 규칙상 고를 수 없으면 false.
        public bool SelectSlot(int slot, bool instant = false)
        {
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
            if (Dead || Transforming || Field?.Paused==true) return false;
            if (!Slots.TrySelect(slot, Transformed ? Character : null, Time.time, out var next, Field != null)) return false;
            if (Field != null)
            {
                CampSwap(next ? next : baseCharacter, instant);
                return true;
            }
=======
>>>>>>> Stashed changes
            if (InStory || runEnded || Dead || Transforming) return false;
            if (!Slots.TrySelect(slot, Transformed ? Character : null, Time.time, out var next)) return false;
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
            Apply(next ? next : baseCharacter);
            transformingUntil = instant ? 0 : Time.time + transformTime;
            if (!instant)
            {
                Fx.Dust(transform.position, -facing);
                if (transformTime>0) Fx.ChangeForm(transform.position,Transformed,transformTime);
                GameSound.Play("Draw", .46f, Transformed ? .86f : 1.12f);
            }
            return true;
        }

        // 캐릭터 c의 모습으로 바꾼다. 진행 중이던 공격 모션·걷기 프레임은 끊는다.
        void Apply(CharacterData c)
        {
            Character = c;
            CancelActions();
            body.flipX = false;
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            baseColor = HasArt || Crimson ? Color.white : new Color(.72f,.9f,1f);
            body.transform.localScale = Vector3.one * (Crimson ? 1 : 1.3f);
            var pose = Crimson ? hoodStride : stride;
            pose.Reset(facing);
            pose.Draw(facing,Vector2.zero,0);
        }

        SkillTimer[] Timers()
        {
            if (!skillTimers.TryGetValue(Character, out var t)) skillTimers[Character] = t = new SkillTimer[2];
            return t;
        }

        // ---- 스킬 ----

        // 지금 캐릭터의 스킬 i(0 = 스킬 1, 1 = 스킬 2). 없으면 null.
        public SkillData Skill(int i) => i == 0 ? Character.skill1 : Character.skill2;

        public float SkillCooldownSeconds(int i) =>
            Skill(i) ? Mathf.Max(0, Timers()[i].ReadyAt - Time.time) : 0;

        public float SkillCooldown01(int i)
        {
            if (!Skill(i)) return 0;
            var t = Timers()[i];
            return t.Duration > 0 ? Mathf.Clamp01((t.ReadyAt - Time.time) / t.Duration) : 0;
        }

        void StartCooldown(int i, SkillData s)
        {
            float seconds = s.cooldown * (HasRelic(RelicId.Hourglass) ? .9f : 1);
            Timers()[i] = new SkillTimer { ReadyAt = Time.time + seconds, Duration = seconds };
        }

        // 스킬 i를 쓸 수 있으면 발동하고 쿨타임(지금 + cooldown)을 건다. 없거나 쿨타임 중이면 무시.
        void TryCast(int i)
        {
            var s = Skill(i);
            if (!s || s.shape == SkillData.Shape.Greatsword || SkillCooldownSeconds(i) > 0) return;
            StartCooldown(i, s);
            skills.Cast(s, transform.position, facing, Power, InForest);
        }

        bool CanCharge => Crimson && Character.skill1 && Character.skill1.shape == SkillData.Shape.Greatsword
            && SkillCooldownSeconds(0) <= 0;

        void BeginCharge()
        {
            CaptureRSlot();
            heavyStep = 0;
            bufferedCut = false;
            chargedSkill = Character.skill1;
            queuedCharge = false;
            counter = false;
            counterUntil = 0;
            if (InstantR)
            {
                BeginInstant();
                return;
            }
            chargeSound = GameSound.Play("Charge", .42f);
            Enter(ActionState.Charging);
            TickCharge();
        }

        void TickCharge()
        {
            // Lock the last visible guide when releasing. A flick towards the next
            // target in the release frame must not reverse a charged strike.
            float age = Time.time - stateStart;
            if (HasRelic(RelicId.Buckle)) age *= 1.15f;
            if (skill.IsPressed() || age <= 0) attackAim = facing;
            int tier = chargedSkill.TierAt(age);
            if (tier != ChargeTier)
            {
                Fx.ChargeStep(transform.position, attackAim, tier);
                if (tier > 1) GameSound.Play("Steel", .27f, tier == 2 ? 1.04f : 1.26f);
            }
            ChargeTier = tier;
            ChargeProgress = Mathf.InverseLerp(0, chargedSkill.chargeSeconds.y, age);
            crimsonFrame = GreatswordCut.Charge + Mathf.Min(GreatswordCut.HoldPose(tier), (int)(age * 24));
            if (skill.IsPressed()) return;

            releaseFrame = crimsonFrame - GreatswordCut.Charge;
            releaseDuration = WoodsCombat
                ? .121f + (GreatswordCut.Hold - releaseFrame) * .015f
                : .155f + (GreatswordCut.Hold - releaseFrame) * .025f;
            StopChargeSound();
            GameSound.Play("Air", .43f + .06f * tier, 1.1f - tier*.1f);
            StartCooldown(0, chargedSkill);
            Enter(ActionState.ChargeRelease);
        }

        void TickRelease()
        {
            float u = Mathf.Clamp01((Time.time - stateStart) / releaseDuration);
            crimsonFrame = GreatswordCut.ReleasePose(releaseFrame, ChargeTier, u);
            if (u < 1) return;
            AdvancePhase(ActionState.Impact, releaseDuration);
            crimsonFrame = GreatswordCut.Charge + GreatswordCut.Slam;
            var cut=CurrentCharge();
            Fx.Release(cut,Field);
            Fx.Etch(cut,Field,BladeStyle,parryCast);
            int hits=skills.Strike(cut,chargedSkill,SkillPower,UseForestRoutes,HasRelic(RelicId.Thorn),Field);
            FinishArt(cut,SkillPower,hits>0);
            if (hits > 0) SpendFang();
            impactHold = SlamContact + (hits > 0 ? Field != null ? CampSlamPause(ChargeTier,Field) : .05f : 0);
            if(WoodsCombat)
            {
                GameSound.Play("Air",.35f,1.19f-.1f*ChargeTier);
                GameSound.Play("Slam",.12f+.055f*ChargeTier,1.26f-.08f*ChargeTier);
                if(hits>0)
                {
                    view?.Kick(attackAim,1+ChargeTier);
                    GameSound.Play("Steel",hits>1 ? .43f : .37f,1.30f-.07f*ChargeTier);
                }
                return;
            }
            view?.Kick(attackAim, (hits > 0 ? 2 : 1) + 2 * ChargeTier);
            GameSound.Play("Slam", .49f + .12f*ChargeTier, 1.21f - .13f * ChargeTier);
            if (hits != 0)
            {
                GameSound.Play("Chop", .62f);
                if (Field != null) GameSound.Play("Hammer", .38f + ChargeTier * .068f, 1.03f - ChargeTier * .105f);
            }
        }

        void StopChargeSound()
        {
            if (chargeSound && chargeSound.isPlaying && chargeSound.clip && chargeSound.clip.name == "Charge")
                chargeSound.Stop();
            chargeSound = null;
        }

        void ClearCharge()
        {
            StopChargeSound();
            chargedSkill = null;
            dashTargets.Clear();
            queuedCharge = false;
            ChargeTier = 0;
            ChargeProgress = 0;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && (State == ActionState.Charging || queuedCharge || waitingForCharge)) CancelActions();
        }

        // ---- 매 프레임 ----

        // 회피가 공격보다 우선한다. 공격 도중의 방향 입력은 다음 타격부터 적용한다.
        void Update()
        {
            strideStep=Vector2.zero;
<<<<<<< Updated upstream
            if (runEnded || InStory || Dead || controls == null || Transforming) return;
=======
<<<<<<< HEAD
            if (InStory || Dead || controls == null || (Field?.Paused==true && (!finishing || Time.timeScale==0))) return;
            Fx.ReduceFlashes=Field?.Flashes==false;
            if (finishing)
            {
                FinishPose();
                return;
            }
            TickEchoes();
            if (!attack.IsPressed() || attack.WasPressedThisFrame()) blockHeldAttack=false;
            if (attack.WasPressedThisFrame() && attack.activeControl?.device is Mouse && ArmoryPointer?.Invoke()==true)
                blockHeldAttack=true;
            bool pressedAttack=!blockHeldAttack && attack.WasPressedThisFrame();
=======
            if (runEnded || InStory || Dead || controls == null || Transforming) return;
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
            var input=controls.Movement;
            Vector3 center=transform.position+Vector3.up*CenterHeight;
            facing=controls.Facing(aimCamera, Field != null ? center + (Vector3)CampCameraKick : center, facing);
            if (skill.WasPressedThisFrame()) UsingGamepad = skill.activeControl?.device is Gamepad;
            else if (dodge.WasPressedThisFrame()) UsingGamepad = dodge.activeControl?.device is Gamepad;
            else if (pressedAttack) UsingGamepad = attack.activeControl?.device is Gamepad;
            else if (controls.GamepadAiming) UsingGamepad = true;
            else if (controls.PointerMoved) UsingGamepad = false;
            else if (input.sqrMagnitude > .01f) UsingGamepad = controls.GamepadMoving;
            if (Field != null && Crimson && CampRollInput(input)) return;
            if (Field != null) input = CampSteering(input);
            if (!skill.IsPressed() || skill.WasPressedThisFrame()) consumedHold=false;
            if (Crimson && skill.WasPressedThisFrame() && Skill(0) && !CanCharge)
                waitingForCharge=true;
            if (!skill.IsPressed()) waitingForCharge=false;
            if (waitingForCharge && CanCharge)
            {
                waitingForCharge=false;
                if (State is ActionState.Windup or ActionState.Impact or ActionState.Recover)
                    queuedCharge=true;
                else skillIntentUntil=Time.time+.14f;
            }
            if (Transforming || State==ActionState.Guard)
            {
                // Latch brief taps only in the last 140 ms. A held skill can be
                // prepared earlier, without auto-repeating when its cooldown ends.
                if (pressedAttack) tapUntil=Time.time+.14f;
                if (!consumedHold && (!Crimson || CanCharge) && (skill.IsPressed() || skill.WasPressedThisFrame()))
                    skillIntentUntil=Time.time+.14f;
                if (Transforming)
                {
                    if (dodge.WasPressedThisFrame()) bufferedGuardUntil=Time.time+.14f;
                    return;
                }
            }
            float guardBuffer = WoodsCombat ? .20f : Field != null ? .155f : .11f;
            if (dodge.WasPressedThisFrame() && Time.time+guardBuffer>=nextDodge)
                bufferedGuardUntil=Time.time+guardBuffer;
            bool wantsGuard=bufferedGuardUntil>Time.time && Time.time>=nextDodge;
            // Keep the actual contact pose, but let a guard end the extra
            // hit-stop awarded on contact. A miss has the same parry timing.
            if (Crimson && wantsGuard &&
                (State==ActionState.Charging || State==ActionState.Recover ||
                 (State==ActionState.Impact && Time.time-stateStart>=GuardAfterImpact) ||
                 (State==ActionState.Windup && Time.time-stateStart<DefenseCutoff(.46f))))
            {
                ClearCharge();
                Enter(ActionState.Free);
            }
            if (State == ActionState.Reap)
            {
                if (WoodsCombat && reapHit && wantsGuard && reapFrame>=16)
                {
                    bufferedGuardUntil=0;
                    StartDodge(-facing);
                    return;
                }
                if (Field != null && pressedAttack) tapUntil=Time.time+.14f;
                TickReap();
                return;
            }
            if (State == ActionState.Charging)
            {
                if (Field != null && skill.IsPressed()) CampWalk(input,WoodsCombat ? .58f : .43f);
                TickCharge();
                return;
            }
            if (State == ActionState.ChargeRelease)
            {
                TickRelease();
                return;
            }
            if (State == ActionState.Guard)
            {
                crimsonFrame=GreatswordCut.Guard+Mathf.Min(7,(int)((Time.time-stateStart)*24));
                if (Time.time-stateStart < .34f) return;
                Enter(ActionState.Free);
            }
            if (State == ActionState.Windup || State == ActionState.Impact || State == ActionState.Recover)
            {
                // Accept a second tap as the blade starts forward, but queue only one follow-up.
                if (Field != null) CampHeavyStep(input);
                if (pressedAttack && (State != ActionState.Windup || Time.time - stateStart >= windup*(Field != null ? .36f : .55f)))
                    bufferedCut = true;
                // Keep an R press over a held basic attack. A short tap is buffered only at the end of recovery.
                if (skill.WasPressedThisFrame() && CanCharge) queuedCharge = true;
                if (queuedCharge && !skill.IsPressed() &&
                    (State != ActionState.Recover || Time.time - stateStart < RecoveryDuration - .12f))
                    queuedCharge = false;
                TickHeavy();
                return;
            }
            bool landed=State==ActionState.Dodge;
            if (State == ActionState.Dodge)
            {
                if (Field != null && skill.WasPressedThisFrame()) skillIntentUntil=Time.time+.14f;
                // Buffer the button only. Aim stays live until the landing frame.
                if (!Transformed && dodgeUntil-Time.time <= DodgeAttackBuffer && pressedAttack)
                    queuedAfterDodge=true;
                float progress = Mathf.Clamp01(1f - (dodgeUntil - Time.time) / Mathf.Max(0.001f, dodgeTime));
                float Distance(float u) => u * (1.55f - .55f*u);
                Move(dodgeDir * (dodgeDistance * (Distance(progress) - Distance(dodgeProgress))));
                dodgeProgress = progress;
                if (Dodging) return;
                if (HasArt && HasRelic(RelicId.Thread)) threadedUntil = Time.time + 2;
                Enter(ActionState.Free);
            }

            if (wantsGuard)
            {
                // A held charge that was just cancelled by parry belongs to the
                // old action. Do not turn it into another cast on guard recovery.
                consumedHold=skill.IsPressed();
                waitingForCharge=false;
                bufferedGuardUntil=tapUntil=skillIntentUntil=0;
                if (Crimson)
                {
                    queuedCharge = false;
                    bufferedCut = false;
                    heavyStep = 0;
                    counterUntil = 0;
                    GameSound.Play("Blade", .37f, .87f);
                    attackAim=facing;
                    direction=DirectionIndex(facing);
                    crimsonFrame=GreatswordCut.Guard;
                    nextDodge=Time.time+GuardInterval;
                    Enter(ActionState.Guard);
                }
                else if (!Transformed) StartDodge(-facing);
                else StartDodge(input.sqrMagnitude > .01f ? input.normalized : facing);
                return;
            }
            bool wantsSkill=skill.WasPressedThisFrame() || Time.time<skillIntentUntil;
            bool wantsAttack=pressedAttack || Time.time<tapUntil;
            skillIntentUntil=tapUntil=0;
            if ((queuedCharge || wantsSkill) && CanCharge)
            {
                BeginCharge();
                return;
            }
            if (Crimson && (AttackHeld || wantsAttack))
            {
                BeginHeavy();
                return;
            }
            bool steering = input.sqrMagnitude > .0001f;
            if (steering)
            {
                Vector2 before=transform.position;
                // The opening step already supplies the lunge. Do not let forward movement
                // carry us through the target mid-combo. Strafing and retreat stay responsive.
                Vector2 walk = input;
                if (Field != null && HasArt)
                    walk = CampDaggerStep(walk, wantsAttack || (landed && queuedAfterDodge));
                else if (HasArt && (combo.Active || AttackHeld || wantsAttack || (landed && queuedAfterDodge)))
                {
                    Vector2 forward = combo.Active ? attackAim : facing;
                    bool inReach=linkedEnemy && !linkedEnemy.Dead &&
                        Vector2.Distance(transform.position,linkedEnemy.transform.position)<1.22f;
                    if (!combo.Active || combo.Step==1 || inReach)
                        walk -= forward * Mathf.Max(0f, Vector2.Dot(walk, forward));
                }
                var step=walk * Character.moveSpeed * Time.deltaTime;
                if(Field?.Woods==true && State==ActionState.Free)
                {
                    if(!combo.Active && !wantsAttack && !AttackHeld && !wantsSkill) step*=Field.TravelScale;
                    transform.position=Field.Walk(before,step);
                }
                else Move(step);
                strideStep=(Vector2)transform.position-before;
                // Keep locomotion separate from blade travel.
                if (combo.Active) attackOrigin+=strideStep;
            }
            if (!Transformed)
            {
                if (wantsSkill && Skill(0) && SkillCooldown01(0) <= 0)
                {
                    if (!combo.Active || (CanLinkReap && combo.Step==1 && combo.InWindup))
                    {
                        BeginReap();
                        return;
                    }
                    bufferedReap = true;
                }
                UpdateCombo(input,landed,wantsAttack);
            }
            if (landed) queuedAfterDodge=false;
            if (!combo.Active)
            {
                direction=DirectionIndex(facing);
            }
            if (Transformed && !Crimson && AttackHeld && Time.time >= nextAttack) DoAttack();
            if (Transformed && !Crimson && skill.WasPressedThisFrame()) TryCast(0);
        }

        // Stop within kicking distance before the first target in the lane.
        float OpeningDistance(float limit)
        {
            if(limit<=0f) return 0;
            Vector2 end=attackOrigin+attackAim*limit;
            float stop=limit;
            foreach(var enemy in Enemy.Alive)
            {
                if(!enemy || enemy.Dead || !enemy.gameObject.activeInHierarchy) continue;
                Vector2 point=enemy.transform.position;
                if(!DaggerCombo.InReach(1,attackOrigin,end,attackAim,point,Character.attackRange,Character.attackArc)) continue;
                if(UseForestRoutes && !ForestRoutes.Clear(attackOrigin,point)) continue;
                if(Field!=null && !Field.Clear(attackOrigin,point)) continue;
                float along=Vector2.Dot(point-attackOrigin,attackAim);
                if(along>=0) stop=Mathf.Min(stop,Mathf.Max(0,along-.78f));
            }
            return stop;
        }

        bool TryLinkedAim(float now,out Vector2 aim)
        {
            aim=facing;
            if(!linkedEnemy || linkedEnemy.Dead || !linkedEnemy.gameObject.activeInHierarchy || !combo.CanLink(now))
            {
                linkedEnemy=null;
                return false;
            }
            Vector2 offset=linkedEnemy.transform.position-transform.position;
            if(offset.magnitude>DaggerReach || !CampLink(offset) ||
                (UseForestRoutes && !ForestRoutes.Clear(transform.position,linkedEnemy.transform.position)))
            {
                linkedEnemy=null;
                return false;
            }
            aim=offset.sqrMagnitude>.0001f ? offset.normalized : attackAim;
            return true;
        }

        void UpdateCombo(Vector2 input,bool landed,bool wantsAttack)
        {
            // 명중한 공격 프레임만 연장하고 회피와 다른 유닛의 시간은 유지한다.
            float held = Mathf.Min(Time.deltaTime, hitPause);
            clockDelay += held;
            hitPause -= held;
            float now = Time.time - clockDelay;
            bool locked=TryLinkedAim(now,out var targetAim);
            if (combo.Active)
            {
                if(combo.Step>1 && combo.InWindup && (Field==null || combo.AimProgress<1))
                    attackAim=locked ? targetAim : facing;
                float before = combo.Advance;
                bool contact = combo.Tick(now);
                float advance=combo.Advance-before;
                if(advance>0 && cutDistance>0)
                {
                    float travel=advance*cutDistance/DaggerCombo.Distance(combo.Step);
                    if(UseForestRoutes)
                    {
                        float safe=ForestRoutes.Ray(transform.position,attackAim,travel);
                        if(safe<travel || !ForestMap.CanStand((Vector2)transform.position+attackAim*travel))
                        {
                            travel=Mathf.Max(0,safe-.09f);
                            cutDistance=0;
                        }
                    }
                    Move(attackAim*travel);
                }
                if (contact)
                {
                    if (combo.Step==1) linkedUntil=0;
                    Fx.Cut(attackOrigin,transform.position,attackAim,combo.Step);
                    if (ResolveHit(combo.Step, attackOrigin, attackAim) && combo.Step == DaggerCombo.Count && Enemy.Alive.Count>0)
                    {
                        linkedUntil = Time.time + DaggerEndWindow;
                        lastStabAim = attackAim;
                    }
                }
                if (!combo.Active)
                {
                    Enter(ActionState.Free);
                    if (bufferedReap && Skill(0) && SkillCooldown01(0) <= 0)
                    {
                        BeginReap();
                        return;
                    }
                    bufferedReap = false;
                }
            }
            bool pressed=(!blockHeldAttack && wantsAttack) || (landed && queuedAfterDodge);
            if (!combo.TryStart(now, pressed, AttackHeld, Character.attackCooldown*(WoodsCombat ? .8f : 1))) return;
            landingCut=landed;
            if (combo.Step == 1)
            {
                linkedEnemy = null;
            }
            if (combo.Step == 2) GameSound.Play("Air", .42f, 1.26f);
            else GameSound.Play("Blade", WoodsCombat ? .27f : .33f, WoodsCombat ? 1.68f : combo.Step == 3 ? 1.31f : 1.12f);
            attackAim = combo.Step>1 && TryLinkedAim(now,out var nextAim)
                ? nextAim : CampMeleeAim(facing,DaggerReach+DaggerCombo.Distance(combo.Step));
            attackOrigin = transform.position;
            cutDistance=OpeningDistance(DaggerCombo.Distance(combo.Step)*DaggerCombo.Drive(input,attackAim));
            direction = DirectionIndex(attackAim);
            Enter(ActionState.Combo);
            if(combo.Step==1) Fx.Dust(transform.position,-attackAim);
        }

        // 방을 넘거나 변신할 때 이전 위치에서 시작한 이동이나 예약 공격을 이어 가지 않는다.
        public void CancelActions()
        {
            parryCast=false;
            ResetCampMotion();
            linkedEnemy=null;
            threadedUntil=0;
            finishing=waitingForCharge=false;
            bufferedGuardUntil=tapUntil=skillIntentUntil=0;
            ResetMelee();
            ClearCharge();
            combo.Cancel();
            Enter(ActionState.Free);
            counter=holdDeflection=false;
            nextDodge=nextAttack=0;
            counterUntil=hitPause=clockDelay=0;
            stride?.Hide();
            hoodStride?.Hide();
            Fx?.Clear();
            dodgeProgress = 1;
            queuedAfterDodge=false;
            dodgeUntil = 0;
            storyStep = Vector2.zero;
            view?.Reset();
        }

        public void ClearRoomEffects() { dashTargets.Clear(); dashRefund=false; ClearAnswers(); echoes.Clear(); skills?.Clear(); }

        void OnDisable() => CancelActions();
        void OnDestroy()
        {
            ReleaseEdge();
            ReleaseStrokes();
            campRollView?.Dispose();
            DisposeWard();
            defeat?.Dispose();
            combat?.Dispose();
            stride?.Dispose();
            hoodStride?.Dispose();
            view?.Dispose();
            Fx?.Dispose();
            skills?.Dispose();
        }


        // 회피 시작: 공격 모션을 끊고, dodgeTime초 동안 dir로 대시. 다음 회피 가능 = 회피 끝 + dodgeCooldown.
        void StartDodge(Vector2 dir)
        {
            linkedEnemy=null;
            combo.Cancel();
            Enter(ActionState.Dodge);
            queuedAfterDodge=false;
            dodgeProgress = 0;
            view?.Reset();
            direction = DirectionIndex(Transformed ? dir : facing);
            hitPause = 0;
            Fx.Dust(transform.position,-dir);
            dodgeDir = dir;
            ResetMelee();
            GameSound.Play("Air", .43f, 1.06f);
            dodgeUntil = Time.time + dodgeTime;
            nextDodge = dodgeUntil + dodgeCooldown;
        }

        // 변신 캐릭터는 각자의 부채꼴 범위와 공격 간격을 그대로 쓴다.
        void DoAttack()
        {
            nextAttack = Time.time + Character.attackCooldown;
            Fx.Sweep(transform.position,facing,Character.attackRange,Character.attackArc);

            ResolveHit(0, transform.position, facing);
        }

        // 피격: 회피 중이거나 변신 연출 중이면 무적이라 무시한다.
        public void ReceiveStrike(Enemy source,float damage, Vector2 direction)
        {
            bool guarding=Parrying;
            TakeHit(damage,direction);
            if (guarding && !Parrying && !Dead && counterUntil>Time.time) source.Deflect(-direction);
        }

        public override void TakeHit(float damage, Vector2 dir)
        {
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
            if (Dead || Dodging || Transforming || CampInvulnerable || Field?.Paused==true) return;
            if (Parrying && Vector2.Dot(attackAim,-dir.normalized)>ParryDot)
=======
>>>>>>> Stashed changes
            if (InStory || runEnded || Dead || Dodging || Transforming) return;
            if (Parrying && Vector2.Dot(attackAim,-dir.normalized)>.1f)
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
            {
                StopKnockback();
                Fx.Parry(transform.position,attackAim);
                GameSound.Play("Steel", .79f, 1.16f);
                GameSound.Play("Hammer", WoodsCombat ? .20f : .48f, 1.25f);
                view?.Kick(-attackAim,3);
                countedRiposte=false;
                counterUntil=Time.time+(WoodsCombat && BladeStyle==1 ? 1.35f : .95f);
                holdDeflection=true;
                nextAttack=Time.time;
                Enter(ActionState.Free);
                return;
            }
            if (damage > 0 && Time.time < hurtUntil) return;
            if (damage > 0)
            {
                hurtUntil=Time.time+.45f;
                if (ThimbleReady)
                {
                    SetWard(false);
                    damage *= .7f;
                    GameSound.Play("Steel", .38f, 1.26f);
                }
            }
            if (Field != null && damage > 0) CampHurt(dir);
            base.TakeHit(damage, dir);
            GameSound.Play("Kick", .57f, .8f);
            Fx.Burst(transform.position, dir, false, true);
        }

        protected override void OnDeath()
        {
            FinishRun();
            Died?.Invoke();
        }

        // 변신 직후에는 새 옷의 색이 돌아오고,
        // 회피 중간에 잔상이 잘 보이도록 투명도를 바꾸고 착지하며 복원한다.
        protected override Color CurrentColor
        {
            get
            {
                if (Transforming) return Color.Lerp(baseColor,new Color(1,.57f,.49f,.55f),
                    (transformingUntil-Time.time)/transformTime);
                var c = baseColor;
                if (Dodging) c.a = .62f+.32f*Mathf.Abs(2*dodgeProgress-1);
                else if (Dead) c = Color.gray;
                else if (hurtUntil>Time.time) c = Color.Lerp(c,new Color(1,.39f,.39f,.76f),
                    Mathf.Clamp01((hurtUntil-Time.time)/.37f));
                return c;
            }
        }

        // 방향 벡터를 8방향 번호(0~7)로 바꾼다.
        // 각도 = atan2(y, x)를 도(-180~180)로 → 45도로 나눠 반올림 → +8 후 8로 나눈 나머지(음수 방지).
        // 예) 오른쪽 0, 위 2, 왼쪽 4, 아래 6.
        static int DirectionIndex(Vector2 dir) =>
            (Mathf.RoundToInt(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg / 45f) + 8) % 8;

        // 그리기: 그림이 있으면 상태에 맞는 프레임을 고르고, 없으면 임시 공격 사각형(slash)을 보여 준다.
        protected override void LateUpdate()
        {
            if (Field?.Paused==true)
            {
                // The pre-fight and result screens still need a correctly sorted idle
                // or defeat pose. The settings screen freezes the simulation clock.
                if (Time.timeScale==0) return;
                StopKnockback();
            }
            base.LateUpdate();
            if(steel)steel.enabled=false;
            DrawPlayer();
            DrawChorus();
            Fx.Draw();
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
            if (Field!=null) CampFlinch();
            DrawWard();
            RevealOccludedPose();
        }

        SpriteRenderer occluded;

        // Keep the same pixel pose legible through a tall enemy. Copying after
        // DrawPlayer also catches the kick, cloak and the final frame of a parry.
        void RevealOccludedPose()
        {
            float cover = 0;
            if (!InStory && !Dead && body.enabled && body.sprite)
            {
                foreach (var enemy in Enemy.Alive)
                {
                    if (!enemy || !enemy.isActiveAndEnabled || enemy.Dead) continue;
                    Vector2 gap = transform.position - enemy.transform.position;
                    if (gap.y < -.01f) continue;
                    float width = enemy.King ? 1.50f : 1.13f;
                    float height = enemy.King ? 2.67f : 1.12f;
                    float x = Mathf.InverseLerp(width, width * .42f, Mathf.Abs(gap.x));
                    float y = Mathf.InverseLerp(height, height * .54f, gap.y);
                    cover = Mathf.Max(cover, x*y);
                }
            }
            if (cover <= 0)
            {
                if (occluded) occluded.enabled=false;
                return;
            }
            if (!occluded)
            {
                occluded = new GameObject("Visible behind foe").AddComponent<SpriteRenderer>();
                occluded.transform.SetParent(body.transform,false);
                occluded.sortingLayerID = body.sortingLayerID;
                occluded.sortingOrder = 920;
                occluded.sharedMaterial = body.sharedMaterial;
            }
            occluded.enabled = true;
            occluded.sprite = body.sprite;
            occluded.flipX = body.flipX;
            occluded.flipY = body.flipY;
            Color c = body.color;
            c.a *= cover*.87f;
            occluded.color = c;
        }

        void DrawPlayer()
        {
            bool braced = !InStory && State == ActionState.Windup;
            Vector2 preview = Field != null && braced
                ? CampPreview()
                : braced && !InForest
                ? ZoneRun.ClampToRoom((Vector2)transform.position + attackAim * (heavyDistance - heavyAdvance), WalkBounds)
                : transform.position;
            Fx.HeavyWindup(preview, attackAim, heavy.Range, heavy.Arc, heavyStep,
                braced ? Mathf.Clamp01((Time.time-stateStart)/windup) : -1, Field);
            Fx.ChargeGuide(!InStory && (State == ActionState.Charging || State == ActionState.ChargeRelease)
                ? CurrentCharge() : default, ChargeProgress, Field);
            Fx.Defense(transform.position,attackAim,InStory || Dead ? 0 : nextDodge-Time.time,
                Crimson ? GuardInterval : dodgeTime+dodgeCooldown,Parrying,ChargeTier>0);
            if (CampRolling)
            {
                DrawCampRoll();
                return;
            }
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
            if (InStory)
            {
                if (slash) slash.enabled = false;
                if (Crimson) body.transform.localScale = Vector3.one;
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
                var animation = Crimson ? hoodStride : stride;
                if (Dead && defeat==null) animation.Reset(Vector2.down);
                animation.Draw(facing, storyStep, Time.deltaTime);
                if(Crimson)DrawEdge(-1);
                if (Dead)
                {
                    if (defeat==null)
                    {
                        defeatAt=Time.time;
                        defeat=new DefeatView(body,facing);
                    }
                    defeat.Draw(Time.time-defeatAt);
                }
                return;
            }
            bool free=State==ActionState.Free && !Dead && !Transforming && controls!=null;
            if (Transformed && !Crimson)
            {
                hoodStride.Hide();
                view?.Draw(stride.Row,-1,false);
                if(slash) slash.enabled=false;
                stride.Draw(facing,free?strideStep:Vector2.zero,Time.deltaTime);
                return;
            }
            if (!HasArt) stride.Hide();
            if (!Crimson) hoodStride.Hide();
=======
>>>>>>> Stashed changes
                (Crimson ? hoodStride : stride).Draw(facing, strideStep, Time.deltaTime);
                return;
            }
            bool free=State==ActionState.Free && !runEnded && !Dead && !Transforming && controls!=null;
            if (!HasArt || (!free && !combo.Active && !Dodging)) stride.Hide();
            if (!Crimson || Dead || Transforming) hoodStride.Hide();
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
            if (HasArt)
            {
                if (slash) slash.enabled = false;
                if (free)
                {
                    stride.Draw(facing,strideStep,Time.deltaTime);
                    view?.Draw(stride.Row,-1,false);
                    return;
                }
                bool active = !Dead && !Transforming;
                int action = -1;
                if (active && Dodging)
                {
                    // Backstep away from the initial aim. Only the landing turns toward a new cursor position.
                    if (dodgeProgress<.6f)
                        stride.ActionPose(-dodgeDir,1);
                    else
                        stride.ActionPose(facing,Mathf.InverseLerp(.6f,.94f,dodgeProgress));
                    action=CombatFrames.StrikeCount+Mathf.Min(CombatFrames.DodgeCount-1,
                        Mathf.FloorToInt(dodgeProgress*CombatFrames.DodgeCount+.0001f));
                }
                else if (active && State == ActionState.Reap)
                {
                    stride.ActionPose(attackAim, Mathf.Clamp01((reapFrame+1) / 4f));
                    action = DaggerCombo.ReapStart + reapFrame;
                }
                else if (active && combo.Active)
                {
                    stride.ActionPose(attackAim,combo.AimProgress);
                    action=landingCut && combo.Frame<CombatFrames.LandingCount
                        ? CombatFrames.LandingStart+combo.Frame : combo.Frame;
                }
                if (action < 0 || view == null)
                    stride.Draw(facing, Vector2.zero, Time.deltaTime);
                bool trail = (Dodging && dodgeProgress<.62f) || (combo.Active && cutDistance>0 && combo.Advance<DaggerCombo.Distance(combo.Step));
                view?.Draw(stride.Row, action, trail);
                return;
            }
            view?.Draw(hoodStride.Row,-1,false);
            if (Crimson)
            {
                body.transform.localScale = Vector3.one;
                body.transform.localPosition = Vector3.zero;
                // Moving ends the held pose, not the 0.95 s counter opportunity.
                if (strideStep.sqrMagnitude>.000001f || !CounterReady) holdDeflection=false;
                bool action = !Dead && !Transforming && (State!=ActionState.Free || holdDeflection);
                if (!action || !crimsonSheet || combat==null)
                {
                    hoodStride.Draw(facing,free ? strideStep : Vector2.zero,Time.deltaTime);
                    DrawEdge(-1);
                }
                else
                {
                    float turn=State==ActionState.Windup ? (crimsonFrame-heavy.First+1)/4f : 1f;
                    hoodStride.ActionPose(State==ActionState.Free ? facing : InstantR ? InstantFacing() : attackAim,turn);
                    int frame=State==ActionState.Free ? GreatswordCut.Deflect : crimsonFrame;
                    body.sprite=DrawnBlade(hoodStride.Row,frame);
                    DrawEdge(frame);
                    if (InstantR || WoodsCombat && (HeavyStep>0 || chargedSkill && State!=ActionState.Charging))
                        DrawChargeTrace();
                    body.flipX=false;
                }
                if (slash) slash.enabled = false;
                baseColor = Color.white;
                return;
            }
        }
    }
}
