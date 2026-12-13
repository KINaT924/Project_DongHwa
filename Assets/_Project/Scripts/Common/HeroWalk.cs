using UnityEngine;

namespace DongHwa.Common
{
    // 주인공 걷기 그림 한 방향분(9장)에서 지금 보여 줄 프레임을 고른다. 시작 연출(TutorialIntro)과 시련의 방(TrialHall)이 같이 쓴다.
    // 프레임 배열 규칙: 0~7 = 걷기 8장, 8 = 멈춰 선 자세.
    public static class HeroWalk
    {
        public const int FrameCount = 9;

        // 멈춰 선 자세(마지막 장).
        public static Sprite Idle(Sprite[] frames) => frames[FrameCount - 1];

        // 걷기 프레임. phase는 지금까지 넘긴 프레임 수(소수 가능): 소수점을 버리고 8로 나눈 나머지 번째 장.
        // 예) phase 9.7 → 9 % 8 = 1번 장.
        public static Sprite Step(Sprite[] frames, float phase) => frames[Mathf.FloorToInt(phase) % (FrameCount - 1)];
    }
}
