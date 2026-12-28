using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "NetAttackDataSo", menuName = "SO/EnemyAttack/Net")]
    public class NetAttackDataSo : EnemyAttackDataSo
    {
        [Tooltip("몸에서 한쪽으로 퍼지는 길이. 벽과 낭떠러지에서 멈춘다.")]
        public float reach = 3.5f;
        public float height = 0.6f;
        public float duration = 4f;
        public float damageInterval = 1f;
        [Range(0f, 1f)] public float moveRate = 0.35f;
        [Range(0f, 1f)] public float jumpRate = 0.6f;
    }
}
