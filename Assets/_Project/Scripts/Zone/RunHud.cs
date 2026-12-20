using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Zone
{
    // 구역(Run 씬) 화면 UI: 체력바, 방 번호, 변신 슬롯·스킬 상태, 가운데 안내 문구.
    // 값은 ZoneRun과 Player가 매 프레임 넣어 주고, 이 스크립트는 화면에 그리기만 한다.
    [ExecuteAlways]
    public class RunHud : MonoBehaviour
    {
        [SerializeField] Image hpFill;     // 체력바 채움 이미지(오른쪽 끝 앵커를 줄여 길이를 바꾼다)
        [SerializeField] Text roomText;    // 왼쪽 위: 구역 이름과 방 번호
        [SerializeField] Text statusText;  // 아래: 변신 슬롯과 스킬 쿨타임
        [SerializeField] Text messageText; // 가운데: "REST", "JOINED!" 같은 잠깐 뜨는 안내

        RectTransform health;
        [SerializeField] Image skillPlate;
        float delayedHp = 1;
        [SerializeField] Image damageTrail;
        [SerializeField] RectTransform skillBadge;
        [SerializeField] Image skillIcon, cooldownShade;
        [SerializeField] Text cooldownText, skillName;

        int originalSize;
        Vector2 originalPosition;
        Color originalColor;

        public void Cinematic(bool active)
        {
            health.gameObject.SetActive(!active);
            skillPlate.enabled = false;
            skillBadge.gameObject.SetActive(false);
            if (active)
            {
                originalSize = messageText.fontSize;
                originalColor = messageText.color;
                originalPosition = messageText.rectTransform.anchoredPosition;
                messageText.fontSize = 32;
                messageText.rectTransform.anchoredPosition = new Vector2(0, -242);
                SetStatus("Space  /  Esc  /  Start     건너뛰기");
            }
            else
            {
                messageText.fontSize = originalSize;
                messageText.color = originalColor;
                messageText.rectTransform.anchoredPosition = originalPosition;
                SetStatus("");
            }
        }

        internal void StoryLine(string line, float opacity = 1)
        {
            var color = originalColor;
            color.a *= Mathf.Clamp01(opacity);
            messageText.color = color;
            ShowMessage(line, line.Length > 0 ? 1f : 0f);
        }

        void OnEnable()
        {
            if (!IsComplete) return;
            health = (RectTransform)hpFill.transform.parent;
            // OS fonts have no persistent asset reference in the scene.
            foreach (var label in new[] { roomText, statusText, messageText, cooldownText, skillName })
                if (!label.font || label.font.name == "LegacyRuntime")
                    label.font = Common.KoreanFont.Get(32);
        }

        float messageUntil; // 안내 문구를 숨길 시각(Time.time 기준)

        // 인스펙터 연결이 모두 되어 있는지. ZoneRun이 시작할 때 확인한다.
        public bool IsComplete => hpFill && roomText && statusText && messageText && skillPlate && damageTrail
            && skillBadge && skillIcon && cooldownShade && cooldownText && skillName;

        // 체력바 길이: ratio(0~1) = 현재 체력 / 최대 체력. 채움 이미지의 anchorMax.x를 ratio로 맞춘다.
        public void SetHp(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            delayedHp = Mathf.MoveTowards(Mathf.Max(ratio, delayedHp), ratio, Time.deltaTime*.42f);
            hpFill.rectTransform.anchorMax = new Vector2(ratio,1);
            damageTrail.rectTransform.anchorMax = new Vector2(delayedHp,1);
        }

        public void SetSkill(SkillData skill, string title, float remaining)
        {
            bool visible = skill && skill.hudIcon;
            if (skillBadge.gameObject.activeSelf != visible) skillBadge.gameObject.SetActive(visible);
            if (!visible) return;
            skillName.text = title;
            skillIcon.sprite = cooldownShade.sprite = skill.hudIcon;
            cooldownShade.fillAmount = remaining;
            int seconds = Mathf.CeilToInt(remaining * skill.cooldown);
            if (seconds != lastSeconds)
            {
                cooldownText.text = seconds > 0 ? seconds.ToString() : "";
                lastSeconds = seconds;
            }
        }
        int lastSeconds = -1;
        public void SetRoom(string text) => roomText.text = text;
        public void SetStatus(string text)
        {
            statusText.text = text;
            skillPlate.enabled = health.gameObject.activeSelf && !string.IsNullOrWhiteSpace(text);
            skillPlate.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(statusText.preferredWidth+26,220,650),42);
        }

        // 가운데 안내 문구를 seconds초 동안 보여 준다. 새 문구가 오면 이전 문구를 바로 덮어쓴다.
        public void ShowMessage(string text, float seconds = 2.5f)
        {
            messageText.text = text;
            messageUntil = Time.time + seconds;
        }

        void Update()
        {
            if (Application.IsPlaying(gameObject)) messageText.enabled = Time.time < messageUntil;
        }
    }
}
