using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Zone
{
    // 구역(Run 씬)에서 조작하는 주인공.
    // - 8방향 이동, 기본 단검 5연타와 변신 캐릭터의 부채꼴 공격(누르고 있으면 연속), 회피(짧은 무적 대시), 스킬 1·2.
    // - 조준: 키보드는 마지막으로 움직인 방향. 게임패드는 오른쪽 스틱을 기울이면 그 방향, 놓으면 이동 방향.
    // - 만난 주인공으로 변신하면 외형·이동 속도·기본 공격·스킬이 그 캐릭터(CharacterData) 것으로 바뀐다. 규칙은 HeroSlots.
    // - 스킬 쿨타임은 캐릭터마다 따로 돈다(변신했다 돌아와도 초기화되지 않는다).
    // 입력(InputAction)은 ZoneRun이 만들어 BindInput으로 넘겨 준다.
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
        [Tooltip("동쪽부터 반시계 방향으로 8장. 한 장에 공격 96칸, 회피 8칸, 타격 효과 6칸")]
        [SerializeField] Texture2D[] combatSheets;
        [SerializeField] AudioClip[] swingSounds, hitSounds;
        readonly DaggerCombo combo = new();
        DaggerView view;
        AudioSource sound;
        Vector2 attackOrigin, attackAim;
        float dodgeProgress = 1f;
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
        public bool Transformed => Character != baseCharacter;

        const float CenterHeight = 0.6f; // 발밑에서 몸 중심까지 높이. 임시 공격 표시(slash)의 기준점

        InputAction move, attack, dodge, skill1, skill2;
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
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            if (combatSheets?.Length == 8 && Array.TrueForAll(combatSheets, sheet => sheet && sheet.width == 1600 && sheet.height == 1760))
                view = new DaggerView(body, combatSheets);
        }

        // ZoneRun이 만든 입력을 받는다. 받기 전에는 Update가 아무것도 하지 않는다.
        public void BindInput(InputAction move, InputAction attack, InputAction dodge, InputAction skill1, InputAction skill2)
        {
            this.move = move; this.attack = attack; this.dodge = dodge; this.skill1 = skill1; this.skill2 = skill2;
        }

        // 새 구역 시작: 기본 캐릭터로, 체력 가득, 만난 주인공·스킬 쿨타임·회피·변신 상태 모두 초기화.
        // (체스판에서 이어지는 판이면 ZoneRun이 이 뒤에 RunState의 주인공과 체력을 다시 넣는다.)
        public void ResetRun()
        {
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
            if (Dead || Transforming) return false;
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
            baseColor = HasArt ? Color.white : c.color;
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
            SkillCaster.Cast(s, transform.position, facing, Power);
        }

        // ---- 매 프레임 ----

        // 회피가 공격보다 우선한다. 공격 도중의 방향 입력은 다음 타격부터 적용한다.
        void Update()
        {
            if (Dead || move == null || Transforming) return;
            if (dodgeProgress < 1f)
            {
                float progress = Mathf.Clamp01(1f - (dodgeUntil - Time.time) / Mathf.Max(0.001f, dodgeTime));
                Move(dodgeDir * (dodgeDistance * (progress - dodgeProgress)));
                dodgeProgress = progress;
                if (Dodging) return;
            }

            var input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            Aim(input);
            if (dodge.WasPressedThisFrame() && Time.time >= nextDodge)
            {
                StartDodge(input.sqrMagnitude > 0.01f ? input.normalized : facing);
                return;
            }

            if (!Transformed) UpdateCombo();
            if (!combo.Active)
            {
                moving = input.sqrMagnitude > 0.01f;
                if (moving) direction = DirectionIndex(input);
                walkPhase = moving ? (walkPhase + Time.deltaTime * 16f * input.magnitude) % 8f : 0f;
                Move(input * Character.moveSpeed * Time.deltaTime);
            }
            if (Transformed && attack.IsPressed() && Time.time >= nextAttack) DoAttack();
            if (skill1.WasPressedThisFrame()) TryCast(0);
            if (skill2.WasPressedThisFrame()) TryCast(1);
        }

        void UpdateCombo()
        {
            float now = Time.time;
            if (combo.Active)
            {
                float before = combo.Advance;
                bool contact = combo.Tick(now);
                Move(attackAim * (combo.Advance - before));
                if (contact) ResolveHit(combo.Step, attackOrigin, attackAim);
            }
            if (!combo.TryStart(now, attack.WasPressedThisFrame(), attack.IsPressed(), Character.attackCooldown)) return;
            attackAim = facing;
            attackOrigin = transform.position;
            direction = DirectionIndex(attackAim);
            moving = false;
            walkPhase = 0;
            Play(swingSounds, combo.Step);
        }

        void Play(AudioClip[] clips, int step)
        {
            if (clips != null && clips.Length >= step && clips[step - 1])
                sound.PlayOneShot(clips[step - 1], 0.75f);
        }

        // 방을 넘거나 변신할 때 이전 위치에서 시작한 이동이나 예약 공격을 이어 가지 않는다.
        public void CancelActions()
        {
            combo.Cancel();
            dodgeProgress = 1;
            dodgeUntil = slashUntil = walkPhase = 0;
            moving = false;
            view?.Reset();
        }

        void OnDisable() => CancelActions();
        void OnDestroy() => view?.Dispose();


        // 조준 방향(facing)을 정한다: 게임패드 오른쪽 스틱을 기울였으면(세기 0.2 이상) 그 방향, 아니면 이동 방향.
        // 아무 입력도 없으면 마지막 방향을 유지한다(멈춰 서서 공격하면 마지막으로 걷던 쪽을 친다).
        void Aim(Vector2 moveInput)
        {
            var stick = Gamepad.current?.rightStick.ReadValue() ?? Vector2.zero;
            var dir = stick.sqrMagnitude > 0.04f ? stick : moveInput;
            if (dir.sqrMagnitude > 0.01f) facing = dir.normalized;
        }

        // 회피 시작: 공격 모션을 끊고, dodgeTime초 동안 dir로 대시. 다음 회피 가능 = 회피 끝 + dodgeCooldown.
        void StartDodge(Vector2 dir)
        {
            combo.Cancel();
            moving = false;
            dodgeProgress = slashUntil = 0;
            view?.Reset();
            direction = DirectionIndex(dir);
            dodgeDir = dir;
            dodgeUntil = Time.time + dodgeTime;
            nextDodge = dodgeUntil + dodgeCooldown;
        }

        // 변신 캐릭터는 각자의 부채꼴 범위와 공격 간격을 그대로 쓴다.
        void DoAttack()
        {
            nextAttack = Time.time + Character.attackCooldown;
            slashUntil = Time.time + 0.1f;
            ResolveHit(0, transform.position, facing);
        }

        void ResolveHit(int step, Vector2 origin, Vector2 aim)
        {
            Vector2 end = transform.position;
            bool hit = false;
            // 사망한 몬스터는 즉시 Alive에서 빠진다. SkillCaster와 같은 방식으로 사본을 순회한다.
            foreach (var enemy in Enemy.Alive.ToArray())
            {
                Vector2 point = enemy.transform.position;
                if (!DaggerCombo.InReach(step, origin, end, aim, point, Character.attackRange, Character.attackArc)) continue;
                var delta = point - end;
                Vector2 push = step == DaggerCombo.Count || delta.sqrMagnitude < 0.0001f ? aim : delta.normalized;
                if (step > 0) view?.Impact(step, point);
                enemy.TakeHit(Power, push);
                hit = true;
            }
            if (hit && step > 0) Play(hitSounds, step);
        }


        // 피격: 회피 중이거나 변신 연출 중이면 무적이라 무시한다.
        public override void TakeHit(float damage, Vector2 dir)
        {
            if (!Dodging && !Transforming) base.TakeHit(damage, dir);
        }

        protected override void OnDeath()
        {
            CancelActions();
            Died?.Invoke();
        }

        // 몸 색: 변신 연출 중이면 초당 10번 하얗게 깜빡임(0.05초마다 흰색/원래 색 번갈아),
        // 회피 중이면 반투명(투명도 0.4), 죽었으면 회색.
        protected override Color CurrentColor
        {
            get
            {
                if (Transforming) return (int)(Time.time * 20) % 2 == 0 ? Color.white : baseColor;
                var c = baseColor;
                if (Dodging) c.a = 0.4f;
                else if (Dead) c = Color.gray;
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
            base.LateUpdate();
            if (HasArt)
            {
                if (slash) slash.enabled = false;
                bool active = !Dead && !Transforming;
                int frame = active && moving ? (int)walkPhase : 8;
                int action = -1;
                if (active && Dodging) action = 96 + Mathf.Min(7, (int)(dodgeProgress * 8));
                else if (active && combo.Active) action = combo.Frame;
                if (action < 0 || view == null)
                {
                    if (combo.Active) frame = 9 + (combo.Frame / 4) % 4;
                    body.sprite = heroFrames[direction * FramesPerDirection + frame];
                }
                bool trail = Dodging || (combo.Step == DaggerCombo.Count && combo.Advance > 0 && combo.Frame < 88);
                view?.Draw(direction, action, trail);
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
