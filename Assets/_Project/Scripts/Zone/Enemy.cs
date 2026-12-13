using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Zone
{
    // 몬스터·보스 공통 행동(Prefabs/Enemy, Prefabs/Boss).
    // 행동 순서: 플레이어에게 다가감 → 사거리 안이면 공격 예고(windupColor로 바뀜, windup초) → 공격 판정 → 쿨타임.
    // 체력·공격력은 ZoneRun이 방 번호에 맞춰 ZoneRules 공식으로 정해 Init에 넘기고,
    // 속도·사거리·예고 시간 같은 움직임 수치는 프리팹 인스펙터에서 조정한다.
    public class Enemy : Unit
    {
        // 지금 살아 있는 몬스터 전체 목록. 플레이어 공격·스킬 판정과 ZoneRun의 방 클리어 판정이 이 목록을 본다.
        public static readonly List<Enemy> Alive = new();

        [SerializeField] float speed = 1.6f;    // 초당 이동 거리
        [SerializeField] float range = 1.0f;    // 이 거리 안이면 공격을 시작한다
        [SerializeField] float windup = 0.5f;   // 공격 예고 시간(초). 이 동안 피할 수 있다
        [SerializeField] float cooldown = 1.2f; // 공격이 끝난 뒤 다음 공격까지(초)
        [SerializeField] Color windupColor = new(1f, 0.85f, 0.2f);

        // 죽을 때 알린다(ZoneRun이 듣고 방 클리어를 확인한다).
        public event Action<Enemy> Killed;

        Player target;
        float damage;
        float nextAttack;  // 이 시각 이후에 다음 공격 예고를 시작할 수 있다
        float hitAt = -1;  // 공격 판정이 일어날 시각. -1이면 예고 중이 아님
        float stunUntil;   // 이 시각까지 기절

        bool Stunned => Time.time < stunUntil;
        public bool WindingUp => hitAt >= 0; // 공격 예고 중인지

        // seconds초 동안 기절시킨다: 이동·공격을 멈추고 진행 중인 공격 예고도 취소한다.
        // 이미 기절 중이면 더 늦게 끝나는 쪽으로 늘린다(짧은 기절이 긴 기절을 줄이지 않는다).
        public void Stun(float seconds)
        {
            stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
            hitAt = -1;
        }

        // 생성 직후 ZoneRun이 부른다: 쫓을 대상, 체력, 공격력을 넣고 Alive 목록에 등록한다.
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

            // 1) 예고 중: 판정 시각이 되면 공격. 그 순간 플레이어가 사거리 + 0.2 밖으로 빠져나갔으면 빗나간다.
            if (hitAt >= 0)
            {
                if (Time.time < hitAt) return;
                hitAt = -1;
                if (dist <= range + 0.2f) target.TakeHit(damage, d);
                return;
            }

            // 2) 사거리 안: 쿨타임이 끝났으면 예고 시작. 판정 = 지금 + windup, 다음 예고 가능 = 판정 + cooldown.
            if (dist <= range)
            {
                if (Time.time >= nextAttack)
                {
                    hitAt = Time.time + windup;
                    nextAttack = hitAt + cooldown;
                }
                return;
            }

            // 3) 사거리 밖: 사거리의 80% 지점까지 다가간다. 한 프레임 이동량은 speed × deltaTime을 넘지 않는다.
            Move(Vector2.ClampMagnitude(d.normalized * (dist - range * 0.8f), speed * Time.deltaTime));
        }

        // 몸 색: 기절 중이면 원래 색과 회색을 6:4로 섞은 색(회색 쪽 60%), 예고 중이면 windupColor, 평소엔 원래 색.
        protected override Color CurrentColor =>
            Stunned ? Color.Lerp(baseColor, Color.gray, 0.6f) : hitAt >= 0 ? windupColor : baseColor;

        protected override void OnDeath()
        {
            Alive.Remove(this);
            Killed?.Invoke(this);
            Destroy(gameObject);
        }

        // 방을 넘어갈 때 ZoneRun이 한꺼번에 지우는 경우에도 목록에서 빠지도록.
        void OnDestroy() => Alive.Remove(this);
    }
}
