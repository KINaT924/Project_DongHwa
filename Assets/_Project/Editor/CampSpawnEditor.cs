using System.Linq;
using DongHwa.Zone;
using UnityEditor;
using UnityEngine;

namespace DongHwa.EditorTools
{
    [CustomEditor(typeof(CampSpawn))]
    public sealed class CampSpawnEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var entry=(CampSpawn)target;
            if (!DrawDefaultInspector()) return;
            var body=entry.GetComponent<SpriteRenderer>();
            string path=AssetDatabase.GetAssetPath(body.sprite);
            var pose=AssetDatabase.LoadAllAssetsAtPath(string.IsNullOrEmpty(path)
                    ? "Assets/_Project/Art/MapDecor.asset" : path)
                .OfType<Sprite>().FirstOrDefault(s=>s.name==entry.role.ToString());
            if (!pose) return;
            Undo.RecordObjects(new Object[] {body,entry.transform},"적 배치 변경");
            body.sprite=pose;
            entry.transform.localScale=Vector3.one*Enemy.PackSize(entry.role);
            PrefabUtility.RecordPrefabInstancePropertyModifications(entry.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(body);
        }
    }
}
