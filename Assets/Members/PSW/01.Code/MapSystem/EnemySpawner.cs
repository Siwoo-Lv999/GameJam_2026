using System;
using System.Collections.Generic;
using _LumenLib.PoolingSystem.Runtime;
using _LumenLib.ServiceLocatorSystem;
using Members.KJS._01.Scripts;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 플레이어가 다가온 자리의 적을 풀에서 꺼내고, 멀어진 적은 풀에 돌려놓는다.
    /// 죽은 적은 씬을 다시 열 때까지 나오지 않는다.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [Serializable]
        private class SpawnPoint
        {
            public PoolingObjectDataSO enemy;
            public Vector2 position;

            [NonSerialized] public EnemyPoolObject spawned;
            [NonSerialized] public bool isDead;
        }

        [Tooltip("이 거리 안에 들어오면 적이 나온다. 화면 밖에서 나오도록 화면 절반보다 넉넉하게 둔다")]
        [SerializeField] private float spawnDistance = 24f;
        [Tooltip("적이 이만큼 멀어지면 풀로 돌아간다. 다시 다가가면 원래 자리에서 체력이 찬 채로 나온다")]
        [SerializeField] private float despawnDistance = 32f;

        // 맵을 만들 때 채워져 씬에 저장된다
        [SerializeField] private Transform player;
        [SerializeField] private List<SpawnPoint> points = new();

        private PoolManager _pool;

        public int Count => points.Count;

        public void Setup(Transform target) => player = target;

        /// <summary>적의 발이 floor에 닿는 자리를 스폰 지점으로 더한다.</summary>
        public void AddPoint(PoolingObjectDataSO enemy, Vector2 floor)
        {
            Vector2 position = floor;
            if (enemy.Prefab.TryGetComponent(out BoxCollider2D box))
            {
                float bottom = (box.offset.y - box.size.y * 0.5f) * enemy.Prefab.transform.localScale.y;
                position.y += 0.05f - bottom;
            }

            points.Add(new SpawnPoint { enemy = enemy, position = position });
        }

        /// <summary>area 안의 스폰 지점을 없앤다.</summary>
        public void RemovePoints(Rect area) => points.RemoveAll(point => area.Contains(point.position));

        private void Start()
        {
            _pool = ServiceLocator.Get<PoolManager>();
            if (_pool != null) return;

            Debug.LogError("씬에 PoolManager가 없어 적이 나오지 않는다.", this);
            enabled = false;
        }

        private void Update()
        {
            Vector2 center = player.position;
            foreach (SpawnPoint point in points)
            {
                if (point.isDead) continue;

                if (point.spawned == null)
                {
                    if (IsNear(point.position, center, spawnDistance)) Spawn(point);
                }
                else if (!IsNear(point.spawned.transform.position, center, despawnDistance))
                {
                    Despawn(point);
                }
            }
        }

        private static bool IsNear(Vector2 position, Vector2 center, float distance) =>
            (position - center).sqrMagnitude <= distance * distance;

        private void Spawn(SpawnPoint point)
        {
            point.spawned = (EnemyPoolObject)_pool.Pop(point.enemy.ID, point.position);
            point.spawned.Enemy.OnEnemyDead += HandleEnemyDead;
        }

        private void Despawn(SpawnPoint point)
        {
            EnemyPoolObject enemy = point.spawned;
            Forget(point);
            enemy.ReturnToPool();
        }

        // 죽는 연출이 끝나면 적이 스스로 풀로 돌아간다
        private void HandleEnemyDead(Enemy enemy)
        {
            SpawnPoint point = points.Find(other => other.spawned != null && other.spawned.Enemy == enemy);
            if (point == null) return;

            point.isDead = true;
            Forget(point);
        }

        private void Forget(SpawnPoint point)
        {
            point.spawned.Enemy.OnEnemyDead -= HandleEnemyDead;
            point.spawned = null;
        }
    }
}
