using UnityEditor;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem.Editor
{
    /// <summary>저장 파일이 있는지 보여주고 지울 수 있게 한다.</summary>
    [CustomEditor(typeof(MapSaveManager))]
    public class MapSaveManagerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            MapSaveManager manager = (MapSaveManager)target;
            EditorGUILayout.HelpBox(manager.TryLoad(out MapSaveData data)
                ? $"저장 파일 있음: 시드 {string.Join(", ", data.seeds)}\n" +
                  $"잡은 보스 {data.clearedBosses.Count}마리, 최종 보스 {(data.isFinalBossCleared ? "잡음" : "안 잡음")}, " +
                  $"휴식 지점 {(data.restIndex < 0 ? "없음" : data.restIndex.ToString())}\n{manager.FilePath}"
                : $"저장 파일 없음\n{manager.FilePath}", MessageType.Info);

            using (new EditorGUI.DisabledScope(Application.isPlaying || !manager.HasSave))
            {
                if (GUILayout.Button("진행 상황만 지우기"))
                    manager.ResetProgress();
                if (GUILayout.Button("저장 파일 지우기"))
                    manager.Delete();
            }
        }
    }
}
