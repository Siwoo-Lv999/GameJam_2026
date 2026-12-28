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
    }
}
