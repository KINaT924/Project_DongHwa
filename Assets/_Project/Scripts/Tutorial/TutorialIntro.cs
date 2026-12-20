using System.Collections;
using DongHwa.Common;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DongHwa.Tutorial
{
    // 게임 시작 연출(Tutorial 씬, 조작 없음).
    // 순서: 검은 화면에서 밝아짐 → 자작나무 숲길 아래에서 주인공이 걸어 들어옴 → 유적 발판을 발견하고 "!" 말풍선
    //      → 던전 입구까지 걸어 올라감 → 대사 두 줄 → 문이 열리며 안쪽 빛이 밝아짐 → 빛 속으로 걸어가며 하얗게 덮임
    //      → 시련의 방(TrialHall 씬).
    // 맵은 세로로 두 화면: 아래 화면이 숲길(중심 y = 0), 위 화면이 입구(중심 y = 11.25).
    // 카메라는 발견 지점부터 대사 지점까지 주인공을 따라 한 화면만큼 올라간다.
    public class TutorialIntro : MonoBehaviour
    {
        const float ScreenHeight = 11.25f;       // 한 화면 높이(월드 단위) = 360px / 32PPU
        const float CanvasUnitsPerArtPixel = 2f; // UI 캔버스 기준 높이 720 / 화면 그림 360px
        const float HeadHeight = 1.05f;          // 주인공 크기 1배일 때 발밑에서 말풍선 꼬리까지 높이

        [SerializeField] Camera cam;
        [SerializeField] SpriteRenderer trail;    // 숲길 배경(바람 애니메이션)
        [SerializeField] Sprite[] trailWind;
        [SerializeField] float windFps = 6f;
        [SerializeField] SpriteRenderer gate;     // 던전 문(열리는 애니메이션)
        [SerializeField] Sprite[] gateFrames;
        [SerializeField] float gateFps = 10f;
        [Tooltip("문 안쪽의 빛. 문이 열리는 동안 0에서 최대 밝기로 커진다")]
        [SerializeField] Light2D gateLight;
        [SerializeField] float gateLightIntensity = 1.6f;
        [SerializeField] SpriteRenderer hero;
        StrideView stride;
        [Tooltip("위쪽(N) 걷기 시트가 없을 때 사용할 8장과 정지 자세 1장")]
        [SerializeField] Sprite[] walkNorth;
        [SerializeField] float walkFps = 16f;

        [Header("UI")]
        [SerializeField] RectTransform bubble;
        [SerializeField] Image bubbleImage;
        [SerializeField] Text bubbleText;
        [SerializeField] Sprite discoveryBubble, oneLineBubble, twoLinesBubble; // "!" / 한 줄 / 두 줄 말풍선
        [SerializeField] Image fade;

        [Header("Path (발밑 y, 월드 좌표)")]
        [SerializeField] float startY = -6.3f; // 화면 아래 밖에서 시작
        [Tooltip("숲길 화면의 3분의 1 지점: 여기서 멈춰 유적 발판을 발견한다")]
        [SerializeField] float discoverY = -1.9f;
        [SerializeField] float talkY = 7.6f;   // 입구 앞, 대사하는 곳
        [SerializeField] float enterY = 11.2f; // 문 안쪽

        [Header("Lines")]
        [SerializeField] string line1 = "드디어 찾았어...";
        [SerializeField, TextArea] string line2 = "여기가... 재능을 한계까지\n끌어올려준다는 던전..";
        [SerializeField] string nextScene = "TrialHall";

        // 말풍선 글꼴을 한글로 바꾸고 숨긴 뒤, 주인공을 시작 위치에 정지 자세로 세운다.
        void Awake()
        {
            bubbleText.font = KoreanFont.Get(bubbleText.fontSize);
            bubble.gameObject.SetActive(false);
            hero.transform.position = new Vector3(0, startY);
            if (Resources.Load<Texture2D>("HeroStride"))
            {
                stride = new StrideView(hero);
                stride.Draw(Vector2.up,Vector2.zero,0);
            }
            else hero.sprite = HeroWalk.Idle(walkNorth);
        }

        void OnDestroy() => stride?.Dispose();

        // 연출 전체 순서(위 설명과 같음). 괄호 안은 걸리는 시간.
        IEnumerator Start()
        {
            StartCoroutine(Fade(Color.black, 1, 0, 1f));      // 검은 화면에서 밝아짐(1초, 걷기와 동시에)
            yield return Walk(discoverY, 2f);                 // 발견 지점까지 초속 2
            yield return Say(discoveryBubble, "", 1.2f);      // "!" (1.2초)
            yield return new WaitForSeconds(0.3f);
            yield return Walk(talkY, 3f);                     // 입구 앞까지 초속 3
            yield return new WaitForSeconds(0.5f);
            yield return Say(oneLineBubble, line1, 2.2f);     // 대사 1 (2.2초)
            yield return new WaitForSeconds(0.3f);
            yield return Say(twoLinesBubble, line2, 3.2f);    // 대사 2 (3.2초)
            yield return new WaitForSeconds(0.4f);

            // 문 열림: 프레임마다 빛 밝기 = 최대 밝기 × (지금 프레임 번호 + 1) / 전체 프레임 수 → 마지막 프레임에서 최대.
            gateLight.intensity = 0;
            for (int i = 0; i < gateFrames.Length; i++)
            {
                gate.sprite = gateFrames[i];
                gateLight.intensity = gateLightIntensity * (i + 1) / gateFrames.Length;
                yield return new WaitForSeconds(1f / gateFps);
            }
            yield return new WaitForSeconds(0.6f);

            // 빛 속으로 걸어 들어가며(초속 1.5) 1.4초 동안 화면이 하얗게 덮인다.
            StartCoroutine(Walk(enterY, 1.5f));
            yield return Fade(Color.white, 0, 1, 1.4f);
            SceneManager.LoadScene(nextScene);
        }

        // 주인공을 위쪽 targetY까지 speed(초당)로 걷게 한다. 도착하면 정지 자세.
        // 걷기 그림: 걸은 거리 × walkFps / 3.5 장째. 3.5는 기준 걷기 속도라서, 빨리 걸으면 발도 빨리 움직인다.
        IEnumerator Walk(float targetY, float speed)
        {
            var t = hero.transform;
            float startY = t.position.y;
            while (!Mathf.Approximately(t.position.y, targetY))
            {
                float before = t.position.y;
                t.position = new Vector3(0, Mathf.MoveTowards(t.position.y, targetY, speed * Time.deltaTime));
                float distance = Mathf.Abs(t.position.y - startY);
                if (stride != null) stride.Draw(Vector2.up,Vector2.up*(t.position.y-before),Time.deltaTime);
                else hero.sprite = HeroWalk.Step(walkNorth, distance * walkFps / 3.5f);
                yield return null;
            }
            if (stride != null)
            {
                stride.Reset(Vector2.up);
                stride.Draw(Vector2.up,Vector2.zero,0);
            }
            else hero.sprite = HeroWalk.Idle(walkNorth);
        }

        // 말풍선을 seconds초 동안 보여 준다. 말풍선 크기 = 그림 픽셀 크기 × 2(캔버스 단위).
        IEnumerator Say(Sprite bubbleSprite, string text, float seconds)
        {
            bubbleImage.sprite = bubbleSprite;
            bubble.sizeDelta = bubbleSprite.rect.size * CanvasUnitsPerArtPixel;
            bubbleText.text = text;
            bubble.gameObject.SetActive(true);
            yield return new WaitForSeconds(seconds);
            bubble.gameObject.SetActive(false);
        }

        // 화면 덮개를 color 색으로, 투명도 from → to를 seconds초 동안 직선으로 바꾼다.
        IEnumerator Fade(Color color, float from, float to, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                color.a = Mathf.Lerp(from, to, t / seconds);
                fade.color = color;
                yield return null;
            }
            color.a = to;
            fade.color = color;
        }

        // 숲길 바람: 초당 windFps장씩 반복.
        void Update() => trail.sprite = trailWind[(int)(Time.time * windFps) % trailWind.Length];

        void LateUpdate()
        {
            // 카메라 높이 = (주인공이 발견 지점 → 대사 지점 사이 어디쯤인지 0~1) × 한 화면 높이.
            // 발견 지점 아래에선 숲길 화면(0), 대사 지점 위에선 입구 화면(11.25)에 멈춰 있다.
            float y = hero.transform.position.y;
            cam.transform.position = new Vector3(0, Mathf.InverseLerp(discoverY, talkY, y) * ScreenHeight, cam.transform.position.z);
            // 말풍선을 머리 위(발밑 + 1.05 × 주인공 크기)에 붙인다. 오버레이 캔버스의 position은 화면 픽셀 좌표다.
            if (bubble.gameObject.activeSelf)
                bubble.position = cam.WorldToScreenPoint(hero.transform.position + Vector3.up * (HeadHeight * hero.transform.localScale.y));
        }
    }
}
