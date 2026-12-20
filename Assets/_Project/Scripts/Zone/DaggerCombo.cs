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
        static readonly int[] Contact = { 4, 4, 4, 5, 5 };
        public static float Distance(int step) => step==1 ? 3.15f : 0f;
        public bool InWindup => Active && !resolved;
        public bool CanLink(float now) => Active || (previous>0 && previous<Count && now<=linkUntil);
        // Full cut by default. Strafe shortens it; pulling away keeps the backstep.
        public static float Drive(Vector2 input,Vector2 aim)
        {
            if(input.sqrMagnitude<.01f) return 1;
            return Mathf.InverseLerp(-.35f,.35f,Vector2.Dot(input.normalized,aim));
        }

        public int Step { get; private set; } // 1~5, 동작이 끝나면 0
        public bool Active => Step != 0;
        public int Frame { get; private set; }
        public float AimProgress => Active ? Mathf.Clamp01((Frame-2*First[Step-1]) / 5f) : 1f;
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
            tick = Mathf.Max(0.01f, cooldown / 12f);
            Frame = First[Step - 1] * 2;
            Advance = 0;
            queued = resolved = false;
            return true;
        }

        // Resolve once on exit, even if a slow frame crossed the entire slash.
        public bool Tick(float now)
        {
            if (!Active) return false;
            int i = Step - 1;
            float t = Mathf.Max(0, now - started) / tick;
            float u=Mathf.InverseLerp(Contact[i]-2.75f,Contact[i],t);
            Advance=Distance(Step)*u*u*(3-2*u);
            Frame = Mathf.Min(First[i + 1] * 2 - 1, First[i] * 2 + Mathf.FloorToInt(t * 2));
            if (!resolved && t >= Contact[i])
            {
                resolved = true;
                Frame = (First[i] + Contact[i]) * 2;
                return true;
            }
            if (t >= First[i + 1] - First[i])
            {
                previous = Step;
                linkUntil = now + LinkWindow;
                Step = 0;
            }
            return false;
        }

        // A single swept cut along the travelled path, including a short blade reach.
        public static bool InReach(int step, Vector2 origin, Vector2 end, Vector2 aim,
            Vector2 target, float range, float arc)
        {
            Vector2 delta = target - end;
            float distance = delta.magnitude;
            if (step == 1)
            {
                const float width=.67f;
                float reach=Mathf.Min(range,1.05f);
                Vector2 path=end-origin+aim*reach;
                Vector2 offset=target-origin;
                float u=Mathf.Clamp01(Vector2.Dot(offset,path)/Mathf.Max(path.sqrMagnitude,.0001f));
                return Vector2.Dot(delta,aim)<=reach && Vector2.Dot(offset,aim)>=-.28f &&
                       (offset-path*u).sqrMagnitude<=width*width;
            }
            if(step==4) arc=Mathf.Max(arc,155f);
            if(step==Count) arc=Mathf.Min(arc,80f);
            return distance <= range && (distance < 0.4f ||
                Vector2.Dot(delta / distance, aim) >= Mathf.Cos(arc * 0.5f * Mathf.Deg2Rad));
        }
    }
}
