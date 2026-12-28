using System.Collections.Generic;
using System.IO;
using System.Linq;
using _LumenLib.PoolingSystem.Runtime;
using UnityEditor;
using UnityEngine;

namespace _LumenLib.PoolingSystem.Editor
{
    public static class PoolingEditorUtility
    {
        private const string MenuPath = "Assets/Create/Lib/Pooling/PoolingObject Data From Prefab";

        public static List<PoolingObjectDataSO> FindAllData()
        {
            return AssetDatabase.FindAssets($"t:{nameof(PoolingObjectDataSO)}")
                .Select(guid => AssetDatabase.LoadAssetAtPath<PoolingObjectDataSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(data => data != null)
                .ToList();
        }

        public static void RefreshId(PoolingObjectDataSO data)
        {
            if (data.Prefab == null)
                return;

            var so = new SerializedObject(data);
            so.FindProperty("<ID>k__BackingField").intValue = Animator.StringToHash(data.Prefab.name);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateCreateFromPrefab()
        {
            return Selection.gameObjects.Any(go => go.GetComponent<PoolingObject>() != null);
        }

        [MenuItem(MenuPath, false, 0)]
        private static void CreateFromPrefab()
        {
            var created = new List<Object>();

            foreach (GameObject go in Selection.gameObjects)
            {
                var prefab = go.GetComponent<PoolingObject>();
                if (prefab == null)
                    continue;

                string dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(go));
                string path = AssetDatabase.GenerateUniqueAssetPath($"{dir}/{go.name}Data.asset");

                var data = ScriptableObject.CreateInstance<PoolingObjectDataSO>();
                AssetDatabase.CreateAsset(data, path);

                var so = new SerializedObject(data);
                so.FindProperty("<Prefab>k__BackingField").objectReferenceValue = prefab;
                so.FindProperty("<ID>k__BackingField").intValue = Animator.StringToHash(prefab.name);
                so.ApplyModifiedPropertiesWithoutUndo();

                created.Add(data);
            }

            AssetDatabase.SaveAssets();
            Selection.objects = created.ToArray();
        }
    }
}
