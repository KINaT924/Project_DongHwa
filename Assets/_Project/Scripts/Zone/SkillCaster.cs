using UnityEngine;

namespace DongHwa.Zone
{
    // SkillData를 실제로 발동한다: 판정 모양 안의 몬스터에게 피해·기절을 주고, 판정 범위에 이펙트를 그린다.
    // Player가 스킬 버튼을 누르면 부른다.
    public sealed class SkillCaster
    {
        const int GroundDecalOrder = -9000; // 바닥(-10000) 바로 위, 캐릭터 아래에 깔리는 원형 이펙트 순서

        // 스킬 s를 발동한다.
        // origin: 시전자 발밑 위치, facing: 바라보는 방향(길이 1), power: 플레이어 기본 공격력.
        // 피해 = power × s.damageMultiplier.
        public void Cast(SkillData s, Vector2 origin, Vector2 facing, float power, bool forest, int tier = 1)
        {
            float damage = power * (s.shape == SkillData.Shape.Greatsword ? s.MultiplierAt(tier) : s.damageMultiplier);
            switch (s.shape)
            {
                case SkillData.Shape.Greatsword:
                    StrikeLane(s, origin, facing, power, forest, tier);
                    break;

                case SkillData.Shape.Cone:
                    // 부채꼴 판정: 거리 ≤ range 이고, 몬스터 방향과 facing 사이 각도 ≤ arc / 2.
                    // 각도 비교는 내적으로 한다: cos(사잇각) = dot(몬스터 방향, facing) ≥ cos(arc / 2).
                    // 몸에 거의 붙은 몬스터(0.4 이내)는 방향과 상관없이 맞는다.
                    float minDot = Mathf.Cos(s.arc * 0.5f * Mathf.Deg2Rad);
                    for (int i=Enemy.Alive.Count-1;i>=0;i--)
                    {
                        var e=Enemy.Alive[i];
                        if (forest && !ForestRoutes.Clear(origin,e.transform.position)) continue;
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
                    for (int i=Enemy.Alive.Count-1;i>=0;i--)
                    {
                        var e=Enemy.Alive[i];
                        if (forest && !ForestRoutes.Clear(origin,e.transform.position)) continue;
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
                    sr.GetComponent<SkillEffect>().Launch(facing,damage,forest);
                    break;
            }
        }

        // The telegraph, impact art and the physical area share the same tier dimensions.
        internal static (float length,float halfWidth) ChargeSize(SkillData skill,int tier,CampField field)
        {
            if(field?.Woods!=true) return (skill.RangeAt(tier),skill.RadiusAt(tier));
            return (skill.RangeAt(tier)+.4f+.2f*tier,skill.RadiusAt(tier)+.25f+.10f*tier);
        }

        // The camp shows which feet are inside the visible strip at this moment.
        public static bool InStrikeLane(Vector2 origin, Vector2 facing, float length, float halfWidth,
            Vector2 point, CampField field)
        {
            Vector2 offset = point - origin;
            float along = Vector2.Dot(offset, facing);
            return along >= 0 && along <= length && Mathf.Abs(Vector2.Dot(offset, Vector2.Perpendicular(facing))) <= halfWidth &&
                   (field == null || field.Clear(origin, point));
        }

        public int StrikeLane(SkillData s, Vector2 origin, Vector2 facing, float power, bool forest,
            int tier, bool thorn = false, CampField field = null) =>
            Strike(new ChargePattern(s,origin,facing,tier,field),s,power,forest,thorn,field);

        internal int Strike(ChargePattern cut,SkillData s,float power,bool forest,bool thorn,CampField field,
            System.Collections.Generic.HashSet<Enemy> alreadyHit=null,bool breakProps=true)
        {
            int count = 0;
            int tier=cut.Tier;
            bool InRange(Vector2 point) => cut.Contains(point,field) &&
                (!forest || ForestRoutes.Clear(cut.Origin,point));

            float damage = power * cut.Damage;
            if (thorn && tier == 2)
            {
                // Check before the first contact removes a target from Enemy.Alive.
                int caught = 0;
                foreach (var target in Enemy.Alive)
                    if (InRange(target.transform.position) && ++caught == 2)
                    {
                        damage += 8;
                        break;
                    }
            }
            for (int i = Enemy.Alive.Count - 1; i >= 0; --i)
            {
                var enemy = Enemy.Alive[i];
                Vector2 point = enemy.transform.position;
                if (!InRange(point) || alreadyHit!=null && !alreadyHit.Add(enemy)) continue;
                var facing=cut.Push(point);
                if (field?.Woods==true) feedback?.WoodsContact(point,facing,facing,0,3,count);
                else feedback?.SlamImpact(point, facing, tier);
                if(count==0 && Source) Source.RecordContact(point);
                float signature=Source ? Source.BladeContact(enemy,facing,true,tier>=2?3:2) : 1;
                Hit(enemy, damage*(Source?Source.TargetFactor(enemy):1)*signature, facing, s.stun);
                enemy.Recoil(facing, 5f + tier * 2, .16f + .06f * tier);
                if (field != null && !enemy.King) enemy.CampImpact(facing, 3, Player.CampSlamPause(tier,field));
                count++;
            }
            if (breakProps && field!=null)
            {
                bool ring=cut.Kind==RSkillKind.Ring;
                field.Strike(cut.Origin,cut.First,cut.Length,ring ? 360 : cut.HalfWidth*2,!ring,
                    power*cut.Damage,3,byPlayer:true,secondary:cut.Second);
            }
            return count;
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

        readonly UnityEngine.Pool.ObjectPool<SkillEffect> pool;
        readonly Transform root;

        readonly CombatFx feedback;

        internal Player Source;
        public SkillCaster() : this(null) { }

        internal SkillCaster(CombatFx feedback)
        {
            this.feedback = feedback;
            root=new GameObject("Skill Pool").transform;
            pool=new UnityEngine.Pool.ObjectPool<SkillEffect>(Create, null,
                fx=>fx.gameObject.SetActive(false), fx=>Object.Destroy(fx.gameObject), true, 8, 32);
            var warm=new SkillEffect[8];
            for(int i=0;i<warm.Length;i++) warm[i]=pool.Get();
            foreach(var fx in warm) pool.Release(fx);
        }

        SkillEffect Create()
        {
            var go=new GameObject("Skill");
            go.transform.SetParent(root,false);
            var sr=go.AddComponent<SpriteRenderer>();
            var fx=go.AddComponent<SkillEffect>();
            fx.Bind(sr,pool);
            return fx;
        }

        SpriteRenderer Effect(SkillData s, Vector2 pos, Quaternion rot) => pool.Get().Begin(s,pos,rot);

        public void Clear()
        {
            if (!root) return;
            foreach(Transform child in root)
                if(child.gameObject.activeSelf) pool.Release(child.GetComponent<SkillEffect>());
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
        }
    }

    public sealed class SkillEffect : MonoBehaviour
    {
        UnityEngine.Pool.ObjectPool<SkillEffect> owner;
        SpriteRenderer sr;
        SkillData skill;
        Vector2 dir;
        float damage, travelled, start;

        public void Bind(SpriteRenderer renderer, UnityEngine.Pool.ObjectPool<SkillEffect> pool)
        {
            sr=renderer;
            owner=pool;
        }

        public SpriteRenderer Begin(SkillData s, Vector2 pos, Quaternion rot)
        {
            skill=s;
            start=Time.time;
            travelled=0;
            sr.sprite=s.effectSprite;
            sr.color=s.effectColor;
            transform.SetPositionAndRotation(pos,rot);
            sr.sortingOrder=-Mathf.RoundToInt(pos.y*100)+1;
            gameObject.SetActive(true);
            return sr;
        }

        bool inForest;
        public void Launch(Vector2 aim,float power,bool forest)
        {
            inForest=forest;
            dir=aim;
            damage=power;
        }

        void Update()
        {
            if (skill.shape!=SkillData.Shape.Projectile)
            {
                float u=(Time.time-start)/.25f;
                if (u>=1) { owner.Release(this); return; }
                var c=skill.effectColor;
                c.a*=1-u;
                sr.color=c;
                return;
            }
            float step=Mathf.Min(skill.range-travelled,skill.projectileSpeed*Time.deltaTime);
            Vector2 from=transform.position;
            if(inForest && ForestRoutes.Ray(from,dir,step)<step){owner.Release(this);return;}
            transform.position+=(Vector3)(dir*step);
            travelled+=step;
            sr.sortingOrder=-Mathf.RoundToInt(transform.position.y*100)+1;
            foreach(var e in Enemy.Alive)
            {
                Vector2 d=(Vector2)e.transform.position-from;
                float along=Mathf.Clamp(Vector2.Dot(d,dir),0,step);
                if((d-dir*along).magnitude>skill.radius+.4f) continue;
                SkillCaster.Hit(e,damage,dir,skill.stun);
                owner.Release(this);
                return;
            }
            if (travelled>=skill.range || skill.projectileSpeed<=0) owner.Release(this);
        }
    }
}
