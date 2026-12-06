using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.MainField
{
    // 플레이어를 쫓아가 사거리 안에 들어오면 노란색으로 예고한 뒤 공격한다.
    // 체력·공격력은 스테이지가 정하고(StageRules), 움직임은 프리팹에서 조정한다.
    public class Enemy : Unit
    {
        public static readonly List<Enemy> Alive = new();

        [SerializeField] float speed = 1.6f;
        [SerializeField] float range = 1.0f;
        [SerializeField] float depth = 0.4f;
        [SerializeField] float windup = 0.5f;
        [SerializeField] float cooldown = 1.2f;
        [SerializeField] Color windupColor = new(1f, 0.85f, 0.2f);

        public event Action<Enemy> Killed;

        Player target;
        float damage, nextAttack, hitAt = -1;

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
            var d = (Vector2)(target.transform.position - transform.position);
            bool inRange = Mathf.Abs(d.x) <= range && Mathf.Abs(d.y) <= depth;

            if (hitAt >= 0)
            {
                if (Time.time < hitAt) return;
                hitAt = -1;
                // 예고 중 플레이어가 빠져나갔으면 빗나간다.
                if (Mathf.Abs(d.x) <= range + 0.2f && Mathf.Abs(d.y) <= depth) target.TakeHit(damage, Mathf.Sign(d.x));
                return;
            }

            if (inRange)
            {
                if (Time.time >= nextAttack)
                {
                    hitAt = Time.time + windup;
                    nextAttack = hitAt + cooldown;
                }
                return;
            }

            // 플레이어 옆(사거리 약간 안쪽)으로 다가간다.
            var goal = new Vector2(d.x - Mathf.Sign(d.x) * range * 0.8f, d.y);
            Move(Vector2.ClampMagnitude(goal, speed * Time.deltaTime));
        }

        protected override Color CurrentColor => hitAt >= 0 ? windupColor : baseColor;

        protected override void OnDeath()
        {
            Alive.Remove(this);
            Killed?.Invoke(this);
            Destroy(gameObject);
        }

        void OnDestroy() => Alive.Remove(this);
    }
}
