using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.MainField
{
    // 가로형 HUD. 조이스틱·버튼은 씬에 배치된 OnScreenStick/OnScreenButton이 가상 게임패드 입력을 만들고,
    // MainFieldGame의 입력 액션이 그 게임패드 경로를 읽는다.
    // 스테이지 이동·도전·오토 버튼은 Button.onClick으로 MainFieldGame 메서드에 연결돼 있다.
    // 스킬·변신 버튼은 변신 시스템 단계에서 추가.
    public class FieldHud : MonoBehaviour
    {
        public const string StickPath = "<Gamepad>/leftStick";
        public const string AttackPath = "<Gamepad>/buttonSouth";
        public const string DodgePath = "<Gamepad>/buttonEast";

        [SerializeField] RectTransform hpFill;
        [SerializeField] Text stageText;
        [SerializeField] Button prevButton;
        [SerializeField] Button nextButton;
        [SerializeField] Button challengeButton;
        [SerializeField] Text challengeLabel;
        [SerializeField] Text autoLabel;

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
    }
}
