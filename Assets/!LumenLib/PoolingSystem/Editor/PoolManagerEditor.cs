using System.Linq;
using _LumenLib.PoolingSystem.Runtime;
using UnityEditor;
using UnityEngine;

namespace _LumenLib.PoolingSystem.Editor
{
    [CustomEditor(typeof(PoolManager))]
    public class PoolManagerEditor : UnityEditor.Editor
    {
        private SerializedProperty _poolList;

        private void OnEnable()
        {
            _poolList = serializedObject.FindProperty("poolList");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(_poolList);
            serializedObject.ApplyModifiedProperties();

            DrawWarnings();

            EditorGUILayout.Space();

            if (GUILayout.Button("Collect All Pool Data"))
                CollectAll();
        }

        private SerializedProperty DataAt(int index)
            => _poolList.GetArrayElementAtIndex(index).FindPropertyRelative("data");

        private SerializedProperty ParentAt(int index)
            => _poolList.GetArrayElementAtIndex(index).FindPropertyRelative("parent");

        private void DrawWarnings()
        {
            PoolingObjectDataSO[] list = Enumerable.Range(0, _poolList.arraySize)
                .Select(i => DataAt(i).objectReferenceValue as PoolingObjectDataSO)
                .ToArray();

            if (list.Any(data => data == null || data.Prefab == null))
                EditorGUILayout.HelpBox("비어 있거나 Prefab이 없는 항목이 있습니다.", MessageType.Warning);

            string[] duplicates = list.Where(data => data != null)
                .GroupBy(data => data.ID)
                .Where(group => group.Count() > 1)
                .Select(group => string.Join(", ", group.Select(data => data.name)))
                .ToArray();

            foreach (string duplicate in duplicates)
                EditorGUILayout.HelpBox($"ID 중복: {duplicate}", MessageType.Error);
        }

        private void CollectAll()
        {
            var parents = Enumerable.Range(0, _poolList.arraySize)
                .Where(i => DataAt(i).objectReferenceValue != null)
                .GroupBy(i => DataAt(i).objectReferenceValue)
                .ToDictionary(group => group.Key, group => ParentAt(group.First()).objectReferenceValue);

            var all = PoolingEditorUtility.FindAllData();
            Transform defaultParent = ((PoolManager)target).transform;

            _poolList.arraySize = all.Count;
            for (int i = 0; i < all.Count; i++)
            {
                PoolingEditorUtility.RefreshId(all[i]);
                DataAt(i).objectReferenceValue = all[i];
                ParentAt(i).objectReferenceValue = parents.TryGetValue(all[i], out Object parent) && parent != null
                    ? parent
                    : defaultParent;
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}
