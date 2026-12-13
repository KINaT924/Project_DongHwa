using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Zone
{
    // 구역(Run 씬) 화면 UI: 체력바, 방 번호, 변신 슬롯·스킬 상태, 가운데 안내 문구.
    // 값은 ZoneRun과 Player가 매 프레임 넣어 주고, 이 스크립트는 화면에 그리기만 한다.
    // shortcut: 글자만으로 보여 준다, UI 아트가 나오면 아이콘·쿨타임 원으로 교체.
    public class RunHud : MonoBehaviour
    {
        [SerializeField] Image hpFill;     // 체력바 채움 이미지(오른쪽 끝 앵커를 줄여 길이를 바꾼다)
        [SerializeField] Text roomText;    // 왼쪽 위: 구역 이름과 방 번호
        [SerializeField] Text statusText;  // 아래: 변신 슬롯과 스킬 쿨타임
        [SerializeField] Text messageText; // 가운데: "REST", "JOINED!" 같은 잠깐 뜨는 안내

        float messageUntil; // 안내 문구를 숨길 시각(Time.time 기준)

        // 인스펙터 연결이 모두 되어 있는지. ZoneRun이 시작할 때 확인한다.
        public bool IsComplete => hpFill && roomText && statusText && messageText;

        // 체력바 길이: ratio(0~1) = 현재 체력 / 최대 체력. 채움 이미지의 anchorMax.x를 ratio로 맞춘다.
        public void SetHp(float ratio) => hpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1);
        public void SetRoom(string text) => roomText.text = text;
        public void SetStatus(string text) => statusText.text = text;

        // 가운데 안내 문구를 seconds초 동안 보여 준다. 새 문구가 오면 이전 문구를 바로 덮어쓴다.
        public void ShowMessage(string text, float seconds = 2.5f)
        {
            messageText.text = text;
            messageUntil = Time.time + seconds;
        }

        void Update() => messageText.enabled = Time.time < messageUntil;
    }
}
