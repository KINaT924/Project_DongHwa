using UnityEngine;

namespace DongHwa.Zone
{
    // 플레이어(Player)와 몬스터(Enemy)의 공통 부모: 체력, 피격 깜빡임, 넉백, 3/4 탑다운 깊이 정렬.
    // 오브젝트 구조: 루트 위치 = 발밑, 자식 Body = 외형(스프라이트·크기·색).
    public abstract class Unit : MonoBehaviour
    {
        [SerializeField] protected SpriteRenderer body;

        public float MaxHp { get; protected set; }
        public float Hp { get; protected set; }
        public bool Dead => Hp <= 0;

        [SerializeField] SpriteRenderer foot;

        public void SetShadow(Sprite sprite, float width)
        {
            if (foot) return;
            foot = new GameObject("Foot shadow").AddComponent<SpriteRenderer>();
            foot.transform.SetParent(transform,false);
            foot.sprite = sprite;
            foot.transform.localScale = new Vector3(width / sprite.bounds.size.x, width * .3f / sprite.bounds.size.y, 1);
            foot.sortingOrder = -8000;
        }

        protected Color baseColor; // 평소 몸 색(Awake 때 Body 색을 기억)
        float flashUntil;          // 이 시각까지 하얗게 깜빡인다
        Vector2 knockback;         // 지금 밀려나는 속도(초당 월드 단위)

        protected virtual void Awake() => baseColor = body.color;

        // 맞았을 때 부른다. 체력을 damage만큼 깎고(0 아래로는 안 내려감), 0.08초 하얗게 깜빡이고,
        // dir 방향(공격자 → 피격자)으로 초속 5만큼 밀려나기 시작한다. 체력이 0이 되면 OnDeath를 부른다.
        // 이미 죽었으면 아무것도 하지 않는다.
        public virtual void TakeHit(float damage, Vector2 dir)
        {
            if (Dead) return;
            float previous=Hp;
            Hp = Mathf.Max(0, Hp - damage);
            if (previous>Hp) Field?.Hit(this,previous-Hp,dir);
            flashUntil = Time.time + (Field?.Flashes==false ? 0 : .08f);
            knockback = dir.normalized * 5f;
            if (Dead) OnDeath();
        }

        // 죽었을 때 할 일(플레이어: 판 종료 알림, 몬스터: 제거). 자식 클래스가 정한다.
        protected abstract void OnDeath();

        // 깜빡임이 없을 때의 몸 색. 몬스터의 공격 예고처럼 상태에 따라 색을 바꾸려면 자식에서 덮어쓴다.
        protected virtual Color CurrentColor => baseColor;

        // delta만큼 움직이되 방 경계(ZoneRun.Room) 밖으로는 나가지 않게 자른다.
        public bool InForest { get; set; }
        public void StopKnockback() => knockback = Vector2.zero;
        protected void Push(Vector2 velocity) => knockback=velocity;

        public Rect? WalkBounds { get; set; }
        public CampField Field { get; set; }

        public void Move(Vector2 delta) =>
            transform.position = Field!=null ? Field.Slide(transform.position,delta) : InForest ? ForestMap.Move(transform.position, delta) : ZoneRun.ClampToRoom((Vector2)transform.position + delta, WalkBounds);

        // 매 프레임 마지막에: 넉백 이동 → 몸 색 → 그리기 순서.
        protected virtual void LateUpdate()
        {
            if (knockback != Vector2.zero)
            {
                // 넉백 속도만큼 움직이고, 속도는 초당 30씩 줄어 0에서 멈춘다(초속 5 → 약 0.17초 만에 멈춤).
                Move(knockback * Time.deltaTime);
                knockback = Vector2.MoveTowards(knockback, Vector2.zero, 30f * Time.deltaTime);
            }
            if (foot) foot.enabled = !Dead;
            body.color = Time.time < flashUntil ? Color.white : CurrentColor;
            // 탑다운 깊이: 화면 아래(앞)에 있을수록 위에 그린다. 그리기 순서 = -(발밑 y × 100), 0.01 단위까지 구분.
            body.sortingOrder = -Mathf.RoundToInt(transform.position.y * 100);
        }
    }
}
