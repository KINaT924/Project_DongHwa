using UnityEngine;

namespace DongHwa.MainField
{
    // SkillData를 실제 판정과 임시 이펙트로 실행한다. origin은 시전자의 발밑 위치.
    public static class SkillCaster
    {
        const int GroundDecalOrder = -9000; // 바닥(-10000) 바로 위, 캐릭터 아래

        public static void Cast(SkillData s, Vector2 origin, Vector2 facing, float power)
        {
            float damage = power * s.damageMultiplier;
            switch (s.shape)
            {
                case SkillData.Shape.Cone:
                    float minDot = Mathf.Cos(s.arc * 0.5f * Mathf.Deg2Rad);
                    foreach (var e in Enemy.Alive.ToArray())
                    {
                        var d = (Vector2)e.transform.position - origin;
                        float dist = d.magnitude;
                        if (dist <= s.range && (dist < 0.4f || Vector2.Dot(d / dist, facing) >= minDot))
                            Hit(e, damage, dist > 0 ? d : facing, s.stun);
                    }
                    float width = s.arc >= 180 ? 2 * s.range : 2 * s.range * Mathf.Sin(s.arc * 0.5f * Mathf.Deg2Rad);
                    var cone = Effect(s, origin, Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, facing)));
                    cone.transform.localScale = new Vector3(width, s.range, 1) * UnitScale(s.effectSprite);
                    cone.sortingOrder = -Mathf.RoundToInt(origin.y * 100) + 1;
                    break;

                case SkillData.Shape.Circle:
                    var center = origin + facing * s.range;
                    foreach (var e in Enemy.Alive.ToArray())
                    {
                        var d = (Vector2)e.transform.position - center;
                        if (d.magnitude <= s.radius) Hit(e, damage, d == Vector2.zero ? facing : d, s.stun);
                    }
                    var circle = Effect(s, center, Quaternion.identity);
                    circle.transform.localScale = Vector3.one * (2 * s.radius * UnitScale(s.effectSprite));
                    circle.sortingOrder = GroundDecalOrder;
                    break;

                case SkillData.Shape.Projectile:
                    var sr = Effect(s, origin, Quaternion.identity);
                    sr.transform.localScale = Vector3.one * (2 * s.radius * UnitScale(s.effectSprite));
                    Object.Destroy(sr.GetComponent<SkillEffect>()); // 투사체는 사라질 때까지 유지
                    sr.gameObject.AddComponent<Projectile>().Init(s, facing, damage);
                    break;
            }
        }

        public static void Hit(Enemy e, float damage, Vector2 dir, float stun)
        {
            e.TakeHit(damage, dir);
            if (stun > 0 && !e.Dead) e.Stun(stun);
        }

        // 스프라이트 한 변을 1유닛으로 맞추는 배율
        static float UnitScale(Sprite sprite) => sprite ? 1f / sprite.bounds.size.x : 1f;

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

    // 임시 이펙트: 잠깐 보였다가 흐려지며 사라진다.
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

    // 직선으로 날아가다 처음 닿은 적을 맞히거나 최대 거리에서 사라진다.
    public class Projectile : MonoBehaviour
    {
        SkillData skill;
        Vector2 dir;
        float damage, travelled;

        public void Init(SkillData skill, Vector2 dir, float damage)
        {
            this.skill = skill; this.dir = dir; this.damage = damage;
        }

        void Update()
        {
            float step = skill.projectileSpeed * Time.deltaTime;
            transform.position += (Vector3)(dir * step);
            travelled += step;
            GetComponent<SpriteRenderer>().sortingOrder = -Mathf.RoundToInt(transform.position.y * 100) + 1;

            foreach (var e in Enemy.Alive)
            {
                if (((Vector2)(e.transform.position - transform.position)).magnitude > skill.radius + 0.4f) continue;
                SkillCaster.Hit(e, damage, dir, skill.stun);
                Destroy(gameObject);
                return;
            }
            if (travelled >= skill.range) Destroy(gameObject);
        }
    }
}
