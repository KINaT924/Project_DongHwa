using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.MainField
{
    // 가로형 HUD. 조이스틱·공격·회피·스킬 버튼은 씬에 배치된 OnScreenStick/OnScreenButton이 가상 게임패드 입력을 만들고,
    // MainFieldGame의 입력 액션이 그 게임패드 경로를 읽는다.
    // 스테이지 이동·도전·오토·변신 슬롯 버튼은 Button.onClick으로 MainFieldGame/FieldHud 메서드에 연결돼 있다.
    public class FieldHud : MonoBehaviour
    {
        public const string StickPath = "<Gamepad>/leftStick";
        public const string AttackPath = "<Gamepad>/buttonSouth";
        public const string DodgePath = "<Gamepad>/buttonEast";
        public const string Skill1Path = "<Gamepad>/buttonWest";
        public const string Skill2Path = "<Gamepad>/buttonNorth";
        public const int SlotCount = 6;

        [SerializeField] RectTransform hpFill;
        [SerializeField] Text stageText;
        [SerializeField] Button prevButton;
        [SerializeField] Button nextButton;
        [SerializeField] Button challengeButton;
        [SerializeField] Text challengeLabel;
        [SerializeField] Text autoLabel;

        [Header("Skills / Transform")]
        [SerializeField] GameObject[] skillButtons = new GameObject[2];
        [Tooltip("스킬 버튼 위의 원형 쿨타임 가림막 (Image Type: Filled)")]
        [SerializeField] Image[] skillCooldowns = new Image[2];
        [SerializeField] Image transformCooldown;
        [SerializeField] GameObject slotPanel;
        [SerializeField] Button[] slotButtons = new Button[SlotCount];
        [SerializeField] Text[] slotLabels = new Text[SlotCount];

        [Header("Growth")]
        [SerializeField] Text goldText;
        [SerializeField] Button[] upgradeButtons = new Button[2]; // 0 = 공격력, 1 = 체력
        [SerializeField] Text[] upgradeLabels = new Text[2];
        [SerializeField] GameObject offlinePanel;
        [SerializeField] Text offlineText;

        // 예전 씬에 새 UI가 아직 없으면 false (Update Main Field Scene으로 채운다).
        public bool IsComplete =>
            prevButton && transformCooldown && slotPanel && goldText && offlinePanel && offlineText &&
            upgradeButtons.Length == 2 && upgradeButtons.All(b => b) && upgradeLabels.All(l => l) &&
            skillButtons.Length == 2 && skillButtons.All(b => b) && skillCooldowns.All(c => c) &&
            slotButtons.Length == SlotCount && slotButtons.All(b => b) && slotLabels.All(l => l);

        public void SetHp(float ratio) => hpFill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1);

        public void SetStage(string label, int killed, int total, bool farming) =>
            stageText.text = farming ? $"{label} REPEAT  {killed}/{total}" : $"{label}  {killed}/{total}";

        public void SetNavigation(bool canPrev, bool canNext)
        {
            prevButton.interactable = canPrev;
            nextButton.interactable = canNext;
        }

        public void SetChallenge(bool visible, bool bossNext)
        {
            challengeButton.gameObject.SetActive(visible);
            challengeLabel.text = bossNext ? "BOSS" : "GO";
        }

        public void SetAuto(bool on) => autoLabel.text = on ? "AUTO ON" : "AUTO OFF";

        // 스킬이 없는 캐릭터(변신 전 주인공 등)는 버튼을 숨긴다.
        public void SetSkill(int index, SkillData skill, float cooldown01)
        {
            skillButtons[index].SetActive(skill);
            skillCooldowns[index].fillAmount = cooldown01;
        }

        public void SetTransform(float cooldown01) => transformCooldown.fillAmount = cooldown01;

        // 변신 버튼 onClick에 연결
        public void ToggleSlots() => ShowSlots(!slotPanel.activeSelf);
        public void ShowSlots(bool show) => slotPanel.SetActive(show);

        public void SetGold(string text) => goldText.text = text + " G";

        public void SetUpgrade(int index, string text, bool affordable)
        {
            upgradeLabels[index].text = text;
            upgradeButtons[index].interactable = affordable;
        }

        // 오프라인 보상, 캐릭터 합류 알림 등 가운데 팝업
        public void ShowPopup(string text)
        {
            offlineText.text = text;
            offlinePanel.SetActive(true);
        }

        // 팝업 OK 버튼 onClick에 연결 (씬에 연결된 이름이라 바꾸지 않는다)
        public void HideOffline() => offlinePanel.SetActive(false);

        // canPick: 지금 고를 수 있는 캐릭터인지 (합류 전·현재 모습·주인공은 false)
        public void SetSlots(CharacterData[] characters, System.Func<CharacterData, bool> canPick, int frontier)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                var c = i < characters.Length ? characters[i] : null;
                bool unlocked = c && c.IsUnlocked(frontier);
                slotButtons[i].interactable = c && canPick(c);
                slotButtons[i].targetGraphic.color = unlocked ? c.color : new Color(1, 1, 1, 0.15f);
                slotLabels[i].text = !c ? "" : unlocked ? c.displayName : "LOCK";
            }
        }
    }
}
