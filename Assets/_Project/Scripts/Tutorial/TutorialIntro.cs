using System.Collections;
using DongHwa.Common;
using DongHwa.Hub;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DongHwa.Tutorial
{
    // 이미 추격을 따돌렸다. 관객에게는 다친 팔과 지나온 길의 핏자국만 보인다.
    public class TutorialIntro : MonoBehaviour
    {
        const float Ppu = 32f;
        [SerializeField] internal Camera cam;
        [SerializeField] SpriteRenderer trail;
        [Tooltip("BirchTrail의 Sprite가 첫 장과 같을 때 재생합니다. 다른 배경은 그대로 표시합니다.")]
        [SerializeField] Sprite[] trailWind;
        [SerializeField] float windFps = 6f;
        [SerializeField] internal SpriteRenderer gate;
        [SerializeField] Sprite interior;
        [SerializeField] internal Light2D gateLight;
        [SerializeField] internal SpriteRenderer hero;
        [SerializeField] RectTransform bubble;
        [SerializeField] internal Image fade;
        [Header("서장 동선 · Hero는 비틀거리며 멈추는 지점")]
        [SerializeField] internal Transform startPoint, sightPoint;
        [SerializeField] internal Light2D moon;
        [SerializeField] internal SpriteRenderer[] canopy;
        [SerializeField] string nextScene = "TrialHall";

        public enum Moment { Trail, Discovery, Approach, Push, Squeeze, Exit }
        public Moment State { get; private set; }
        public int GateOpening => door.Opening;

        StoryViewport viewport;
        StrideView stride;
        GameplayInput controls;
        TrailEffects effects;
        StoneGate door;
        VisionVeil veil;
        Vector2 feet, rest, cameraStart;
        float gateLightIntensity;
        float startY => startPoint.position.y;
        float restY => rest.y;
        float discoverY => sightPoint.position.y;
        float elapsed, cameraY, panSpeed, pressure, wideShot;
        float moonlight = 1;
        bool leaving, animateTrail;

        void Awake()
        {
            viewport = new StoryViewport(fade.GetComponentInParent<Canvas>());
            controls = new GameplayInput();
            bubble.gameObject.SetActive(false);
            SkipHint.Create(fade);
            veil = VisionVeil.Create(fade);
            // PixelPerfectCamera resets the orthographic size immediately before
            // rendering. The prologue controls its own zoom and snaps feet to PPU.
            if (cam.TryGetComponent<PixelPerfectCamera>(out var pixelCamera)) pixelCamera.enabled = false;
            wideShot = cam.orthographicSize;
            cameraStart = cam.transform.position;
            cameraY = cameraStart.y;
            rest = hero.transform.position;
            feet = startPoint.position;
            effects = new TrailEffects(transform, moon, canopy, feet, hero.transform.position);
            hero.transform.position = feet;
            stride = new StrideView(hero);
            stride.DrawInjured(Vector2.zero, 0);
            gateLightIntensity = gateLight.intensity;
            door = new StoneGate(gate, interior);
            gateLight.intensity = 0;
            animateTrail = trailWind.Length > 0 && trailWind[0] == trail.sprite;
            fade.color = Color.black;
        }

        void OnDestroy()
        {
            effects?.Dispose();
            door?.Dispose();
            stride?.Dispose();
            controls?.Dispose();
        }

        IEnumerator Start()
        {
            StartCoroutine(Fade(1, 0, .55f));
            yield return Climb(rest, 1.94f);
            // 한 번 다리가 풀렸다가 다시 몸을 추스른다.
            for (float t = 0; t < .86f; t += Time.deltaTime)
            {
                stride.DrawStagger(t);
                yield return null;
            }
            stride.DrawInjured(Vector2.zero, 0);
            yield return Climb(sightPoint.position, 2.18f);

            State = Moment.Discovery;
            bubble.gameObject.SetActive(true);
            yield return new WaitForSeconds(.74f);
            bubble.gameObject.SetActive(false);

            State = Moment.Approach;
            yield return Climb(AtDoor(0, -11), 1.82f);
            State = Moment.Push;
            // 오른손이 닿기 전에는 문이 움직이지 않는다. 첫 시도에 살짝 밀렸다가 걸린다.
            yield return Brace(.4f, 0, .39f);
            yield return Brace(.86f, 4, .55f);
            yield return Brace(0, 2, .41f);
            yield return new WaitForSeconds(.18f);
            // 성한 쪽 발을 고쳐 딛고 어깨에 무게를 싣는다.
            yield return Climb(AtDoor(10, -7), .81f, false);
            yield return Brace(.44f, 2, .33f);
            yield return Brace(1, StoneGate.MaxGap, .82f);
            yield return new WaitForSeconds(.18f);
            yield return Brace(0, StoneGate.MaxGap, .32f);

            State = Moment.Squeeze;
            yield return Climb(AtDoor(10, 4), .72f, false);
            door.CrossThreshold(hero.sortingOrder);
            yield return Climb(AtDoor(11, 13), .64f, false);
            // 어깨는 문에 가려져도 마지막 발과 머리는 문틈으로 계속 보인다.
            yield return Climb(AtDoor(StoneGate.MaxGap / 2, 29), .65f, false);
            Enter(false);
        }

        Vector2 AtDoor(int x, int y) => gate.transform.TransformPoint(new Vector2(x, y) / Ppu);

        IEnumerator Climb(Vector2 target, float speed, bool limp = true)
        {
            Vector2 start = feet;
            float length = Vector2.Distance(start, target);
            float distance = 0;
            float nextStep = .14f;
            bool drag = false;
            while (distance < length)
            {
                // 같은 발을 디딜 때 한 박자씩 늦추고, 몸이 왼쪽으로 기우는 폭을 줄여 가며 멈춘다.
                float cycle = (feet.y - startY) * (2 * Mathf.PI / 1.3f);
                float pace = limp ? 1 + .36f * Mathf.Sin(cycle) : 1;
                distance = Mathf.MoveTowards(distance, length, speed * pace * Time.deltaTime);
                float t = distance / length;
                Vector2 next = Vector2.Lerp(start, target, t);
                if (limp) next.x += .14f * Mathf.Sin(Mathf.PI * t) * Mathf.Sin((next.y - startY) * 1.7f);
                stride.DrawInjured(next - feet, Time.deltaTime);
                if (distance >= nextStep)
                {
                    GameSound.Play("Step", drag ? .11f : .19f, (drag ? .94f : .84f) + .05f * Mathf.Sin(elapsed * 3.1f));
                    nextStep += .65f;
                    drag = !drag;
                }
                feet = next;
                yield return null;
            }
            stride.DrawInjured(Vector2.zero, 0);
        }

        IEnumerator Brace(float effort, int gap, float duration)
        {
            float from = pressure;
            int oldGap = GateOpening;
            bool scraping = false;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float u = t / duration;
                stride.DrawPush(Mathf.SmoothStep(from, effort, u));
                // 힘은 먼저 들어가고, 무거운 문은 뒤늦게 움직인다.
                float slip = Mathf.InverseLerp(.24f, 1, u);
                door.Slide(Mathf.RoundToInt(Mathf.SmoothStep(oldGap, gap, slip)));
                if (!scraping && GateOpening > oldGap)
                {
                    scraping = true;
                    GameSound.Play("Gate", gap == StoneGate.MaxGap ? .76f : .49f);
                }
                yield return null;
            }
            pressure = effort;
            stride.DrawPush(effort);
            door.Slide(gap);
        }

        IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                fade.color = new Color(0, 0, 0, Mathf.SmoothStep(from, to, t / seconds));
                yield return null;
            }
            fade.color = new Color(0, 0, 0, to);
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            if (animateTrail)
                trail.sprite = trailWind[(int)(elapsed * windFps) % trailWind.Length];
            if (controls["Skip"].WasPressedThisFrame()) Enter(true);
        }

        void LateUpdate()
        {
            viewport.Apply(cam);
            // 앓는 걸음의 진동을 카메라에 그대로 전달하지 않는다.
            float top = gate.transform.position.y;
            float pan = Mathf.InverseLerp(restY, discoverY, feet.y);
            float aim = Mathf.Lerp(cameraStart.y, top, pan);
            cameraY = Mathf.SmoothDamp(cameraY, aim, ref panSpeed, .24f);
            // 문틈을 따라 안으로 들어간다. 완전한 암전은 쓰러진 뒤 한 번만.
            float crossing = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(13, 29, gate.transform.InverseTransformPoint(feet).y * Ppu));
            // Match the hall's first frame at 2x: boots 88 screen pixels below center.
            float focus = Mathf.Lerp(cameraY, AtDoor(0, 51).y, crossing);
            float x = Mathf.Lerp(cameraStart.x, gate.transform.position.x, pan)
                    + crossing * (AtDoor(StoneGate.MaxGap / 2, 0).x - gate.transform.position.x);
            cam.transform.position = new Vector3(x, Mathf.Round(focus * Ppu) / Ppu, cam.transform.position.z);
            cam.orthographicSize = Mathf.Lerp(wideShot, wideShot * .5f, crossing);
            if (crossing > 0 && !leaving)
            {
                door.EnterShadow(crossing);
                veil.Open(0, Mathf.Lerp(1430, 350, crossing), Mathf.Lerp(990, 270, crossing), .5f);
                fade.color = new Color(0, 0, 0, .28f * crossing);
            }
            hero.transform.position = new Vector2(Mathf.Round(feet.x * Ppu), Mathf.Round(feet.y * Ppu)) / Ppu;
            if (bubble.gameObject.activeSelf)
                bubble.position = cam.WorldToScreenPoint(hero.transform.position + Vector3.up * 2.02f);
            gateLight.intensity = gateLightIntensity * GateOpening / StoneGate.MaxGap;
            moonlight = 1 - Mathf.InverseLerp(top, top + .83f, feet.y);
            effects.Draw(feet, moonlight);
        }

        void Enter(bool skip)
        {
            if (leaving) return;
            leaving = true;
            State = Moment.Exit;
            if (skip)
            {
                StopAllCoroutines();
                fade.color = Color.black;
            }
            TrialHall.EnterFromTrail(nextScene, skip);
        }
    }
}
