using System.Collections.Generic;
using _LumenLib.ModuleSystem;
using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.KJS._01.Scripts.Modules
{
    // 죽으면 작은 조각 둘로 나뉜다. 같은 공격에 함께 죽지 않도록 조금 뒤에 나온다.
    public class EnemySplitModule : MonoModule
    {
        [SerializeField] private PoolingObjectDataSO half;
        [Tooltip("EnemyInfoSo의 deadDelay보다 짧아야 한다.")]
        [SerializeField] private float splitDelay = 0.25f;
        [SerializeField] private float spread = 0.5f;

        private readonly List<Collider2D> _overlaps = new();
        private readonly List<RaycastHit2D> _hits = new();
        private Enemy _enemy;
        private EnemyMovementModule _movement;
        private float _footOffset;

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _enemy = (Enemy)owner;
            _movement = owner.GetModule<EnemyMovementModule>();
            _footOffset = owner.transform.position.y - owner.GetComponent<Collider2D>().bounds.min.y;
            _enemy.OnEnemyDead += HandleDead;
        }

        private void OnDestroy()
        {
            if (_enemy != null) _enemy.OnEnemyDead -= HandleDead;
        }

        private void HandleDead(Enemy enemy)
        {
            enemy.Motion?.BeginSplit(splitDelay);
            Invoke(nameof(Split), splitDelay);
        }

        private void Split()
        {
            _enemy.Motion?.FinishSplit();
            EnemySfx.Play(EnemySfx.Cue.Split, _enemy.transform.position);
            SpawnHalf(-1f);
            SpawnHalf(1f);
        }

        private void SpawnHalf(float side)
        {
            Vector2 size = half.Prefab.GetComponent<BoxCollider2D>().size;
            Vector2 center = (Vector2)_enemy.transform.position + Vector2.up * (size.y * 0.5f - _footOffset + 0.02f);
            Vector2 position = center + Vector2.right * (side * spread);
            // 옆이 막혔거나 땅이 없으면 원래 몸이 있던 자리에서 나온다.
            if (!IsFree(center, position, size)) position = center;
            PoolingObject piece = PoolManager.Spawn(half.Prefab, position, Quaternion.identity);
            piece.GetComponent<Enemy>().GetModule<EnemyHealthModule>()
                .SetHealthScale(_enemy.GetModule<EnemyHealthModule>().HealthScale);
        }

        private bool IsFree(Vector2 center, Vector2 position, Vector2 size) =>
            Physics2D.Linecast(center, position, _movement.SolidFilter, _hits) == 0 &&
            Physics2D.OverlapBox(position, size * 0.9f, 0f, _movement.SolidFilter, _overlaps) == 0 &&
            Physics2D.Raycast(position, Vector2.down, _movement.SolidFilter, _hits, size.y) > 0;
    }
}
