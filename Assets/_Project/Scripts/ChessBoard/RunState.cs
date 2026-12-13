using System.Collections.Generic;
using DongHwa.Zone;
using UnityEngine;

namespace DongHwa.ChessBoard
{
    // 한 판(런) 동안 씬(ChessBoard ↔ Run)을 넘나들며 이어지는 상태: 체스판 배치, 말 위치, 마친 구역 수, 만난 주인공, 체력.
    // static이라 씬이 바뀌어도 메모리에 남는다. 판이 끝나면(죽음, 최종 시련) End로 비운다.
    // 판 밖에는 남지 않으므로 저장 파일에 쓰지 않는다(게임을 끄면 진행 중인 판은 사라진다).
    // 흐름: 시련의 방 계단 → 체스판(Active가 아니면 Begin) → 동화 칸 → Run(구역) → 보스 처치 → 체스판(봉인 연출) → ...
    public static class RunState
    {
        public const int ZonesToFinal = 3; // 이만큼 구역을 마치면 최종 시련

        public static Cell[] Board { get; private set; } // 체스판 25칸(번호 = y × 5 + x)
        public static Vector2Int Position;               // 플레이어 말의 지금 칸
        public static int MovesMade;                     // 지금까지 옮긴 횟수. 0이면 첫 이동(퀸 확정)
        public static int ZonesCleared;                  // 마친 구역 수
        public static Tale CurrentTale;                  // 지금 들어간(또는 막 마친) 동화
        public static bool JustCleared;                  // 구역을 마치고 막 체스판으로 돌아옴 → 그 동화 칸 봉인 연출
        public static float HpRatio = 1f;                // 구역 사이에 이어지는 체력 비율(현재 / 최대)
        public static readonly List<CharacterData> Heroes = new(); // 이번 판에서 합류한 주인공(만난 순서)

        // 판이 진행 중인지(체스판이 만들어져 있는지).
        public static bool Active => Board != null;

        // 새 판을 시작한다: 체스판을 새로 배치하고 말을 가운데에, 진행·체력·주인공을 처음 상태로.

        public static void Begin(System.Random rng)
        {
            Board = ChessRules.Generate(rng);
            Position = ChessRules.Start;
            MovesMade = ZonesCleared = 0;
            JustCleared = false;
            HpRatio = 1f;
            Heroes.Clear();
        }

        // 판을 끝낸다(죽음, 최종 시련 도달). 다음에 체스판에 오면 새 판이 시작된다.
        public static void End()
        {
            Board = null;
            Heroes.Clear();
        }

        // 동화 이름(Tale 순서). 영어 = 구역 HUD 표기(구역 HUD는 아직 기본 글꼴이라 한글이 없다), 한글 = 체스판 정보 패널.
        public static readonly string[] EnglishNames = { "Alice in Wonderland", "Red Riding Hood", "Jack and the Beanstalk", "Hansel and Gretel", "Cinderella", "The Pied Piper" };
        public static readonly string[] KoreanNames = { "이상한 나라의 앨리스", "빨간 망토", "잭과 콩나무", "헨젤과 그레텔", "신데렐라", "피리 부는 사나이" };
    }
}
