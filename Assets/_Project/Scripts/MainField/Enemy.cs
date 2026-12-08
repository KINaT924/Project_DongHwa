using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.MainField
{
    // 플레이어를 쫓아가 사거리 안에 들어오면 예고색으로 바뀐 뒤 공격한다.
    // 체력·공격력은 스테이지가 정하고(StageRules), 움직임은 프리팹에서 조정한다.
    public class Enemy : Unit
    {
        public static readonly List<Enemy> Alive = new();

        [SerializeField] float speed = 1.6f;
        [SerializeField] float range = 1.0f;
        [SerializeField] float windup = 0.5f;
        [SerializeField] float cooldown = 1.2f;
        [SerializeField] Color windupColor = new(1f, 0.85f, 0.2f);

        public event Action<Enemy> Killed;

        Player target;
        float damage, nextAttack, hitAt = -1, stunUntil;

        bool Stunned => Time.time < stunUntil;
        public bool WindingUp => hitAt >= 0; // 공격 예고 중 (오토 회피가 본다)

        // 기절: 이동·공격을 멈추고 진행 중인 공격 예고도 취소한다.
        public void Stun(float seconds)
        {
            stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
            hitAt = -1;
        }

        public void Init(Player target, float hp, float damage)
        {
            this.target = target;
            this.damage = damage;
            MaxHp = Hp = hp;
            Alive.Add(this);
        }

        void Update()
        {
            if (!target || target.Dead) { hitAt = -1; return; }
            if (Stunned) return;
            var d = (Vector2)(target.transform.position - transform.position);
            float dist = d.magnitude;

            if (hitAt >= 0)
            {
                if (Time.time < hitAt) return;
                hitAt = -1;
                // 예고 중 플레이어가 빠져나갔으면 빗나간다.
                if (dist <= range + 0.2f) target.TakeHit(damage, d);
                return;
            }

            if (dist <= range)
            {
                if (Time.time >= nextAttack)
                {
                    hitAt = Time.time + windup;
                    nextAttack = hitAt + cooldown;
                }
                return;
            }

            // 사거리 약간 안쪽까지 다가간다.
            Move(Vector2.ClampMagnitude(d.normalized * (dist - range * 0.8f), speed * Time.deltaTime));
        }

        protected override Color CurrentColor =>
            Stunned ? Color.Lerp(baseColor, Color.gray, 0.6f) : hitAt >= 0 ? windupColor : baseColor;

        protected override void OnDeath()
        {
            Alive.Remove(this);
            Killed?.Invoke(this);
            Destroy(gameObject);
        }

        void OnDestroy() => Alive.Remove(this);
    }
}
