using UnityEngine;

namespace DongHwa.Zone
{
    // 스킬 하나의 데이터 에셋(Data/Skills/*.asset). 실제 발동은 SkillCaster가 한다.
    // 스킬은 판정 모양(Shape) + 수치 조합으로 정의한다.
    // - Cone: 바라보는 방향 부채꼴. range = 부채꼴 길이, arc = 전체 각도.
    // - Circle: 바라보는 방향으로 range만큼 떨어진 지점을 중심으로 한 원. range 0이면 내 발밑 중심. radius = 반지름.
    // - Projectile: 바라보는 방향으로 projectileSpeed 속도로 날아가 처음 닿은 적 하나를 맞히고 사라진다.
    //               range = 최대 비행 거리, radius = 판정 반지름.
    // - Greatsword: 버튼을 뗄 때 확정한 방향으로 단계별 길이 RangeAt, 폭 2 × RadiusAt인 직사각형을 한 번 타격한다.
    // 피해 = 플레이어 기본 공격력(Player.attackPower) × damageMultiplier.
    // 만드는 법: Project 창 우클릭 > Create > DongHwa > Skill.
    [CreateAssetMenu(menuName = "DongHwa/Skill")]
    public class SkillData : ScriptableObject
    {
        public enum Shape { Cone, Circle, Projectile, Greatsword }

        // HUD에 보이는 스킬 이름.
        public string displayName = "Skill";
        public Sprite hudIcon;
        public Shape shape;
        // 다시 쓸 수 있기까지 걸리는 시간(초).
        public float cooldown = 5f;
        [Tooltip("플레이어 공격력 × 이 값")]
        public float damageMultiplier = 2f;
        public float range = 2f;
        public float radius = 1f;
        [Range(30, 360)] public float arc = 120f;
        [Tooltip("맞은 적이 행동하지 못하는 시간(초)")]
        public float stun;
        // Projectile 전용: 초당 비행 거리(월드 단위).
        public float projectileSpeed = 12f;

        [Header("Greatsword")]
        [Tooltip("2단계와 3단계에 도달하는 누적 시간(초)")]
        public Vector2 chargeSeconds = new(.55f, 1.15f);
        [Tooltip("1단계는 기본 damageMultiplier, 2·3단계는 각각 이 배율 사용")]
        public Vector2 chargedMultipliers = new(2.5f, 4f);

        [Tooltip("2단계와 3단계 사거리")]
        public Vector2 chargedRanges = new(4.10f, 5.10f);
        [Tooltip("2단계와 3단계 중심선에서 양옆으로 퍼지는 거리")]
        public Vector2 chargedRadii = new(1.20f, 1.60f);

        public float RangeAt(int tier) => tier >= 3 ? chargedRanges.y : tier == 2 ? chargedRanges.x : range;
        public float RadiusAt(int tier) => tier >= 3 ? chargedRadii.y : tier == 2 ? chargedRadii.x : radius;
        public int TierAt(float elapsed) =>
            elapsed >= chargeSeconds.y ? 3 : elapsed >= chargeSeconds.x ? 2 : 1;
        public float MultiplierAt(int tier) =>
            tier == 3 ? chargedMultipliers.y : tier == 2 ? chargedMultipliers.x : damageMultiplier;

        [Header("Effect")]
        // 발동 순간 판정 범위 위에 0.25초 그려지는 이펙트(effectColor로 물들인다). 비우면 판정만 있고 이펙트는 보이지 않는다.
        public Sprite effectSprite;
        public Color effectColor = new(1, 1, 1, 0.5f);
    }
}
