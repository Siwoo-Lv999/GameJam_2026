using System;
using System.Collections.Generic;
using _LumenLib.ServiceLocatorSystem;
using UnityEngine;

namespace _LumenLib.PoolingSystem.Runtime
{
    [Serializable]
    public struct PoolSetting
    {
        public PoolingObjectDataSO data;
        public Transform parent;
    }

    [DefaultExecutionOrder(-1000)]
    public class PoolManager : MonoBehaviour
    {
        [SerializeField] private List<PoolSetting> poolList = new();

        private readonly Dictionary<int, Stack<PoolingObject>> _poolDict = new();
        private readonly Dictionary<int, PoolSetting> _settingDict = new();

        private void Awake()
        {
            ServiceLocator.Register(this);

            foreach (PoolSetting setting in poolList)
            {
                int id = setting.data.ID;
                _settingDict[id] = setting;
                _poolDict[id] = new Stack<PoolingObject>();

                for (int i = 0; i < setting.data.InitialCount; i++)
                    Push(CreateItem(setting));
            }
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister(this);
        }

        private void OnValidate()
        {
            for (int i = 0; i < poolList.Count; i++)
            {
                PoolSetting setting = poolList[i];
                if (setting.parent != null)
                    continue;

                setting.parent = transform;
                poolList[i] = setting;
            }
        }

        private PoolingObject CreateItem(PoolSetting setting)
        {
            Transform parent = setting.parent != null ? setting.parent : transform;
            PoolingObject item = Instantiate(setting.data.Prefab, parent);
            item.Init(this, setting.data.ID);
            return item;
        }

        public void Push(PoolingObject item)
        {
            item.OnPush();
            item.gameObject.SetActive(false);
            _poolDict[item.Id].Push(item);
        }

        public PoolingObject Pop(int id, Vector3 position)
        {
            Stack<PoolingObject> stack = _poolDict[id];
            PoolingObject item = stack.Count > 0 ? stack.Pop() : CreateItem(_settingDict[id]);

            item.transform.SetPositionAndRotation(position, Quaternion.identity);
            item.gameObject.SetActive(true);
            item.Init();
            return item;
        }

        public PoolingObject Pop(int id, Vector3 position, Quaternion rotation)
        {
            Stack<PoolingObject> stack = _poolDict[id];
            PoolingObject item = stack.Count > 0 ? stack.Pop() : CreateItem(_settingDict[id]);

            item.transform.SetPositionAndRotation(position, rotation);
            item.gameObject.SetActive(true);
            item.Init();
            return item;
        }
    }
}
