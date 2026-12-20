using System;
using DongHwa.Common;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Zone
{
    // 움직임과 조준을 독립적으로 읽고 공격 시작 시점에만 방향을 잠근다.
    public class Player : Unit
    {
        [Header("Character")]
        [Tooltip("변신 전 주인공")]
        [SerializeField] CharacterData baseCharacter;
        [Tooltip("변신 연출 시간. 이 동안 무적이고 행동할 수 없다")]
        [SerializeField] float transformTime = 1f;

        [Header("Stats")]
        [SerializeField] float attackPower = 10f; // 기본 공격력. 실제 피해 = attackPower × 캐릭터 attackMultiplier
        [SerializeField] float maxHp = 100f;

        [Header("Attack")]
        [Tooltip("변신 캐릭터의 공격 범위 표시")]
        [SerializeField] SpriteRenderer slash;
        // 기본 캐릭터의 그림 프레임. 8방향 × 13장 = 104장.
        // 방향 순서: 동쪽(0)부터 반시계 방향 45도씩(1 = 북동, 2 = 북, ... 7 = 남동).
        // 방향마다: 0~7 걷기 8장, 8 대기 1장, 9~12 공격 4장. 프레임 번호 = 방향 × 13 + 장 번호.
        [SerializeField] Sprite[] heroFrames;
        const int FramesPerDirection = 13;
        Sprite placeholder;          // 그림이 없는 캐릭터(변신 주인공)가 쓰는 임시 사각형 스프라이트
        int direction = 7;           // 지금 몸이 향한 방향(0~7). 처음은 남동
        float walkPhase;
        bool moving;

        [Header("Dagger / 기본 주인공")]
        [Tooltip("동쪽부터 반시계 방향으로 8장. 한 장에 단검 4방향과 회피 및 타격 효과")]
        [SerializeField] Texture2D[] combatSheets;
        [SerializeField] Texture2D crimsonSheet;
        [SerializeField] TextAsset combatLayout;
        CombatFrames combat;
        GameplayInput controls;
        SkillCaster skills;
        Camera aimCamera;
        CharacterData redHood;
        bool Crimson => Transformed && Character == redHood;
        public enum ActionState { Free, Combo, Dodge, Guard, Windup, Impact, Recover }
        public ActionState State { get; private set; }
        public Vector2 Facing => facing;
        public bool Parrying => State == ActionState.Guard && Time.time < stateStart+.18f;
        float stateStart, counterUntil, heavyAdvance;
        bool counter;
        int crimsonFrame;
        void Enter(ActionState state)
        {
            State=state;
            stateStart=Time.time;
        }
        readonly DaggerCombo combo = new();
        DaggerView view;
        StrideView stride,hoodStride;
        Vector2 strideStep;
        public int VisualHeading => (Crimson?hoodStride:stride)?.Row ?? direction*4;
        internal CombatFx Fx { get; private set; }
        float hitPause, clockDelay;

        Vector2 attackOrigin, attackAim;
        float cutDistance;
        Enemy linkedEnemy;
        float dodgeProgress = 1f;
        const float DodgeAttackBuffer = .12f;
        bool queuedAfterDodge, landingCut;
        // 그림 프레임으로 그릴지: 변신하지 않았고 104장이 모두 있을 때만.
        bool HasArt => !Transformed && heroFrames?.Length == 8 * FramesPerDirection;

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
        public Sprite HoodSprite { get; set; }
        public bool InStory { get; set; }
        bool runEnded;
        // 연출 중에는 실제 이동량만 보행 시트에 전달한다. 입력과 전투 타이머는 건드리지 않는다.
        internal void StoryPose(Vector2 look, Vector2 step = default)
        {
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
        }

        public bool Transformed => Character != baseCharacter;

        const float CenterHeight = 0.6f; // 발밑에서 몸 중심까지 높이. 임시 공격 표시(slash)의 기준점

        InputAction attack, dodge, skill;
        Vector2 facing = Vector2.right; // 조준 방향(길이 1)
        Vector2 dodgeDir;
        float nextAttack, nextDodge, dodgeUntil, slashUntil, transformingUntil;
        // 캐릭터별 스킬 1·2를 다시 쓸 수 있는 시각. [0] = 스킬 1, [1] = 스킬 2.
        readonly Dictionary<CharacterData, float[]> skillReadyAt = new();

        bool Dodging => Time.time < dodgeUntil;
        bool Transforming => Time.time < transformingUntil;
        // 지금 캐릭터의 공격력 = 기본 공격력 × 캐릭터 배율. 기본 공격과 스킬 피해 계산에 쓴다.
        float Power => attackPower * Character.attackMultiplier;

        protected override void Awake()
        {
            base.Awake();
            placeholder = body.sprite;
            MaxHp = Hp = maxHp;
            if (!baseCharacter)
            {
                Debug.LogWarning("[DongHwa] Player의 Base Character가 비어 있어 기본값을 씁니다. 인스펙터에서 Data/Characters/Hero 를 연결하세요.", this);
                baseCharacter = ScriptableObject.CreateInstance<CharacterData>();
                baseCharacter.color = body.color;
            }
            Apply(baseCharacter);
            stride=new StrideView(body);
            hoodStride=new StrideView(body,true);
            Fx = new CombatFx();
            skills=new SkillCaster();
            if (combatLayout && combatSheets?.Length == 8 && Array.TrueForAll(combatSheets, sheet => sheet != null))
            {
                combat = new CombatFrames(combatSheets,crimsonSheet,combatLayout);
                view = new DaggerView(body,combat);
            }
        }

        public void BindInput(GameplayInput input, CharacterData hood)
        {
            controls=input;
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
            runEnded = false;
            skills.Clear();
            Slots.Clear();
            skillReadyAt.Clear();
            Apply(baseCharacter);
            transformingUntil = nextAttack = nextDodge = 0;
            Hp = MaxHp;
        }

        // 체력을 amount만큼 회복한다(최대 체력을 넘지 않음).
        public void Heal(float amount) => Hp = Mathf.Min(MaxHp, Hp + amount);
        // 체력을 최대 체력의 ratio(0~1) 비율로 맞춘다. 0이 들어와도 최소 1은 남긴다(구역 시작부터 죽지 않게).
        public void SetHpRatio(float ratio) => Hp = Mathf.Max(1f, MaxHp * Mathf.Clamp01(ratio));

        // ---- 변신 (슬롯 0~2) ----

        // 슬롯(0부터)을 골라 변신하거나 기본 캐릭터로 돌아간다. 성공하면 transformTime초 동안 변신 연출(무적·행동 불가).
        // 죽었거나, 변신 연출 중이거나, HeroSlots 규칙상 고를 수 없으면 false.
        public bool SelectSlot(int slot)
        {
            if (InStory || runEnded || Dead || Transforming) return false;
            if (!Slots.TrySelect(slot, Transformed ? Character : null, Time.time, out var next)) return false;
            Apply(next ? next : baseCharacter);
            transformingUntil = Time.time + transformTime;
            return true;
        }

        // 캐릭터 c의 모습으로 바꾼다. 진행 중이던 공격 모션·걷기 프레임은 끊는다.
        // 그림이 있으면(기본 캐릭터) 대기 프레임을 1.3배 크기로, 없으면 임시 사각형을 c의 색·bodySize로 그린다.
        void Apply(CharacterData c)
        {
            Character = c;
            CancelActions();
            body.flipX = false;
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            baseColor = HasArt || Crimson ? Color.white : c.color;
            body.sprite = HasArt ? heroFrames[direction * FramesPerDirection + 8] : placeholder;
            body.transform.localScale = HasArt ? Vector3.one * 1.3f : new Vector3(c.bodySize.x, c.bodySize.y, 1);
        }

        // 캐릭터 c의 스킬 재사용 시각 배열. 처음 묻는 캐릭터면 [0, 0](바로 사용 가능)으로 만든다.
        float[] ReadyAt(CharacterData c)
        {
            if (!skillReadyAt.TryGetValue(c, out var t)) skillReadyAt[c] = t = new float[2];
            return t;
        }

        // ---- 스킬 ----

        // 지금 캐릭터의 스킬 i(0 = 스킬 1, 1 = 스킬 2). 없으면 null.
        public SkillData Skill(int i) => i == 0 ? Character.skill1 : Character.skill2;

        // 스킬 i의 남은 쿨타임 비율(1 = 막 씀, 0 = 사용 가능). = (재사용 시각 - 지금) / 쿨타임, 0~1로 자름.
        public float SkillCooldown01(int i)
        {
            var s = Skill(i);
            return s ? Mathf.Clamp01((ReadyAt(Character)[i] - Time.time) / s.cooldown) : 0;
        }

        // 스킬 i를 쓸 수 있으면 발동하고 쿨타임(지금 + cooldown)을 건다. 없거나 쿨타임 중이면 무시.
        void TryCast(int i)
        {
            var s = Skill(i);
            var readyAt = ReadyAt(Character);
            if (!s || Time.time < readyAt[i]) return;
            readyAt[i] = Time.time + s.cooldown;
            skills.Cast(s, transform.position, facing, Power, InForest);
        }

        // ---- 매 프레임 ----

        // 회피가 공격보다 우선한다. 공격 도중의 방향 입력은 다음 타격부터 적용한다.
        void Update()
        {
            strideStep=Vector2.zero;
            if (runEnded || InStory || Dead || controls == null || Transforming) return;
            var input=controls.Movement;
            facing=controls.Facing(aimCamera,transform.position+Vector3.up*CenterHeight,facing);
            if (State == ActionState.Guard)
            {
                crimsonFrame=16+Mathf.Min(7,(int)((Time.time-stateStart)*24));
                if (Time.time-stateStart < .34f) return;
                Enter(ActionState.Free);
            }
            if (State == ActionState.Windup || State == ActionState.Impact || State == ActionState.Recover)
            {
                TickHeavy();
                return;
            }
            bool landed=State==ActionState.Dodge;
            if (State == ActionState.Dodge)
            {
                // Buffer the button only. Aim stays live until the landing frame.
                if (!Transformed && dodgeUntil-Time.time <= DodgeAttackBuffer && attack.WasPressedThisFrame())
                    queuedAfterDodge=true;
                float progress = Mathf.Clamp01(1f - (dodgeUntil - Time.time) / Mathf.Max(0.001f, dodgeTime));
                float Distance(float u) => u * (1.55f - .55f*u);
                Move(dodgeDir * (dodgeDistance * (Distance(progress) - Distance(dodgeProgress))));
                dodgeProgress = progress;
                if (Dodging) return;
                Enter(ActionState.Free);
            }

            if (dodge.WasPressedThisFrame() && Time.time >= nextDodge)
            {
                if (Crimson)
                {
                    moving=false;
                    attackAim=facing;
                    direction=DirectionIndex(facing);
                    crimsonFrame=16;
                    nextDodge=Time.time+.64f;
                    Enter(ActionState.Guard);
                }
                else StartDodge(input.sqrMagnitude>.01f ? input.normalized : facing);
                return;
            }
            if (Crimson && attack.IsPressed() && Time.time>=nextAttack)
            {
                moving=false;
                attackAim=facing;
                direction=DirectionIndex(facing);
                attackOrigin=transform.position;
                counter=Time.time<counterUntil;
                counterUntil=heavyAdvance=0;
                crimsonFrame=0;
                Enter(ActionState.Windup);
                return;
            }
            bool steering = input.sqrMagnitude > .0001f;
            if (steering)
            {
                Vector2 before=transform.position;
                Move(input * Character.moveSpeed * Time.deltaTime);
                strideStep=(Vector2)transform.position-before;
                // Keep locomotion separate from blade travel.
                if (combo.Active) attackOrigin+=strideStep;
            }
            if (!Transformed) UpdateCombo(input,landed);
            if (landed) queuedAfterDodge=false;
            if (!combo.Active)
            {
                moving=strideStep.sqrMagnitude>.0000001f;
                direction=DirectionIndex(facing);
                walkPhase=moving ? (walkPhase+strideStep.magnitude*4)%8f : 0f;
            }
            if (Transformed && !Crimson && attack.IsPressed() && Time.time >= nextAttack) DoAttack();
            if (skill.WasPressedThisFrame()) TryCast(0);
        }

        // Stop just beyond the last enemy in the lane, so the return cut is in reach.
        float OpeningDistance(float limit)
        {
            if(limit<=1.2f) return limit;
            Vector2 end=attackOrigin+attackAim*limit;
            float last=-1;
            foreach(var enemy in Enemy.Alive)
            {
                if(!enemy || enemy.Dead || !enemy.gameObject.activeInHierarchy) continue;
                Vector2 point=enemy.transform.position;
                if(!DaggerCombo.InReach(1,attackOrigin,end,attackAim,point,Character.attackRange,Character.attackArc)) continue;
                if(InForest && !ForestRoutes.Clear(attackOrigin,point)) continue;
                last=Mathf.Max(last,Vector2.Dot(point-attackOrigin,attackAim));
            }
            return last<0 ? limit : Mathf.Min(limit,last+1.2f);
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
            if(offset.magnitude>Character.attackRange ||
                (InForest && !ForestRoutes.Clear(transform.position,linkedEnemy.transform.position)))
            {
                linkedEnemy=null;
                return false;
            }
            aim=offset.sqrMagnitude>.0001f ? offset.normalized : attackAim;
            return true;
        }

        void UpdateCombo(Vector2 input,bool landed)
        {
            // 명중한 공격 프레임만 연장하고 회피와 다른 유닛의 시간은 유지한다.
            float held = Mathf.Min(Time.deltaTime, hitPause);
            clockDelay += held;
            hitPause -= held;
            float now = Time.time - clockDelay;
            bool locked=TryLinkedAim(now,out var targetAim);
            if (combo.Active)
            {
                if(combo.Step>1 && combo.InWindup) attackAim=locked ? targetAim : facing;
                float before = combo.Advance;
                bool contact = combo.Tick(now);
                float advance=combo.Advance-before;
                if(advance>0 && cutDistance>0)
                {
                    float travel=advance*cutDistance/DaggerCombo.Distance(combo.Step);
                    if(InForest)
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
                    Fx.Cut(attackOrigin,transform.position,attackAim,combo.Step);
                    ResolveHit(combo.Step, attackOrigin, attackAim);
                }
                if (!combo.Active) Enter(ActionState.Free);
            }
            bool pressed=attack.WasPressedThisFrame() || (landed && queuedAfterDodge);
            if (!combo.TryStart(now, pressed, attack.IsPressed(), Character.attackCooldown)) return;
            landingCut=landed;
            if(combo.Step==1) linkedEnemy=null;
            attackAim = combo.Step>1 && TryLinkedAim(now,out var nextAim) ? nextAim : facing;
            attackOrigin = transform.position;
            cutDistance=OpeningDistance(DaggerCombo.Distance(combo.Step)*DaggerCombo.Drive(input,attackAim));
            direction = DirectionIndex(attackAim);
            moving = false;
            walkPhase = 0;
            Enter(ActionState.Combo);
            if(combo.Step==1) Fx.Dust(transform.position,-attackAim);
        }

        void TickHeavy()
        {
            float age=Time.time-stateStart;
            if (State==ActionState.Windup)
            {
                float u=Mathf.Clamp01(age/(counter ? .125f : .34f));
                crimsonFrame=Mathf.Min(7,(int)(u*8));
                float advance=Mathf.SmoothStep(0,counter ? .43f : .38f,Mathf.InverseLerp(.6f,1,u));
                Move(attackAim*(advance-heavyAdvance));
                heavyAdvance=advance;
                if (u<1) return;
                Enter(ActionState.Impact);
                crimsonFrame=8;
                Fx.Sweep(transform.position,attackAim,Character.attackRange,Character.attackArc);
                Fx.Dust(transform.position,-attackAim);
                ResolveHit(0,attackOrigin,attackAim);
                return;
            }
            if (State==ActionState.Impact)
            {
                if (age>=.10f) Enter(ActionState.Recover);
                return;
            }
            crimsonFrame=9+Mathf.Min(6,(int)(age*21));
            if (age>=Mathf.Max(.15f,Character.attackCooldown-.44f)) Enter(ActionState.Free);
        }

        // 방을 넘거나 변신할 때 이전 위치에서 시작한 이동이나 예약 공격을 이어 가지 않는다.
        public void CancelActions()
        {
            linkedEnemy=null;
            combo.Cancel();
            Enter(ActionState.Free);
            counter=false;
            nextDodge=nextAttack=0;
            counterUntil=hitPause=clockDelay=0;
            stride?.Hide();
            hoodStride?.Hide();
            Fx?.Clear();
            dodgeProgress = 1;
            queuedAfterDodge=false;
            dodgeUntil = slashUntil = walkPhase = 0;
            moving = false;
            view?.Reset();
        }

        public void ClearRoomEffects() => skills?.Clear();

        void OnDisable() => CancelActions();
        void OnDestroy()
        {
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
            moving = false;
            Enter(ActionState.Dodge);
            queuedAfterDodge=false;
            dodgeProgress = slashUntil = 0;
            view?.Reset();
            direction = DirectionIndex(dir);
            hitPause = 0;
            Fx.Dust(transform.position,-dir);
            dodgeDir = dir;
            dodgeUntil = Time.time + dodgeTime;
            nextDodge = dodgeUntil + dodgeCooldown;
        }

        // 변신 캐릭터는 각자의 부채꼴 범위와 공격 간격을 그대로 쓴다.
        void DoAttack()
        {
            nextAttack = Time.time + Character.attackCooldown;
            slashUntil = Time.time + .2f;
            Fx.Sweep(transform.position,facing,Character.attackRange,Character.attackArc);

            ResolveHit(0, transform.position, facing);
        }

        void ResolveHit(int step, Vector2 origin, Vector2 aim)
        {
            Vector2 end = transform.position;
            bool hit = false;
            float nearest=float.PositiveInfinity;
            // 사망한 대상은 즉시 목록에서 제거되므로 뒤부터 판정한다.
            for(int i=Enemy.Alive.Count-1;i>=0;i--)
            {
                var enemy=Enemy.Alive[i];
                Vector2 point = enemy.transform.position;
                if (InForest && !ForestRoutes.Clear(end,point)) continue;
                if (!DaggerCombo.InReach(step, origin, end, aim, point, Character.attackRange, Character.attackArc)) continue;
                var delta = point - end;
                Vector2 push = step > 0 || delta.sqrMagnitude < 0.0001f ? aim : delta.normalized;
                if (step > 0)
                {
                    view?.Impact(step, point, push);
                    Fx.CutImpact(point,aim,step);
                }
                else Fx.Burst(point,push,true);
                enemy.TakeHit(Power*(Crimson && counter ? 1.65f : 1f),push);
                if(step>0 && step<DaggerCombo.Count && !enemy.Dead)
                {
                    enemy.StopKnockback();
                    if(step==1 && delta.sqrMagnitude<nearest)
                    {
                        nearest=delta.sqrMagnitude;
                        linkedEnemy=enemy;
                    }
                }
                if (Crimson && !enemy.Dead) enemy.Stun(counter ? .58f : .25f);
                hit = true;
            }
            if (!hit) return;
            if (step > 0) hitPause = step == DaggerCombo.Count ? .062f : .036f;
            else if (Crimson) view?.Kick(aim,6);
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
            if (InStory || runEnded || Dead || Dodging || Transforming) return;
            if (Parrying && Vector2.Dot(attackAim,-dir.normalized)>.1f)
            {
                StopKnockback();
                Fx.Burst(transform.position,attackAim,true);
                view?.Kick(-attackAim,3);
                counterUntil=Time.time+.95f;
                nextAttack=Time.time;
                Enter(ActionState.Free);
                return;
            }
            base.TakeHit(damage, dir);
            Fx.Burst(transform.position, dir, false, true);
        }

        protected override void OnDeath()
        {
            FinishRun();
            Died?.Invoke();
        }

        // 몸 색: 변신 연출 중이면 초당 10번 하얗게 깜빡임(0.05초마다 흰색/원래 색 번갈아),
        // 회피 중간에 잔상이 잘 보이도록 투명도를 바꾸고 착지하며 복원한다.
        protected override Color CurrentColor
        {
            get
            {
                if (Transforming) return (int)(Time.time * 20) % 2 == 0 ? Color.white : baseColor;
                var c = baseColor;
                if (Dodging) c.a = .62f+.32f*Mathf.Abs(2*dodgeProgress-1);
                else if (Dead) c = Color.gray;
                return c;
            }
        }

        // 방향 벡터를 8방향 번호(0~7)로 바꾼다.
        // 각도 = atan2(y, x)를 도(-180~180)로 → 45도로 나눠 반올림 → +8 후 8로 나눈 나머지(음수 방지).
        // 예) 오른쪽 0, 위 2, 왼쪽 4, 아래 6.
        static Vector2 Heading(int index) => new(Mathf.Cos(index*Mathf.PI/4),Mathf.Sin(index*Mathf.PI/4));
        static int DirectionIndex(Vector2 dir) =>
            (Mathf.RoundToInt(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg / 45f) + 8) % 8;

        // 그리기: 그림이 있으면 상태에 맞는 프레임을 고르고, 없으면 임시 공격 사각형(slash)을 보여 준다.
        protected override void LateUpdate()
        {
            base.LateUpdate();
            Fx.Draw();
            if (InStory)
            {
                if (slash) slash.enabled = false;
                if (Crimson) body.transform.localScale = Vector3.one;
                (Crimson ? hoodStride : stride).Draw(facing, strideStep, Time.deltaTime);
                return;
            }
            bool free=State==ActionState.Free && !runEnded && !Dead && !Transforming && controls!=null;
            if (!HasArt || (!free && !combo.Active && !Dodging)) stride.Hide();
            if (!Crimson || Dead || Transforming) hoodStride.Hide();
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
                int frame = active && moving ? (int)walkPhase : 8;
                int action = -1;
                if (active && Dodging)
                {
                    // Foot travel stays locked to dodgeDir. Turn back toward the cursor
                    // as the planted foot takes the weight, without resetting stride.
                    if (dodgeProgress<.6f)
                        stride.ActionPose(dodgeDir,Mathf.InverseLerp(0,.22f,dodgeProgress));
                    else
                        stride.ActionPose(facing,Mathf.InverseLerp(.6f,.94f,dodgeProgress));
                    action=CombatFrames.StrikeCount+Mathf.Min(CombatFrames.DodgeCount-1,
                        Mathf.FloorToInt(dodgeProgress*CombatFrames.DodgeCount+.0001f));
                }
                else if (active && combo.Active)
                {
                    stride.ActionPose(attackAim,combo.AimProgress);
                    action=landingCut && combo.Frame<CombatFrames.LandingCount
                        ? CombatFrames.LandingStart+combo.Frame : combo.Frame;
                }
                if (action < 0 || view == null)
                {
                    if (combo.Active) frame = 9 + (combo.Frame / 4) % 4;
                    body.sprite = heroFrames[direction * FramesPerDirection + frame];
                }
                bool trail = (Dodging && dodgeProgress<.62f) || (combo.Active && cutDistance>0 && combo.Advance<DaggerCombo.Distance(combo.Step));
                view?.Draw(stride.Row, action, trail);
                return;
            }
            view?.Draw(hoodStride.Row,-1,false);
            if (Crimson && HoodSprite)
            {
                body.sprite = HoodSprite;
                body.flipX = Heading(direction).x < -.2f;
                body.transform.localScale = Vector3.one;
                body.transform.localPosition=Vector3.up*(moving ? Mathf.Sin(walkPhase*Mathf.PI/2)*.045f : 0);
                if (free && Time.time>=counterUntil)
                {
                    body.transform.localPosition=Vector3.zero;
                    hoodStride.Draw(facing,strideStep,Time.deltaTime);
                }
                else if ((State!=ActionState.Free || counterUntil>Time.time) && crimsonSheet && combat!=null)
                {
                    float turn=State==ActionState.Windup ? crimsonFrame/4f : 1f;
                    hoodStride.ActionPose(State==ActionState.Free ? facing : attackAim,turn);
                    body.sprite=combat.Crimson(hoodStride.Row,State==ActionState.Free ? 21 : crimsonFrame);
                    body.flipX=false;
                }
                if (slash) slash.enabled = false;
                baseColor = Color.white;
                return;
            }
            if (!slash) return;
            // Square 스프라이트는 피벗이 아래 가운데라, 몸 중심에서 바라보는 방향으로 뻗는다(길이 = attackRange, 폭 0.8).
            slash.enabled = Time.time < slashUntil;
            slash.transform.localPosition = new Vector3(0, CenterHeight);
            slash.transform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, facing));
            slash.transform.localScale = new Vector3(0.8f, Character.attackRange, 1);
            slash.sortingOrder = body.sortingOrder + 1;
        }
    }
}
