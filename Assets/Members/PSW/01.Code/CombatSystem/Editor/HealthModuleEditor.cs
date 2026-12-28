using UnityEditor;
using UnityEngine;

namespace Members.PSW._01.Code.CombatSystem.Editor
{
    /// <summary>플레이 중에 현재 체력을 막대로 보여준다.</summary>
    [CustomEditor(typeof(HealthModule), true), CanEditMultipleObjects]
    public class HealthModuleEditor : UnityEditor.Editor
    {
        // 맞는 즉시 보이도록 플레이 중에는 계속 다시 그린다
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("플레이하면 현재 체력이 표시된다.", MessageType.Info);
                return;
            }

            foreach (Object item in targets)
                DrawHealth((HealthModule)item);
        }

        private void DrawHealth(HealthModule health)
        {
            float ratio = health.MaxHealth > 0 ? (float)health.Health / health.MaxHealth : 0f;
            string text = $"{health.Health} / {health.MaxHealth}";

            if (health.IsDead)
                text += " (사망)";
            if (targets.Length > 1)
                text = $"{health.name}  {text}";

            EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 22f), ratio, text);
        }
    }
}
