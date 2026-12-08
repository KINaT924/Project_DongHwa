using UnityEngine;

namespace DongHwa.MainField
{
    // 변신 캐릭터 한 명: 외형, 기본 공격 스타일, 스킬 1·2.
    // 공격력은 플레이어 성장 수치 × attackMultiplier.
    [CreateAssetMenu(menuName = "DongHwa/Character")]
    public class CharacterData : ScriptableObject
    {
        public string displayName = "Hero";
        [Tooltip("shortcut: 임시 외형(색·크기), 캐릭터 스프라이트가 나오면 스프라이트/애니메이터로 교체")]
        public Color color = Color.white;
        public Vector2 bodySize = new(1f, 1.5f);

        [Tooltip("이 스테이지 인덱스(0부터)에 도달하면 스토리로 합류해 변신할 수 있다. 0 = 처음부터")]
        public int unlockStage;

        public bool IsUnlocked(int frontier) => frontier >= unlockStage;

        [Header("Move / Attack")]
        public float moveSpeed = 4f;
        public float attackMultiplier = 1f;
        public float attackRange = 1.5f;
        [Range(30, 360)] public float attackArc = 120f;
        public float attackCooldown = 0.3f;

        [Header("Skills (비우면 버튼이 숨겨진다)")]
        public SkillData skill1;
        public SkillData skill2;
    }
}
