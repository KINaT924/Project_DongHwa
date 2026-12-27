using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace DongHwa.Common
{
    // 영구 기록만 저장한다. 진행 중인 판의 이어하기 데이터는 별도로 관리할 예정이다.
    [Serializable]
    public class SaveData
    {
        public int version;
        public int zoneClears;
        public long savedAtUtcTicks;
    }

    public static class SaveSystem
    {
        public static SaveStore Default => new(Application.persistentDataPath);
        public static SaveData Load() => Default.Load();
        public static void Save(SaveData data) => Default.Save(data);
        public static void Delete() => Default.Delete();
    }

    // 저장 위치를 인스턴스별로 분리해 테스트에서 실제 플레이 기록에 접근하지 않는다.
    public sealed class SaveStore
    {
        public const int CurrentVersion = 1;
        readonly string main;
        string Temp => main + ".tmp";
        string Backup => main + ".bak";

        public SaveStore(string directory) => main = Path.Combine(directory, "save.json");

        // 버전 필드가 없는 기존 파일은 v0이다. 누락된 필드가 0회 클리어로 해석되지 않게 한다.
        SaveData ReadBest(out string source, bool forWrite = false)
        {
            source = null;
            SaveData best = null;
            foreach (string path in new[] { main, Temp, Backup })
            {
                string json;
                try { json = File.ReadAllText(path); }
                catch (FileNotFoundException) { continue; }
                var data = new SaveData { zoneClears = -1 };
                try
                {
                    JsonUtility.FromJsonOverwrite(json, data);
                }
                catch (ArgumentException)
                {
                    Debug.LogWarning($"[DongHwa] 잘못된 JSON을 건너뜁니다. {path}");
                    continue;
                }

                // 최신 버전의 원본을 이전 버전의 백업이나 새 기록으로 덮어쓰지 않는다.
                if (data.version > CurrentVersion)
                    throw new InvalidDataException($"지원하지 않는 저장 버전 {data.version}");
                if (data.version < 0 || data.zoneClears < 0 || data.savedAtUtcTicks <= 0 ||
                    data.savedAtUtcTicks > DateTime.MaxValue.Ticks)
                {
                    Debug.LogWarning($"[DongHwa] 잘못된 저장 값을 건너뜁니다. {path}");
                    continue;
                }

                // 읽을 때는 첫 정상 기록을 쓰고, 저장 전에는 교체될 임시본과 백업의 버전도 확인한다.
                if (best == null)
                {
                    source = path;
                    best = data;
                    if (!forWrite) break;
                }
            }
            return best;
        }

        public SaveData Load()
        {
            try { return ReadBest(out _); }
            catch (Exception e)
            {
                Debug.LogWarning($"[DongHwa] 저장 기록 읽기 실패. {e.Message}");
                return null;
            }
        }

        public bool RecordClear() => Write(previous => new SaveData
        {
            zoneClears = checked((previous?.zoneClears ?? 0) + 1)
        });

        public bool Save(SaveData data) => data != null && Write(_ => data);

        // 읽기 실패와 첫 실행을 구분한다. 읽기 또는 교체가 실패해도 씬 복귀는 계속된다.
        bool Write(Func<SaveData, SaveData> update)
        {
            bool staged = false;
            try
            {
                var previous = ReadBest(out string source, forWrite: true);
                var data = update(previous);
                if (data.zoneClears < 0 || data.version < 0 || data.version > CurrentVersion)
                    throw new InvalidDataException("저장 값이 올바르지 않습니다.");

                // 복구한 임시본이 유일한 정상 기록일 수 있으므로 먼저 본 파일로 승격한다.
                if (source == Temp)
                {
                    Commit(false);
                    source = main;
                }

                data.version = CurrentVersion;
                data.savedAtUtcTicks = DateTime.UtcNow.Ticks;
                var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(data));
                using (var file = new FileStream(Temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    staged = true;
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                Commit(source == main);
                return true;
            }
            catch (Exception e)
            {
                // 교체가 실패한 새 임시본을 복구 후보로 남기면 재시도 시 같은 승리가 두 번 더해진다.
                // 쓰기 전에 발견했던 유일한 정상 임시본은 승격에 실패하더라도 지우지 않는다.
                if (staged)
                {
                    try { File.Delete(Temp); }
                    catch (Exception cleanup) { Debug.LogWarning($"[DongHwa] 임시 기록 정리 실패. {cleanup.Message}"); }
                }
                Debug.LogWarning($"[DongHwa] 저장 실패. {e.Message}");
                return false;
            }
        }

        void Commit(bool validMain)
        {
            // 같은 디렉터리의 파일끼리 교체한다. 손상된 원본은 정상 백업과 분리한다.
            if (!File.Exists(main))
            {
                File.Move(Temp, main);
                return;
            }
            string archive = validMain ? Backup : main + ".corrupt";
            if (!validMain && File.Exists(archive))
                archive += "." + Guid.NewGuid().ToString("N");
            File.Replace(Temp, main, archive);
        }

        public void Delete()
        {
            File.Delete(Temp);
            File.Delete(Backup);
            File.Delete(main);
        }
    }
}
