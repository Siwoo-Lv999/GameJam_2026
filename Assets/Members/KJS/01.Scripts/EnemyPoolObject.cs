using _LumenLib.PoolingSystem.Runtime;
using UnityEngine;

namespace Members.KJS._01.Scripts
{
    // 적을 PoolManager에 연결한다. 씬에 직접 놓은 적은 풀에서 나온 것이 아니라서 IsSpawned가 false다.
    [RequireComponent(typeof(Enemy))]
    public class EnemyPoolObject : PoolingObject
    {
        private Enemy _enemy;

        public Enemy Enemy => _enemy != null ? _enemy : _enemy = GetComponent<Enemy>();
        public bool IsSpawned { get; private set; }

        public override void Init()
        {
            IsSpawned = true;
            Enemy.Respawn();
        }

        public override void OnPush()
        {
            IsSpawned = false;
            Enemy.CancelAction();
        }
    }
}
