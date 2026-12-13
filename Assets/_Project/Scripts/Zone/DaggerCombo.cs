using UnityEngine;

namespace DongHwa.Zone
{
    // 기본 주인공의 연타 규칙. 시간과 입력만 받아 판정 시점, 전진량, 표시할 그림을 함께 정한다.
    public sealed class DaggerCombo
    {
        public const int Count = 5;
        public const float LinkWindow = 0.18f; // 한 동작이 끝나고도 다음 입력을 받는 시간
        // 동작 시안의 30fps 기준. 그림은 한 프레임 사이에 한 장씩 더 있다.
        static readonly int[] First = { 0, 8, 16, 24, 36, 48 };
        static readonly int[] Contact = { 3, 3, 3, 7, 4 };
        static readonly int[] Hold = { 1, 1, 1, 1, 3 };

        public int Step { get; private set; } // 1~5, 동작이 끝나면 0
        public bool Active => Step != 0;
        public int Frame { get; private set; }
        public float Advance { get; private set; } // 이번 타격 시작점부터의 누적 전진 거리
        int previous;
        float started, tick, linkUntil;
        bool queued, resolved;

        public void Cancel()
        {
            Step = previous = 0;
            queued = resolved = false;
            Advance = 0;
        }

        // 공격 중 짧게 눌렀다 떼어도 다음 한 타만 예약한다. 길게 누르면 기존 연속 공격을 유지한다.
        public bool TryStart(float now, bool pressed, bool held, float cooldown)
        {
            if (Active)
            {
                queued |= pressed;
                return false;
            }
            if (!pressed && !held && !queued) return false;
            Step = previous < Count && now <= linkUntil ? previous + 1 : 1;
            started = now;
            tick = Mathf.Max(0.01f, cooldown / 9f);
            Frame = First[Step - 1] * 2;
            Advance = 0;
            queued = resolved = false;
            return true;
        }

        // 판정 시점을 건너뛴 느린 프레임에도 한 번만 true. 마지막 타격은 모으기 2칸, 회수 2칸을 더 준다.
        public bool Tick(float now)
        {
            if (!Active) return false;
            int i = Step - 1;
            float t = Mathf.Max(0, now - started) / tick;
            if (Step == Count) t -= Mathf.Clamp(t - 2, 0, 2);
            t -= Mathf.Clamp(t - Contact[i], 0, Hold[i]);
            Advance = Step == 1 ? 0.26f * Mathf.Clamp01((t - 1) / 2)
                : Step == Count ? (44f / 32f) * Mathf.Clamp01((t - 2) / 2) : 0;
            Frame = Mathf.Min(First[i + 1] * 2 - 1, First[i] * 2 + Mathf.FloorToInt(t * 2));
            if (!resolved && t >= Contact[i])
            {
                resolved = true;
                Frame = (First[i] + Contact[i]) * 2;
                return true;
            }
            if (t >= First[i + 1] - First[i] + (Step == Count ? 2 : 0))
            {
                previous = Step;
                linkUntil = now + LinkWindow;
                Step = 0;
            }
            return false;
        }

        // 4타는 주위 전체. 찌르기는 돌진 중 통과한 적과 끝점 앞쪽을 한 번에 검사한다.
        public static bool InReach(int step, Vector2 origin, Vector2 end, Vector2 aim,
            Vector2 target, float range, float arc)
        {
            Vector2 delta = target - end;
            float distance = delta.magnitude;
            if (step == 4) return distance <= range;
            if (step == 1 || step == Count)
            {
                Vector2 path = end - origin + aim * range;
                float u = Mathf.Clamp01(Vector2.Dot(target - origin, path) / Mathf.Max(path.sqrMagnitude, 0.0001f));
                return Vector2.Dot(delta, aim) <= range && (target - origin - path * u).sqrMagnitude <= 0.4f * 0.4f;
            }
            return distance <= range && (distance < 0.4f ||
                Vector2.Dot(delta / distance, aim) >= Mathf.Cos(arc * 0.5f * Mathf.Deg2Rad));
        }
    }
}
