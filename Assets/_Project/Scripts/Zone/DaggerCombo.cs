using UnityEngine;

namespace DongHwa.Zone
{
    // 기본 주인공의 연타 규칙. 시간과 입력만 받아 판정 시점, 전진량, 표시할 그림을 함께 정한다.
    public sealed class DaggerCombo
    {
        public const int Count = 3;
        public const float LinkWindow = 0.18f; // 한 동작이 끝나고도 다음 입력을 받는 시간
        // Twenty frames of lunge, 26 of rising kick, 22 of planting the foot and stabbing.
        // The optional R follow-up occupies the rest of the 96 attack cells.
        static readonly int[] First = { 0, 20, 46, 68 };
        static readonly int[] Contact = { 10, 13, 9 };
        public const int ReapStart = 68, ReapFrames = 28, ReapContact = 12;
        public static float Distance(int step) => step == 1 ? 2.10f : 0f;
        public bool InWindup => Active && !resolved;
        public bool CanLink(float now) => Active || (previous>0 && previous<Count && now<=linkUntil);
        // Full cut by default. Strafe shortens it; pulling away keeps the backstep.
        public static float Drive(Vector2 input,Vector2 aim)
        {
            if(input.sqrMagnitude<.01f) return 1;
            return Mathf.InverseLerp(-.35f,.35f,Vector2.Dot(input.normalized,aim));
        }

        public int Step { get; private set; } // 1~3, 동작이 끝나면 0
        public bool Active => Step != 0;
        public int Frame { get; private set; }
        public float AimProgress => Active ? Mathf.Clamp01((Frame-First[Step-1]) / 5f) : 1f;
        public float Advance { get; private set; } // 이번 타격 시작점부터의 누적 전진 거리
        int previous;
        float started, tick, linkUntil;
        bool queued, resolved;

        public void DropQueued() => queued = false;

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
            tick = Mathf.Max(.008f, cooldown / 24f);
            Frame = First[Step - 1];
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
            float u=Mathf.InverseLerp(Contact[i]-7f,Contact[i],t);
            Advance=Distance(Step)*u*u*(3-2*u);
            Frame = Mathf.Min(First[i + 1] - 1, First[i] + Mathf.FloorToInt(t));
            if (!resolved && t >= Contact[i])
            {
                resolved = true;
                Frame = First[i] + Contact[i];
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
            if (step==2) arc=Mathf.Min(arc,108f);
            if (step==Count) arc=Mathf.Min(arc,78f);
            return distance <= range && (distance < 0.4f ||
                Vector2.Dot(delta / distance, aim) >= Mathf.Cos(arc * 0.5f * Mathf.Deg2Rad));
        }
    }
}
