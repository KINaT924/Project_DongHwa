using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.MainField
{
    public class Player : Unit
    {
        [Header("Stats")]
        [SerializeField] float maxHp = 100f;
        [SerializeField] float attackPower = 10f;

        [Header("Move")]
        [SerializeField] float speed = 4f;
        [SerializeField] float depthSpeed = 2.5f;

        [Header("Attack")]
        [SerializeField] float attackRange = 1.5f;
        [SerializeField] float attackDepth = 0.5f;
        [SerializeField] float attackCooldown = 0.3f;
        [Tooltip("shortcut: 공격 판정 표시용 사각형, 공격 애니메이션이 생기면 제거")]
        [SerializeField] SpriteRenderer slash;

        [Header("Dodge")]
        [SerializeField] float dodgeDistance = 3f;
        [SerializeField] float dodgeTime = 0.2f;
        [SerializeField] float dodgeCooldown = 0.6f;

        public event Action Died;

        InputAction move, attack, dodge;
        float facing = 1, nextAttack, nextDodge, dodgeUntil, slashUntil;
        Vector2 dodgeDir;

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

            var input = move.ReadValue<Vector2>();
            if (Mathf.Abs(input.x) > 0.1f) facing = Mathf.Sign(input.x);
            Move(new Vector2(input.x * speed, input.y * depthSpeed) * Time.deltaTime);

            // 공격 버튼을 누르고 있으면 계속 공격한다.
            if (attack.IsPressed() && Time.time >= nextAttack) DoAttack();

            if (dodge.WasPressedThisFrame() && Time.time >= nextDodge)
            {
                dodgeDir = input.sqrMagnitude > 0.01f ? input.normalized : new Vector2(facing, 0);
                dodgeUntil = Time.time + dodgeTime;
                nextDodge = dodgeUntil + dodgeCooldown;
            }
        }

        void DoAttack()
        {
            nextAttack = Time.time + attackCooldown;
            slashUntil = Time.time + 0.1f;

            var origin = (Vector2)transform.position;
            foreach (var enemy in Enemy.Alive.ToArray())
            {
                var d = (Vector2)enemy.transform.position - origin;
                bool inFront = d.x * facing > -0.3f && Mathf.Abs(d.x) <= attackRange;
                if (inFront && Mathf.Abs(d.y) <= attackDepth) enemy.TakeHit(attackPower, facing);
            }
        }

        public override void TakeHit(float damage, float dirX)
        {
            if (!Dodging) base.TakeHit(damage, dirX); // 회피 중 무적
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
            slash.enabled = Time.time < slashUntil;
            slash.transform.localPosition = new Vector3(facing * attackRange / 2, 0.5f);
            slash.transform.localScale = new Vector3(attackRange, 0.8f, 1);
            slash.sortingOrder = body.sortingOrder + 1;
        }
    }
}
