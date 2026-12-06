using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.MainField
{
    // 플레이어를 쫓아가 사거리 안에 들어오면 노란색으로 예고한 뒤 공격한다.
    public class Enemy : Unit
    {
        public static readonly List<Enemy> Alive = new();

        const float Speed = 1.6f, Range = 1.0f, Depth = 0.4f;
        const float Windup = 0.5f, Cooldown = 1.2f;

        public event Action<Enemy> Killed;

        Player target;
        float damage, nextAttack, hitAt = -1;

        public void Init(Player target, float hp, float damage)
        {
            this.target = target;
            this.damage = damage;
            MaxHp = Hp = hp;
            InitBody(new Color(0.9f, 0.3f, 0.3f), new Vector2(1f, 1.2f));
            Alive.Add(this);
        }

        void Update()
        {
            if (target.Dead) { hitAt = -1; return; }
            var d = (Vector2)(target.transform.position - transform.position);
            bool inRange = Mathf.Abs(d.x) <= Range && Mathf.Abs(d.y) <= Depth;

            if (hitAt >= 0)
            {
                if (Time.time < hitAt) return;
                hitAt = -1;
                // 예고 중 플레이어가 빠져나갔으면 빗나간다.
                if (Mathf.Abs(d.x) <= Range + 0.2f && Mathf.Abs(d.y) <= Depth) target.TakeHit(damage, Mathf.Sign(d.x));
                return;
            }

            if (inRange)
            {
                if (Time.time >= nextAttack)
                {
                    hitAt = Time.time + Windup;
                    nextAttack = hitAt + Cooldown;
                }
                return;
            }

            // 플레이어 옆(사거리 약간 안쪽)으로 다가간다.
            var goal = new Vector2(d.x - Mathf.Sign(d.x) * Range * 0.8f, d.y);
            Move(Vector2.ClampMagnitude(goal, Speed * Time.deltaTime));
        }

        protected override Color CurrentColor => hitAt >= 0 ? new Color(1f, 0.85f, 0.2f) : baseColor;

        protected override void OnDeath()
        {
            Alive.Remove(this);
            Killed?.Invoke(this);
            Destroy(gameObject);
        }

        void OnDestroy() => Alive.Remove(this);
    }
}
