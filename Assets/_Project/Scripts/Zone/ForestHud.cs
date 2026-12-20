using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Zone
{
    [ExecuteAlways]
    public sealed class ForestHud : MonoBehaviour
    {
        [SerializeField] Text heading, objective, speaker, line;
        [SerializeField] CanvasGroup chapter, dialogue;
        [SerializeField] ForestPanel exposure, door;
        [SerializeField] float[] distances = { 46, 28, 13 };
        [SerializeField] string[] whispers = {
            "…도와줘. 누구 없어요…?",
            "늑대들이 아직도 밖에 있어…",
            "할머니가… 대답을 안 해.",
            "여기야… 문을 열어 줘."
        };
        float entered, spoken;
        int next;
        bool chased;

        void OnEnable()
        {
            foreach (var t in GetComponentsInChildren<Text>(true))
                if (!t.font) t.font = Common.KoreanFont.Get(32);
        }

        public void Begin()
        {
            gameObject.SetActive(true);
            entered = Time.time;
            spoken = float.NegativeInfinity;
            next = 0;
            chased = false;
            chapter.alpha = dialogue.alpha = 0;
            exposure.enabled = door.enabled = false;
        }

        static float Envelope(float time,float duration) =>
            Mathf.SmoothStep(0,1,Mathf.Min(time/.35f,(duration-time)/.5f));

        void Speak(string who,string words)
        {
            speaker.text = who;
            line.text = words;
            spoken = Time.time;
        }

        // Overlay coordinates relative to the centre of the HUD, after camera follow.
        Vector2 Project(Camera view,Vector3 world)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                view.WorldToScreenPoint(world), null, out var point);
            return point;
        }

        public void Draw(Camera view,Vector3 feet,float suspicion,bool alert)
        {
            float distance = Vector2.Distance(feet,ForestMap.Door);
            bool near = distance < 5;
            bool seen = !alert && suspicion > 0;
            heading.text = alert ? "추격 중" : seen ? "경계 중" : near ? "숲속 오두막" : "황혼 숲";
            heading.color = alert ? new Color32(255,120,98,255) : new Color32(249,204,133,255);
            objective.text = near ? "문 앞으로 다가가세요" : alert ? "늑대를 피해 오두막으로 달리세요" :
                seen ? "늑대의 시야에서 벗어나세요" : "목소리의 근원을 찾으세요";
            exposure.enabled = seen;
            if (seen)
            {
                exposure.rectTransform.anchoredPosition = Project(view,feet+Vector3.up*1.55f);
                exposure.SetLevel(suspicion);
            }
            door.enabled = near;
            if (near) door.rectTransform.anchoredPosition = Project(view,ForestMap.Door+Vector2.up*1.5f)
                + Vector2.up*(4*Mathf.Sin(Time.time*3));

            float age = Time.time-entered;
            chapter.alpha = alert || seen || near ? 0 : Envelope(age-.45f,2.6f);
            if (alert && !chased)
            {
                chased = true;
                Speak("모험가","들켰어…! 따돌려야 해.");
            }
            if (!alert && !seen && !near && age>3.1f && Time.time-spoken>4 &&
                next<whispers.Length && (next==0 || next<=distances.Length && distance<=distances[next-1]))
            {
                while (next<distances.Length && next+1<whispers.Length && distance<=distances[next]) next++;
                Speak("낯선 목소리",whispers[next++]);
            }
            dialogue.alpha = seen || near ? 0 : Envelope(Time.time-spoken,3.3f);
        }
    }
}
