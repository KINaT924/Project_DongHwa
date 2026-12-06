using UnityEngine;

namespace DongHwa.MainField
{
    // 스킬 하나. 모양(Shape)과 수치 조합으로 정의한다.
    // - Cone: 바라보는 방향 부채꼴 (range = 길이, arc = 각도)
    // - Circle: 바라보는 방향으로 range만큼 떨어진 지점의 원 (range 0 = 내 주변), radius = 반지름
    // - Projectile: 바라보는 방향으로 날아가 처음 닿은 적을 맞힌다 (range = 최대 거리, radius = 판정 크기)
    [CreateAssetMenu(menuName = "DongHwa/Skill")]
    public class SkillData : ScriptableObject
    {
        public enum Shape { Cone, Circle, Projectile }

        public string displayName = "Skill";
        public Shape shape;
        public float cooldown = 5f;
        [Tooltip("플레이어 공격력 × 이 값")]
        public float damageMultiplier = 2f;
        public float range = 2f;
        public float radius = 1f;
        [Range(30, 360)] public float arc = 120f;
        [Tooltip("맞은 적이 행동하지 못하는 시간(초)")]
        public float stun;
        public float projectileSpeed = 12f;

        [Header("Effect")]
        public Sprite effectSprite;
        public Color effectColor = new(1, 1, 1, 0.5f);
    }
}
