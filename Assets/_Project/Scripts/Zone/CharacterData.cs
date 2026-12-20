using UnityEngine;

namespace DongHwa.Zone
{
    // 변신 캐릭터 한 명의 데이터 에셋(Data/Characters/*.asset). 기본 캐릭터(Hero)와 동화 주인공들이 모두 이것을 쓴다.
    // Player는 변신할 때 이 값으로 외형·이동 속도·기본 공격·스킬을 통째로 바꾼다.
    // 만드는 법: Project 창 우클릭 > Create > DongHwa > Character.
    [CreateAssetMenu(menuName = "DongHwa/Character")]
    public class CharacterData : ScriptableObject
    {
        // 화면에 보이는 이름(합류 안내 문구, HUD 슬롯 표시).
        public string displayName = "Hero";
        [Tooltip("shortcut: 임시 외형(색·크기), 캐릭터 스프라이트가 나오면 스프라이트/애니메이터로 교체")]
        public Color color = Color.white;
        // 몸통 크기(월드 단위, 1 = 32px). Body 자식의 localScale로 쓴다.
        public Vector2 bodySize = new(1f, 1.5f);

        [Header("Move / Attack")]
        // 초당 이동 거리(월드 단위).
        public float moveSpeed = 4f;
        // 기본 공격 피해 = 플레이어 기본 공격력(Player.attackPower) × attackMultiplier.
        public float attackMultiplier = 1f;
        // 기본 공격이 닿는 거리(발밑에서부터, 월드 단위).
        public float attackRange = 1.5f;
        // 기본 공격 부채꼴의 전체 각도(도). 120이면 바라보는 방향 좌우 60도씩. 360이면 주변 전체.
        [Range(30, 360)] public float attackArc = 120f;
        // 기본 공격 사이 최소 간격(초).
        public float attackCooldown = 0.3f;

        [Header("Skills (비우면 버튼이 숨겨진다)")]
        // 메인 스킬(R / 패드 Y). 두 번째 슬롯은 데이터 보존용.
        public SkillData skill1;
        public SkillData skill2;
    }
}
