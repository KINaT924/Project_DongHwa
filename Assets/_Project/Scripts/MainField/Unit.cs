using UnityEngine;

namespace DongHwa.MainField
{
    // 플레이어와 몬스터 공통: 체력, 피격 깜빡임, 넉백, 3/4 탑다운 깊이 정렬.
    // 루트는 발밑 위치, 자식 Body가 외형(스프라이트, 크기, 색)을 맡는다.
    public abstract class Unit : MonoBehaviour
    {
        [SerializeField] protected SpriteRenderer body;

        public float MaxHp { get; protected set; }
        public float Hp { get; protected set; }
        public bool Dead => Hp <= 0;

        protected Color baseColor;
        float flashUntil;
        Vector2 knockback;

        protected virtual void Awake() => baseColor = body.color;

        // dir: 맞은 방향(공격자 → 피격자), 넉백 방향으로 쓴다.
        public virtual void TakeHit(float damage, Vector2 dir)
        {
            if (Dead) return;
            Hp = Mathf.Max(0, Hp - damage);
            flashUntil = Time.time + 0.08f;
            knockback = dir.normalized * 5f;
            if (Dead) OnDeath();
        }

        protected abstract void OnDeath();

        // 피격 깜빡임 외 상태 색(예: 몬스터 공격 예고)은 여기서 바꾼다.
        protected virtual Color CurrentColor => baseColor;

        public void Move(Vector2 delta) =>
            transform.position = MainFieldGame.ClampToField((Vector2)transform.position + delta);

        protected virtual void LateUpdate()
        {
            if (knockback != Vector2.zero)
            {
                Move(knockback * Time.deltaTime);
                knockback = Vector2.MoveTowards(knockback, Vector2.zero, 30f * Time.deltaTime);
            }
            body.color = Time.time < flashUntil ? Color.white : CurrentColor;
            // 화면 아래(앞)에 있을수록 위에 그린다.
            body.sortingOrder = -Mathf.RoundToInt(transform.position.y * 100);
        }
    }
}
