using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DongHwa.MainField
{
    [Serializable]
    public class SaveData
    {
        public int frontier;
        public double gold;
        public int attackLevel;
        public int hpLevel;
        public long savedAtUtcTicks;

        [Header("Character fragments (동화율)")]
        public List<CharacterFragments> fragments = new();

        public int FragmentsOf(string character) => fragments.Find(f => f.character == character)?.count ?? 0;

        [Header("Gacha tickets")]
        public int characterTickets;
        public int relicTickets;
        public int cardTickets;

        [Header("Chess board (매일 초기화)")]
        public string chessDay;     // yyyyMMdd, 오늘과 다르면 초기화
        public int chessMovesUsed;
        public int chessCol = 3, chessRow = 3;
        public int chessPiece = -1; // 뽑았지만 아직 이동하지 않은 기물, -1 = 없음 (앱을 껐다 켜도 다시 뽑지 못하게 저장)
    }

    [Serializable]
    public class CharacterFragments
    {
        public string character;   // CharacterData 에셋 이름
        public int count;
    }

    // persistentDataPath/save.json 에 저장한다.
    // 임시 파일에 먼저 쓰고 교체해서, 저장 도중 앱이 꺼져도 마지막 저장이 남는다.
    public static class SaveSystem
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");
        static string TempPath => FilePath + ".tmp";

        public static SaveData Load()
        {
            // 교체 도중 꺼졌으면 본 파일 없이 임시 파일만 남아 있을 수 있다.
            var path = File.Exists(FilePath) ? FilePath : File.Exists(TempPath) ? TempPath : null;
            if (path == null) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                // 깨진 파일은 덮어쓰지 않도록 옆에 보관해 둔다.
                File.Copy(path, path + ".corrupt", true);
                Debug.LogError($"[DongHwa] 저장 파일을 읽지 못해 새로 시작합니다. 원본은 {path}.corrupt 에 보관: {e.Message}");
                return null;
            }
        }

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

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }

        public static double SecondsSince(SaveData data) =>
            (DateTime.UtcNow - new DateTime(data.savedAtUtcTicks, DateTimeKind.Utc)).TotalSeconds;
    }
}
