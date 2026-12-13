using UnityEngine;

namespace DongHwa.Zone
{
    // SkillData를 실제로 발동한다: 판정 모양 안의 몬스터에게 피해·기절을 주고, 판정 범위에 이펙트를 그린다.
    // Player가 스킬 버튼을 누르면 부른다.
    public static class SkillCaster
    {
        const int GroundDecalOrder = -9000; // 바닥(-10000) 바로 위, 캐릭터 아래에 깔리는 원형 이펙트 순서

        // 스킬 s를 발동한다.
        // origin: 시전자 발밑 위치, facing: 바라보는 방향(길이 1), power: 플레이어 기본 공격력.
        // 피해 = power × s.damageMultiplier.
        public static void Cast(SkillData s, Vector2 origin, Vector2 facing, float power)
        {
            float damage = power * s.damageMultiplier;
            switch (s.shape)
            {
                case SkillData.Shape.Cone:
                    // 부채꼴 판정: 거리 ≤ range 이고, 몬스터 방향과 facing 사이 각도 ≤ arc / 2.
                    // 각도 비교는 내적으로 한다: cos(사잇각) = dot(몬스터 방향, facing) ≥ cos(arc / 2).
                    // 몸에 거의 붙은 몬스터(0.4 이내)는 방향과 상관없이 맞는다.
                    float minDot = Mathf.Cos(s.arc * 0.5f * Mathf.Deg2Rad);
                    foreach (var e in Enemy.Alive.ToArray())
                    {
                        var d = (Vector2)e.transform.position - origin;
                        float dist = d.magnitude;
                        if (dist <= s.range && (dist < 0.4f || Vector2.Dot(d / dist, facing) >= minDot))
                            Hit(e, damage, dist > 0 ? d : facing, s.stun);
                    }
                    // 이펙트 크기: 길이 = range, 폭 = 부채꼴 끝의 현 길이 2 × range × sin(arc / 2).
                    // 180도 이상이면 반원보다 넓으므로 폭을 지름(2 × range)으로 둔다.
                    float width = s.arc >= 180 ? 2 * s.range : 2 * s.range * Mathf.Sin(s.arc * 0.5f * Mathf.Deg2Rad);
                    var cone = Effect(s, origin, Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, facing)));
                    cone.transform.localScale = new Vector3(width, s.range, 1) * UnitScale(s.effectSprite);
                    cone.sortingOrder = -Mathf.RoundToInt(origin.y * 100) + 1; // 시전자 바로 위
                    break;

                case SkillData.Shape.Circle:
                    // 원 판정: 중심 = origin + facing × range, 중심에서 거리 ≤ radius 인 몬스터.
                    var center = origin + facing * s.range;
                    foreach (var e in Enemy.Alive.ToArray())
                    {
                        var d = (Vector2)e.transform.position - center;
                        if (d.magnitude <= s.radius) Hit(e, damage, d == Vector2.zero ? facing : d, s.stun);
                    }
                    var circle = Effect(s, center, Quaternion.identity);
                    circle.transform.localScale = Vector3.one * (2 * s.radius * UnitScale(s.effectSprite)); // 지름 = 2 × radius
                    circle.sortingOrder = GroundDecalOrder;
                    break;

                case SkillData.Shape.Projectile:
                    // 투사체: 이펙트 오브젝트 자체가 날아간다. 판정은 Projectile이 매 프레임 한다.
                    var sr = Effect(s, origin, Quaternion.identity);
                    sr.transform.localScale = Vector3.one * (2 * s.radius * UnitScale(s.effectSprite));
                    Object.Destroy(sr.GetComponent<SkillEffect>()); // 0.25초 뒤 사라지는 효과를 떼어 내, 맞히거나 사거리 끝까지 유지
                    sr.gameObject.AddComponent<Projectile>().Init(s, facing, damage);
                    break;
            }
        }

        // 몬스터 e에게 피해를 주고(dir 방향으로 넉백), 살아남았으면 stun초 기절시킨다.
        public static void Hit(Enemy e, float damage, Vector2 dir, float stun)
        {
            e.TakeHit(damage, dir);
            if (stun > 0 && !e.Dead) e.Stun(stun);
        }

        // 이펙트 스프라이트의 가로 한 변을 월드 1단위로 맞추는 배율 = 1 / 스프라이트 가로 길이.
        // 이 배율에 원하는 크기를 곱하면 스프라이트 해상도와 상관없이 그 크기로 그려진다.
        static float UnitScale(Sprite sprite) => sprite ? 1f / sprite.bounds.size.x : 1f;

        // 이펙트 오브젝트를 pos 위치, rot 회전으로 만든다. 기본으로 0.25초 동안 흐려지며 사라진다(SkillEffect).
        static SpriteRenderer Effect(SkillData s, Vector2 pos, Quaternion rot)
        {
            var go = new GameObject(s.displayName);
            go.transform.SetPositionAndRotation(pos, rot);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s.effectSprite;
            sr.color = s.effectColor;
            go.AddComponent<SkillEffect>();
            return sr;
        }
    }

    // 임시 이펙트 수명: 0.25초 동안 투명도가 처음 값에서 0까지 직선으로 줄어든 뒤 오브젝트를 지운다.
    // 투명도 = 처음 투명도 × (1 - 지난 시간 / 0.25).
    public class SkillEffect : MonoBehaviour
    {
        const float Life = 0.25f;
        SpriteRenderer sr;
        float start, alpha;

        void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            alpha = sr.color.a;
            start = Time.time;
        }

        void Update()
        {
            float t = (Time.time - start) / Life;
            if (t >= 1) { Destroy(gameObject); return; }
            var c = sr.color; c.a = alpha * (1 - t); sr.color = c;
        }
    }

    // 투사체 스킬: dir 방향으로 초당 projectileSpeed만큼 곧게 날아간다.
    // 매 프레임 살아 있는 몬스터 중 (radius + 0.4) 거리 안에 들어온 첫 몬스터를 맞히고 사라진다.
    // 아무도 못 맞히고 range만큼 날아가면 그냥 사라진다.
    public class Projectile : MonoBehaviour
    {
        SkillData skill;
        Vector2 dir;
        float damage, travelled; // travelled: 지금까지 날아간 거리

        public void Init(SkillData skill, Vector2 dir, float damage)
        {
            this.skill = skill; this.dir = dir; this.damage = damage;
        }

        void Update()
        {
            float step = skill.projectileSpeed * Time.deltaTime;
            transform.position += (Vector3)(dir * step);
            travelled += step;
            GetComponent<SpriteRenderer>().sortingOrder = -Mathf.RoundToInt(transform.position.y * 100) + 1; // 탑다운 깊이(Unit과 같은 공식)

            foreach (var e in Enemy.Alive)
            {
                // 0.4 = 몬스터 몸 반지름 대략값
                if (((Vector2)(e.transform.position - transform.position)).magnitude > skill.radius + 0.4f) continue;
                SkillCaster.Hit(e, damage, dir, skill.stun);
                Destroy(gameObject);
                return;
            }
            if (travelled >= skill.range) Destroy(gameObject);
        }
    }
}
