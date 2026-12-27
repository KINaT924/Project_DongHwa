using System;
using System.Collections.Generic;
using DongHwa.Zone;
using UnityEditor;
using UnityEngine;

namespace DongHwa.EditorTools
{
    [CustomEditor(typeof(ForestLayouts))]
    public sealed class ForestLayoutEditor : Editor
    {
        int seed = 8, room;
        TrialMap map;
        Texture2D preview;
        bool refresh = true;
        ForestLayouts Layouts => (ForestLayouts)target;

        void OnEnable() => Undo.undoRedoPerformed += Refresh;
        void OnDisable()
        {
            Undo.undoRedoPerformed -= Refresh;
            if (preview) DestroyImmediate(preview);
        }
        void Refresh() { refresh = true; Repaint(); }

        public override void OnInspectorGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("플레이를 멈춘 후 숲 배치를 편집하세요.", MessageType.Info);
                return;
            }
            var nextSeed = EditorGUILayout.DelayedIntField("여정 시드", seed);
            if (map == null || nextSeed != seed)
            {
                seed = nextSeed;
                map = new TrialMap(new System.Random(seed).Next());
                refresh = true;
            }
            int next = room;
            var kind = (RoomKind)EditorGUILayout.EnumPopup("방 종류", map.Rooms[room].Kind);
            if (kind == RoomKind.Passage)
            {
                EditorGUILayout.HelpBox("Passage는 빨간 망토 숲에서 생성되지 않습니다.", MessageType.Info);
                kind = map.Rooms[room].Kind;
            }
            var ids = new List<int>();
            var names = new List<string>();
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var n = map.Rooms[i];
                if (n.Kind != kind) continue;
                ids.Add(i);
                names.Add($"{i}  ·  {n.RegionName}  ·  {n.Site}");
            }
            if (ids.Count == 0) return;
            next = ids[EditorGUILayout.Popup("같은 종류의 방", Mathf.Max(0,ids.IndexOf(room)),names.ToArray())];
            next = DrawMap(next);
            if (room != next) { room = next; Refresh(); }

            var node = map.Rooms[room];
            var field = new CampField(seed, node.Kind, room);
            // Use a real approach for entrance-dependent objectives. Returning from another door can differ.
            int entry = Array.FindIndex(node.Doors, id => id >= 0 && map.Rooms[id].Depth < node.Depth);
            field.PrepareHunt(node, entry);
            var original = new List<CampProp>(field.Props);
            Layouts.ApplyProps(field);
            EditorGUILayout.LabelField($"{room}   {node.Kind}   /   {field.Terrain}   /   {field.Site}", EditorStyles.boldLabel);
            var rect = GUILayoutUtility.GetAspectRect(16f/9);
            if (Event.current.type == EventType.Repaint)
            {
                if (refresh)
                {
                    refresh = false;
                    if (preview) DestroyImmediate(preview);
                    preview = Render(Layouts, map, room, field);
                }
                if (preview) GUI.DrawTexture(rect, preview, ScaleMode.ScaleToFit);
            }
            EditorGUILayout.HelpBox("지도에서 방 번호를 누르세요. 배경과 소품 설정은 같은 종류·지형·장소의 모든 시드에 적용됩니다. 이동 한도는 2이며 길이나 상호작용을 막으면 원위치를 사용합니다. 전투와 인물은 표시하지 않습니다.", MessageType.Info);
            if (GUILayout.Button("그림 다시 불러오기")) Refresh();
            var entryData = Layouts.Find(field);
            var image = (Texture2D)EditorGUILayout.ObjectField("바닥 전체 그림", entryData?.background, typeof(Texture2D), false);
            if (image != entryData?.background)
                Change(field, r => r.background = image);

            var counts = new Dictionary<CampKind, int>();
            if (!field.Royal)
                EditorGUILayout.HelpBox("원래 위치에서 옮길 거리(X, Y)를 넣으세요. 최대 거리는 2입니다. 같은 방 종류·지형·장소의 다른 시드에도 적용됩니다.", MessageType.None);
            for (int i = 0; i < original.Count; i++)
            {
                CampProp p = original[i];
                if (field.Royal || !ForestLayouts.Movable(p.Kind)) continue;
                counts.TryGetValue(p.Kind, out int number);
                counts[p.Kind] = number + 1;
                var move = entryData?.moves.Find(m => m.kind == p.Kind && m.occurrence == number);
                Vector2 before = move?.offset ?? Vector2.zero;
                Vector2 after = EditorGUILayout.Vector2Field($"{p.Kind} {number+1}     ({p.Center.x:F1}, {p.Center.y:F1})", before);
                if (after != before)
                {
                    Change(field, r =>
                    {
                        if (move != null) r.moves.Remove(move);
                        if (after != Vector2.zero) r.moves.Add(new ForestLayouts.Move
                            { kind=p.Kind, occurrence=number, offset=after });
                    });
                }
                if (before != Vector2.zero && field.Props[i] == p)
                    EditorGUILayout.HelpBox("이 시드에서는 안전거리를 확보할 수 없어 이동이 적용되지 않습니다.", MessageType.Warning);
            }
            if (entryData != null && GUILayout.Button("이 종류·지형·장소의 설정 초기화"))
            {
                Undo.RecordObject(Layouts, "숲 배치 초기화");
                Layouts.rooms.Remove(entryData);
                Commit();
            }
        }

        void Change(CampField field, Action<ForestLayouts.Room> edit)
        {
            Undo.RecordObject(Layouts, "숲 배치 수정");
            var entry = Layouts.Find(field);
            if (entry == null)
            {
                entry = new ForestLayouts.Room { kind=field.Kind, terrain=field.Terrain, site=field.Site };
                Layouts.rooms.Add(entry);
            }
            edit(entry);
            Commit();
        }

        void Commit()
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(Layouts);
            EditorUtility.SetDirty(Layouts);
            Refresh();
        }

        int DrawMap(int selection)
        {
            Vector2Int min = Vector2Int.zero, max = Vector2Int.zero;
            foreach (var n in map.Rooms) { min = Vector2Int.Min(min,n.Cell); max = Vector2Int.Max(max,n.Cell); }
            var box = GUILayoutUtility.GetRect(40, (max.y-min.y+1)*21, GUILayout.ExpandWidth(true));
            float step = Mathf.Min(36, box.width / (max.x-min.x+1));
            Vector2 Point(int i) => new(box.center.x + (map.Rooms[i].Cell.x-(min.x+max.x)*.5f)*step,
                box.y+10+(max.y-map.Rooms[i].Cell.y)*21);
            if (Event.current.type == EventType.Repaint)
            {
                Handles.BeginGUI();
                using (new Handles.DrawingScope(Color.gray))
                    for (int i = 0; i < map.Rooms.Count; i++)
                        foreach (int id in map.Rooms[i].Doors)
                            if (id > i) Handles.DrawLine(Point(i),Point(id));
                Handles.EndGUI();
            }
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var p = Point(i);
                var bounds = new Rect(p.x-step*.45f,p.y-9,step*.9f,18);
                if (GUI.Toggle(bounds, i == selection, new GUIContent(i.ToString(), map.Rooms[i].Kind.ToString()),
                    EditorStyles.miniButton)) selection = i;
            }
            return selection;
        }

        // Keep the generated hierarchy and camera in a disposable preview, never under the scene component.
        internal static Texture2D Render(ForestLayouts layouts, TrialMap map, int index, CampField field)
        {
            var utility = new PreviewRenderUtility();
            var root = new GameObject("Forest layout preview") { hideFlags = HideFlags.HideAndDontSave };
            CampScenery scenery = null;
            try
            {
                var ground = new GameObject("Floor").AddComponent<SpriteRenderer>();
                ground.transform.SetParent(root.transform, false);
                scenery = new CampScenery(root.transform, ground, field);
                layouts.ApplyGround(field, ground, scenery);
                scenery.DressExits(map, map.Rooms[index]);
                utility.AddSingleGO(root);
                utility.BeginStaticPreview(new Rect(0,0,960,540));
                var camera = utility.camera;
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(field.PlayArea.yMax + 1.2f, (field.PlayArea.xMax + 1.2f)*9/16);
                camera.transform.position = new Vector3(0,0,-10);
                camera.transform.rotation = Quaternion.identity;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.06f,.045f,.09f);
                utility.Render(true, false);
                var image = utility.EndStaticPreview();
                image.hideFlags = HideFlags.HideAndDontSave;
                return image;
            }
            finally
            {
                utility.Cleanup();
                if (root) DestroyImmediate(root);
                scenery?.ReleaseLayoutPreview();
            }
        }
    }
}
