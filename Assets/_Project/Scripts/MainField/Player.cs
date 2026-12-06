using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.MainField
{
    // 3/4 탑다운 주인공. 8방향 이동, 바라보는 방향의 부채꼴 기본 공격, 회피.
    // 동화 캐릭터로 변신하면 외형·기본 공격 스타일·스킬 1·2가 그 캐릭터 것으로 바뀐다.
    public class Player : Unit
    {
        [Header("Character")]
        [Tooltip("변신 전 주인공")]
        [SerializeField] CharacterData baseCharacter;
        [SerializeField] float transformTime = 1f;
        [SerializeField] float transformCooldown = 5f;

        [Header("Attack")]
        [Tooltip("shortcut: 공격 판정 표시용 사각형, 공격 애니메이션이 생기면 제거")]
        [SerializeField] SpriteRenderer slash;

        [Header("Dodge")]
        [SerializeField] float dodgeDistance = 3f;
        [SerializeField] float dodgeTime = 0.2f;
        [SerializeField] float dodgeCooldown = 0.6f;

        [Header("Auto")]
        [Tooltip("오토일 때 이 거리 안에 적이 있으면 준비된 스킬을 쓴다")]
        [SerializeField] float autoSkillRange = 3f;

        public event Action Died;
        public bool Auto { get; set; }
        public CharacterData Character { get; private set; }

        const float CenterHeight = 0.6f; // 발밑에서 몸 중심까지

        // 성장 수치는 MainFieldGame이 강화 레벨로 정한다(SetStats).
        float attackPower = GrowthRules.Attack(0);

        InputAction move, attack, dodge, skill1, skill2;
        Vector2 facing = Vector2.right, dodgeDir;
        float nextAttack, nextDodge, dodgeUntil, slashUntil, transformingUntil, transformReadyAt;
        readonly float[] skillReadyAt = new float[2];

        bool Dodging => Time.time < dodgeUntil;
        bool Transforming => Time.time < transformingUntil;
        float Power => attackPower * Character.attackMultiplier;

        protected override void Awake()
        {
            base.Awake();
            MaxHp = Hp = GrowthRules.MaxHp(0);
            if (!baseCharacter)
            {
                Debug.LogWarning("[DongHwa] Player의 Base Character가 비어 있어 기본값을 씁니다. DongHwa > Update Main Field Scene 으로 채우세요.", this);
                baseCharacter = ScriptableObject.CreateInstance<CharacterData>();
                baseCharacter.color = body.color;
            }
            Apply(baseCharacter);
        }

        public void BindInput(InputAction move, InputAction attack, InputAction dodge, InputAction skill1, InputAction skill2)
        {
            this.move = move; this.attack = attack; this.dodge = dodge; this.skill1 = skill1; this.skill2 = skill2;
        }

        public void Revive() => Hp = MaxHp;

        // 최대 체력이 오르면 오른 만큼 현재 체력도 채운다.
        public void SetStats(float attack, float maxHp)
        {
            attackPower = attack;
            if (!Dead) Hp += maxHp - MaxHp;
            MaxHp = maxHp;
        }

        // 저장된 캐릭터로 바로 바꾼다(연출·쿨타임 없음).
        public void SetCharacter(CharacterData c)
        {
            if (c) Apply(c);
        }

        // ---- 변신 ----

        public bool CanTransform => !Dead && !Transforming && Time.time >= transformReadyAt;
        public float TransformCooldown01 => Mathf.Clamp01((transformReadyAt - Time.time) / (transformTime + transformCooldown));

        public bool TransformTo(CharacterData c)
        {
            if (!c || c == Character || !CanTransform) return false;
            Apply(c);
            transformingUntil = Time.time + transformTime; // 연출 중에는 무적, 행동 불가
            transformReadyAt = transformingUntil + transformCooldown;
            return true;
        }

        void Apply(CharacterData c)
        {
            Character = c;
            baseColor = c.color;
            body.transform.localScale = new Vector3(c.bodySize.x, c.bodySize.y, 1);
            skillReadyAt[0] = skillReadyAt[1] = 0;
        }

        // ---- 스킬 ----

        public SkillData Skill(int i) => i == 0 ? Character.skill1 : Character.skill2;

        public float SkillCooldown01(int i)
        {
            var s = Skill(i);
            return s ? Mathf.Clamp01((skillReadyAt[i] - Time.time) / s.cooldown) : 0;
        }

        void TryCast(int i)
        {
            var s = Skill(i);
            if (!s || Time.time < skillReadyAt[i]) return;
            skillReadyAt[i] = Time.time + s.cooldown;
            SkillCaster.Cast(s, transform.position, facing, Power);
        }

        // ---- 매 프레임 ----

        void Update()
        {
            if (Dead || move == null || Transforming) return;
            if (Dodging)
            {
                Move(dodgeDir * (dodgeDistance / dodgeTime) * Time.deltaTime);
                return;
            }

            var input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            bool wantAttack = attack.IsPressed(); // 누르고 있으면 계속 공격
            bool enemyNear = false;
            // 오토 중에도 조이스틱을 움직이면 그 순간은 직접 조작이 우선한다.
            if (Auto && input.sqrMagnitude < 0.01f) AutoInput(ref input, ref wantAttack, out enemyNear);

            if (input.sqrMagnitude > 0.01f) facing = input.normalized;
            Move(input * Character.moveSpeed * Time.deltaTime);

            if (wantAttack && Time.time >= nextAttack) DoAttack();
            if (skill1.WasPressedThisFrame() || enemyNear) TryCast(0);
            if (skill2.WasPressedThisFrame() || enemyNear) TryCast(1);

            if (dodge.WasPressedThisFrame() && Time.time >= nextDodge)
            {
                dodgeDir = input.sqrMagnitude > 0.01f ? input.normalized : facing;
                dodgeUntil = Time.time + dodgeTime;
                nextDodge = dodgeUntil + dodgeCooldown;
            }
        }

        // 오토: 가장 가까운 적에게 다가가 사거리 안이면 그쪽을 보고 공격한다. 회피는 쓰지 않는다.
        void AutoInput(ref Vector2 input, ref bool wantAttack, out bool enemyNear)
        {
            enemyNear = false;
            Enemy nearest = null;
            float best = float.MaxValue;
            foreach (var e in Enemy.Alive)
            {
                float dist = ((Vector2)(e.transform.position - transform.position)).sqrMagnitude;
                if (dist < best) { best = dist; nearest = e; }
            }
            if (!nearest) return;

            var d = (Vector2)(nearest.transform.position - transform.position);
            enemyNear = d.magnitude <= autoSkillRange;
            if (d.magnitude <= Character.attackRange * 0.8f)
            {
                if (d != Vector2.zero) facing = d.normalized;
                wantAttack = true;
                return;
            }
            input = d.normalized;
        }

        void DoAttack()
        {
            nextAttack = Time.time + Character.attackCooldown;
            slashUntil = Time.time + 0.1f;

            float minDot = Mathf.Cos(Character.attackArc * 0.5f * Mathf.Deg2Rad);
            var origin = (Vector2)transform.position;
            foreach (var enemy in Enemy.Alive.ToArray())
            {
                var d = (Vector2)enemy.transform.position - origin;
                float dist = d.magnitude;
                // 몸이 겹칠 만큼 가까우면 방향과 상관없이 맞는다.
                bool inArc = dist < 0.4f || Vector2.Dot(d / dist, facing) >= minDot;
                if (dist <= Character.attackRange && inArc) enemy.TakeHit(Power, dist > 0 ? d : facing);
            }
        }

        public override void TakeHit(float damage, Vector2 dir)
        {
            if (!Dodging && !Transforming) base.TakeHit(damage, dir); // 회피·변신 중 무적
        }

        protected override void OnDeath() => Died?.Invoke();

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

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!slash) return;
            // Square 스프라이트는 피벗이 아래 가운데라, 몸 중심에서 바라보는 방향으로 뻗는다.
            slash.enabled = Time.time < slashUntil;
            slash.transform.localPosition = new Vector3(0, CenterHeight);
            slash.transform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, facing));
            slash.transform.localScale = new Vector3(0.8f, Character.attackRange, 1);
            slash.sortingOrder = body.sortingOrder + 1;
        }
    }
}
