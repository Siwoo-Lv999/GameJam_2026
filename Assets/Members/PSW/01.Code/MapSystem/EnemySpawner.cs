using System.Collections.Generic;
using _LumenLib.PoolingSystem.Runtime;
using _LumenLib.ServiceLocatorSystem;
using Members.KJS._01.Scripts;
using Members.KJS._01.Scripts.Modules;
using UnityEngine;

namespace Members.PSW._01.Code.MapSystem
{
    /// <summary>
    /// 플레이어가 다가온 자리의 적을 풀에서 꺼내고, 멀어진 적은 풀에 돌려놓는다.
    /// 죽은 적은 씬을 다시 열 때까지 나오지 않는다.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        private class SpawnPoint
        {
            public PoolingObjectDataSO enemy;
            public Vector2 position;
            public EnemyPoolObject spawned;
            public bool isDead;
        }

        [Tooltip("이 거리 안에 들어오면 적이 나온다. 화면 밖에서 나오도록 화면 절반보다 넉넉하게 둔다")]
        [SerializeField] private float spawnDistance = 24f;
        [Tooltip("적이 이만큼 멀어지면 풀로 돌아간다. 다시 다가가면 원래 자리에서 체력이 찬 채로 나온다")]
        [SerializeField] private float despawnDistance = 32f;

        [SerializeField] private Transform player;

        // 플레이할 때마다 MapGenerator가 새로 뽑아 채운다
        private readonly List<SpawnPoint> _points = new();
        private PoolManager _pool;

        public int Count => _points.Count;
        /// <summary>지금부터 나오는 적의 체력에 곱하는 값</summary>
        public float HealthScale { get; set; } = 1f;

        public void Setup(Transform target) => player = target;

        /// <summary>적의 발이 floor보다 height만큼 위에 오는 자리를 스폰 지점으로 더한다. 몸이 blockMask에 걸리면 더하지 않는다.</summary>
        public bool TryAddPoint(PoolingObjectDataSO enemy, Vector2 floor, float height, LayerMask blockMask)
        {
            if (!TryGetPosition(enemy, floor, height, blockMask, out Vector2 position)) return false;

            _points.Add(new SpawnPoint { enemy = enemy, position = position });
            return true;
        }

        /// <summary>적의 발이 floor보다 height만큼 위에 오는 position을 구한다. 몸이 blockMask에 걸리면 false다.</summary>
        public static bool TryGetPosition(PoolingObjectDataSO enemy, Vector2 floor, float height, LayerMask blockMask, out Vector2 position)
        {
            position = floor + Vector2.up * height;
            if (!enemy.Prefab.TryGetComponent(out BoxCollider2D box)) return true;

            Vector2 scale = enemy.Prefab.transform.localScale;
            Vector2 offset = box.offset * scale;
            Vector2 size = box.size * scale;
            position.y += size.y * 0.5f - offset.y;
            return !Physics2D.OverlapBox(position + offset, size, 0f, blockMask);
        }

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
            foreach (SpawnPoint point in _points)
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
            point.spawned.Enemy.GetModule<EnemyHealthModule>().SetHealthScale(HealthScale);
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
            SpawnPoint point = _points.Find(other => other.spawned != null && other.spawned.Enemy == enemy);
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
