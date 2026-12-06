using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.MainField
{
    // 3/4 탑다운: 8방향 이동, 바라보는 방향의 부채꼴로 공격한다.
    public class Player : Unit
    {
        [Header("Stats")]
        [SerializeField] float maxHp = 100f;
        [SerializeField] float attackPower = 10f;

        [Header("Move")]
        [SerializeField] float speed = 4f;

        [Header("Attack")]
        [SerializeField] float attackRange = 1.5f;
        [Tooltip("공격 부채꼴의 전체 각도")]
        [SerializeField, Range(30, 360)] float attackArc = 120f;
        [SerializeField] float attackCooldown = 0.3f;
        [Tooltip("shortcut: 공격 판정 표시용 사각형, 공격 애니메이션이 생기면 제거")]
        [SerializeField] SpriteRenderer slash;

        [Header("Dodge")]
        [SerializeField] float dodgeDistance = 3f;
        [SerializeField] float dodgeTime = 0.2f;
        [SerializeField] float dodgeCooldown = 0.6f;

        public event Action Died;
        public bool Auto { get; set; }

        // 몸 중심 높이: 발밑(루트)에서 이만큼 위를 기준으로 거리와 방향을 잰다.
        const float CenterHeight = 0.6f;

        InputAction move, attack, dodge;
        Vector2 facing = Vector2.right, dodgeDir;
        float nextAttack, nextDodge, dodgeUntil, slashUntil;

        bool Dodging => Time.time < dodgeUntil;

        protected override void Awake()
        {
            base.Awake();
            MaxHp = Hp = maxHp;
        }

        public void BindInput(InputAction move, InputAction attack, InputAction dodge)
        {
            this.move = move; this.attack = attack; this.dodge = dodge;
        }

        public void Revive() => Hp = MaxHp;

        void Update()
        {
            if (Dead || move == null) return;
            if (Dodging)
            {
                Move(dodgeDir * (dodgeDistance / dodgeTime) * Time.deltaTime);
                return;
            }

            var input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            bool wantAttack = attack.IsPressed(); // 누르고 있으면 계속 공격
            // 오토 중에도 조이스틱을 움직이면 그 순간은 직접 조작이 우선한다.
            if (Auto && input.sqrMagnitude < 0.01f) AutoInput(ref input, ref wantAttack);

            if (input.sqrMagnitude > 0.01f) facing = input.normalized;
            Move(input * speed * Time.deltaTime);

            if (wantAttack && Time.time >= nextAttack) DoAttack();

            if (dodge.WasPressedThisFrame() && Time.time >= nextDodge)
            {
                dodgeDir = input.sqrMagnitude > 0.01f ? input.normalized : facing;
                dodgeUntil = Time.time + dodgeTime;
                nextDodge = dodgeUntil + dodgeCooldown;
            }
        }

        // 오토: 가장 가까운 적에게 다가가 사거리 안이면 그쪽을 보고 공격한다. 회피는 쓰지 않는다.
        void AutoInput(ref Vector2 input, ref bool wantAttack)
        {
            Enemy nearest = null;
            float best = float.MaxValue;
            foreach (var e in Enemy.Alive)
            {
                float dist = ((Vector2)(e.transform.position - transform.position)).sqrMagnitude;
                if (dist < best) { best = dist; nearest = e; }
            }
            if (!nearest) return;

            var d = (Vector2)(nearest.transform.position - transform.position);
            if (d.magnitude <= attackRange * 0.8f)
            {
                if (d != Vector2.zero) facing = d.normalized;
                wantAttack = true;
                return;
            }
            input = d.normalized;
        }

        void DoAttack()
        {
            nextAttack = Time.time + attackCooldown;
            slashUntil = Time.time + 0.1f;

            float minDot = Mathf.Cos(attackArc * 0.5f * Mathf.Deg2Rad);
            var origin = (Vector2)transform.position;
            foreach (var enemy in Enemy.Alive.ToArray())
            {
                var d = (Vector2)enemy.transform.position - origin;
                float dist = d.magnitude;
                // 몸이 겹칠 만큼 가까우면 방향과 상관없이 맞는다.
                bool inArc = dist < 0.4f || Vector2.Dot(d / dist, facing) >= minDot;
                if (dist <= attackRange && inArc) enemy.TakeHit(attackPower, dist > 0 ? d : facing);
            }
        }

        public override void TakeHit(float damage, Vector2 dir)
        {
            if (!Dodging) base.TakeHit(damage, dir); // 회피 중 무적
        }

        protected override void OnDeath() => Died?.Invoke();

        protected override Color CurrentColor
        {
            get
            {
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
            slash.transform.localScale = new Vector3(0.8f, attackRange, 1);
            slash.sortingOrder = body.sortingOrder + 1;
        }
    }
}
