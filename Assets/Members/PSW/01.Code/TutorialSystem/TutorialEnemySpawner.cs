using Members.KJS._01.Scripts;
using UnityEngine;

namespace Members.PSW._01.Code.TutorialSystem
{
    /// <summary>이 자리에 연습용 적을 놓고, 죽으면 잠시 뒤 다시 놓아 몇 번이고 연습할 수 있게 한다.</summary>
    public class TutorialEnemySpawner : MonoBehaviour
    {
        [SerializeField] private Enemy enemyPrefab;
        [Tooltip("죽은 뒤 다시 나올 때까지의 시간")]
        [SerializeField, Min(0.5f)] private float respawnDelay = 2.5f;

        private void Start() => Spawn();

        // 죽은 적은 스스로 사라지므로 구독을 풀지 않아도 된다
        private void Spawn() =>
            Instantiate(enemyPrefab, transform.position, Quaternion.identity).OnEnemyDead += HandleEnemyDead;

        private void HandleEnemyDead(Enemy _) => Invoke(nameof(Spawn), respawnDelay);

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.6f);
        }
    }
}
