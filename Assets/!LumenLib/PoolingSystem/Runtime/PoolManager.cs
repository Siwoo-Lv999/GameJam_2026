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

        private readonly Dictionary<int, Pool> _pools = new();
        private readonly Dictionary<PoolingObject, int> _prefabIds = new();

        private class Pool
        {
            public PoolingObject prefab;
            public Transform parent;
            public readonly Stack<PoolingObject> items = new();
        }

        private void Awake()
        {
            ServiceLocator.Register(this);

            foreach (PoolSetting setting in poolList)
            {
                int id = setting.data.ID;
                Transform parent = setting.parent != null ? setting.parent : transform;
                Pool pool = AddPool(id, setting.data.Prefab, parent);

                for (int i = 0; i < setting.data.InitialCount; i++)
                    Push(CreateItem(id, pool, parent.position, Quaternion.identity));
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

        private Pool AddPool(int id, PoolingObject prefab, Transform parent)
        {
            Pool pool = new() { prefab = prefab, parent = parent };
            _pools[id] = pool;
            _prefabIds[prefab] = id;
            return pool;
        }

        private PoolingObject CreateItem(int id, Pool pool, Vector3 position, Quaternion rotation)
        {
            PoolingObject item = Instantiate(pool.prefab, position, rotation, pool.parent);
            item.Init(this, id);
            return item;
        }

        public void Push(PoolingObject item)
        {
            if (item.IsInPool) return;

            item.IsInPool = true;
            item.OnPush();
            item.gameObject.SetActive(false);
            _pools[item.Id].items.Push(item);
        }

        public PoolingObject Pop(int id, Vector3 position) => Pop(id, position, Quaternion.identity);

        public PoolingObject Pop(int id, Vector3 position, Quaternion rotation)
        {
            Pool pool = _pools[id];
            PoolingObject item = pool.items.Count > 0 ? pool.items.Pop() : CreateItem(id, pool, position, rotation);

            item.IsInPool = false;
            item.transform.SetPositionAndRotation(position, rotation);
            item.gameObject.SetActive(true);
            item.Init();
            return item;
        }

        // poolList에 없는 프리팹은 처음 꺼낼 때 풀을 만든다.
        public T Pop<T>(T prefab, Vector3 position, Quaternion rotation) where T : PoolingObject
        {
            if (!_prefabIds.TryGetValue(prefab, out int id))
            {
                id = Animator.StringToHash(prefab.name);
                // 이름이 같은 다른 프리팹과 섞이지 않게 한다.
                while (_pools.ContainsKey(id)) id++;
                AddPool(id, prefab, transform);
            }

            return (T)Pop(id, position, rotation);
        }

        // Instantiate 대신 쓴다. PoolManager가 없는 테스트 씬에서는 새로 만든다.
        public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : PoolingObject
        {
            if (!ServiceLocator.TryGet(out PoolManager manager))
                manager = new GameObject(nameof(PoolManager)).AddComponent<PoolManager>();

            return manager.Pop(prefab, position, rotation);
        }
    }
}
