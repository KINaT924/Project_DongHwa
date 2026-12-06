using UnityEngine;

namespace DongHwa.MainField
{
    // 플레이어와 몬스터 공통: 체력, 피격 깜빡임, 넉백, 벨트스크롤 깊이 정렬.
    public abstract class Unit : MonoBehaviour
    {
        public float MaxHp { get; protected set; }
        public float Hp { get; protected set; }
        public bool Dead => Hp <= 0;

        protected SpriteRenderer body;
        protected Color baseColor;
        float flashUntil;
        float knockback;

        protected void InitBody(Color color, Vector2 size)
        {
            body = gameObject.AddComponent<SpriteRenderer>();
            body.sprite = MainFieldGame.Square;
            body.color = baseColor = color;
            transform.localScale = size;
        }

        public virtual void TakeHit(float damage, float dirX)
        {
            if (Dead) return;
            Hp = Mathf.Max(0, Hp - damage);
            flashUntil = Time.time + 0.08f;
            knockback = dirX * 5f;
            if (Dead) OnDeath();
        }

        protected abstract void OnDeath();

        // 피격 깜빡임 외 상태 색(예: 몬스터 공격 예고)은 여기서 바꾼다.
        protected virtual Color CurrentColor => baseColor;

        public void Move(Vector2 delta) =>
            transform.position = MainFieldGame.ClampToField((Vector2)transform.position + delta);

        protected virtual void LateUpdate()
        {
            if (knockback != 0)
            {
                Move(new Vector2(knockback * Time.deltaTime, 0));
                knockback = Mathf.MoveTowards(knockback, 0, 30f * Time.deltaTime);
            }
            body.color = Time.time < flashUntil ? Color.white : CurrentColor;
            // 화면 아래(앞)에 있을수록 위에 그린다.
            body.sortingOrder = -Mathf.RoundToInt(transform.position.y * 100);
        }
    }
}
