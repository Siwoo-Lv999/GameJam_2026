using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem.Editor
{
    /// <summary>맵 생성과 삭제 버튼을 보여준다.</summary>
    [CustomEditor(typeof(MapGenerator))]
    public class MapGeneratorEditor : UnityEditor.Editor
    {
        private const string LoseWarning =
            "지금 맵과 그 안에 직접 놓은 것(GeneratedMap 아래)이 모두 지워진다. 되돌릴 수 없다.";

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            MapGenerator generator = (MapGenerator)target;
            EditorGUILayout.HelpBox(generator.HasMap
                ? $"씬에 저장된 맵: 방 {generator.Areas.Count}개, 구역 {generator.Zones.Count}개"
                : "씬에 맵이 없다. 플레이하면 저장 파일의 맵을 불러오고, 파일도 없으면 새로 만든다.", MessageType.Info);

            bool canEdit = !Application.isPlaying && generator.gameObject.scene.IsValid();
            using (new EditorGUI.DisabledScope(!canEdit))
            {
                if (GUILayout.Button("맵 생성", GUILayout.Height(32f))
                    && (!generator.HasMap || EditorUtility.DisplayDialog("맵 생성", LoseWarning, "새로 만들기", "취소")))
                {
                    Generate(generator);
                    // 그리던 인스펙터의 대상이 바뀌었으니 이번 그리기는 여기서 끝낸다
                    GUIUtility.ExitGUI();
                }

                using (new EditorGUI.DisabledScope(!generator.HasMap))
                {
                    if (GUILayout.Button("씬에서 맵 지우기")
                        && EditorUtility.DisplayDialog("맵 지우기", LoseWarning, "지우기", "취소"))
                    {
                        Clear(generator);
                        GUIUtility.ExitGUI();
                    }
                }
            }
        }

        public static void Generate(MapGenerator generator)
        {
            generator.Generate();
            MarkDirty(generator);
        }

        public static void Clear(MapGenerator generator)
        {
            generator.Clear();
            MarkDirty(generator);
        }

        private static void MarkDirty(MapGenerator generator)
        {
            EditorUtility.SetDirty(generator);
            EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
        }
    }
}
