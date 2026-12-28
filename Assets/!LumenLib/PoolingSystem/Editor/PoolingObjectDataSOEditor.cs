using _LumenLib.PoolingSystem.Runtime;
using UnityEditor;

namespace _LumenLib.PoolingSystem.Editor
{
    [CustomEditor(typeof(PoolingObjectDataSO))]
    public class PoolingObjectDataSOEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("<Prefab>k__BackingField"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("<InitialCount>k__BackingField"));

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("<ID>k__BackingField"));

            serializedObject.ApplyModifiedProperties();

            if (((PoolingObjectDataSO)target).Prefab == null)
                EditorGUILayout.HelpBox("PoolingObject를 상속한 프리팹을 넣어주세요.", MessageType.Warning);
        }
    }
}
