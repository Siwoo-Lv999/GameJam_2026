using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "StretchAttackDataSo", menuName = "SO/EnemyAttack/Stretch")]
    public class StretchAttackDataSo : EnemyAttackDataSo
    {
        public float reach = 8f;
        public float extendSpeed = 22f;
        public float retractSpeed = 10f;
        public float neckWidth = 0.35f;
        [Tooltip("켜면 플레이어를 겨누지 않고 몸의 위쪽 방향으로만 뻗는다.")]
        public bool useLocalUp;
    }
}
