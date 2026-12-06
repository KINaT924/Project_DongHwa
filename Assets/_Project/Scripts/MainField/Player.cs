using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.MainField
{
    public class Player : Unit
    {
        const float Speed = 4f, DepthSpeed = 2.5f;
        const float AttackRange = 1.5f, AttackDepth = 0.5f, AttackCooldown = 0.3f;
        const float DodgeDistance = 3f, DodgeTime = 0.2f, DodgeCooldown = 0.6f;

        public float AttackPower = 10f;
        public event Action Died;

        InputAction move, attack, dodge;
        float facing = 1, nextAttack, nextDodge, dodgeUntil;
        Vector2 dodgeDir;
        SpriteRenderer slash;
        float slashUntil;

        bool Dodging => Time.time < dodgeUntil;

        public void Init(InputAction move, InputAction attack, InputAction dodge)
        {
            this.move = move; this.attack = attack; this.dodge = dodge;
            MaxHp = Hp = 100;
            InitBody(new Color(0.3f, 0.55f, 1f), new Vector2(1f, 1.5f));

            // shortcut: 공격 판정 표시용 사각형, 공격 애니메이션이 생기면 제거.
            slash = new GameObject("Slash").AddComponent<SpriteRenderer>();
            slash.sprite = MainFieldGame.Square;
            slash.color = new Color(1, 1, 1, 0.5f);
            slash.enabled = false;
        }

        public void Revive() => Hp = MaxHp;

        void Update()
        {
            if (Dead) return;
            if (Dodging)
            {
                Move(dodgeDir * (DodgeDistance / DodgeTime) * Time.deltaTime);
                return;
            }

            var input = move.ReadValue<Vector2>();
            if (Mathf.Abs(input.x) > 0.1f) facing = Mathf.Sign(input.x);
            Move(new Vector2(input.x * Speed, input.y * DepthSpeed) * Time.deltaTime);

            // 공격 버튼을 누르고 있으면 계속 공격한다.
            if (attack.IsPressed() && Time.time >= nextAttack) DoAttack();

            if (dodge.WasPressedThisFrame() && Time.time >= nextDodge)
            {
                dodgeDir = input.sqrMagnitude > 0.01f ? input.normalized : new Vector2(facing, 0);
                dodgeUntil = Time.time + DodgeTime;
                nextDodge = dodgeUntil + DodgeCooldown;
            }
        }

        void DoAttack()
        {
            nextAttack = Time.time + AttackCooldown;
            slashUntil = Time.time + 0.1f;

            var origin = (Vector2)transform.position;
            foreach (var enemy in Enemy.Alive.ToArray())
            {
                var d = (Vector2)enemy.transform.position - origin;
                bool inFront = d.x * facing > -0.3f && Mathf.Abs(d.x) <= AttackRange;
                if (inFront && Mathf.Abs(d.y) <= AttackDepth) enemy.TakeHit(AttackPower, facing);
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
            slash.enabled = Time.time < slashUntil;
            slash.transform.position = transform.position + new Vector3(facing * AttackRange / 2, 0.5f);
            slash.transform.localScale = new Vector3(AttackRange, 0.8f, 1);
            slash.sortingOrder = body.sortingOrder + 1;
        }

        void OnDestroy()
        {
            if (slash) Destroy(slash.gameObject);
        }
    }
}
