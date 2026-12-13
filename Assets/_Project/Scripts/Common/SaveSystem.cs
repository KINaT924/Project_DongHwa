using System;
using System.IO;
using UnityEngine;

namespace DongHwa.Common
{
    // 영구 저장 데이터. 로그라이트라 판(런) 안의 상태(체스판, 체력, 합류한 주인공)는 저장하지 않고
    // 판이 끝나도 남아야 하는 스토리 진행만 담는다. 판 안의 상태는 ChessBoard/RunState가 메모리에만 들고 있다.
    [Serializable]
    public class SaveData
    {
        // 지금까지 보스를 쓰러뜨려 마친 구역 수(ZoneRun이 보스 처치 때 1씩 올린다).
        public int zoneClears; // shortcut: 클리어한 구역 수만 센다, 스토리 진행 단계(5단계)에서 구역별 기록으로 교체
        // 마지막으로 저장한 시각(UTC, DateTime.Ticks). Save가 자동으로 채운다.
        public long savedAtUtcTicks;
    }

    // 저장 파일 읽기·쓰기. 위치는 Application.persistentDataPath/save.json
    // (Windows: %USERPROFILE%/AppData/LocalLow/<회사명>/<제품명>/save.json), 형식은 JsonUtility JSON.
    public static class SaveSystem
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");
        static string TempPath => FilePath + ".tmp";

        // 저장 파일을 읽어 돌려준다. 파일이 없으면 null(= 처음 시작).
        // 순서: 본 파일 → (없으면) 교체 도중 꺼져서 남은 임시 파일 → 둘 다 없으면 null.
        // 파일이 깨져 읽지 못하면 그 파일을 "*.corrupt"로 복사해 두고 null을 돌려준다(다음 저장이 원본을 덮어써도 복구할 수 있게).
        public static SaveData Load()
        {
            var path = File.Exists(FilePath) ? FilePath : File.Exists(TempPath) ? TempPath : null;
            if (path == null) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                File.Copy(path, path + ".corrupt", true);
                Debug.LogError($"[DongHwa] 저장 파일을 읽지 못해 새로 시작합니다. 원본은 {path}.corrupt 에 보관: {e.Message}");
                return null;
            }
        }

        // data를 저장한다. 저장 시각을 지금으로 채운 뒤,
        // 임시 파일(save.json.tmp)에 먼저 다 쓰고 → 본 파일을 지우고 → 임시 파일 이름을 본 파일로 바꾼다.
        // 이렇게 하면 쓰는 도중 게임이 꺼져도 반쯤 쓰인 파일이 본 파일 자리에 남지 않는다.
        // 실패(디스크 가득 참, 권한 등)하면 오류 로그만 남기고 게임은 계속된다.
        public static void Save(SaveData data)
        {
            data.savedAtUtcTicks = DateTime.UtcNow.Ticks;
            try
            {
                File.WriteAllText(TempPath, JsonUtility.ToJson(data));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(TempPath, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[DongHwa] 저장 실패: {e.Message}");
            }
        }

        // 저장 파일과 임시 파일을 모두 지운다(처음부터 다시 시작할 때).
        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }
    }
}
