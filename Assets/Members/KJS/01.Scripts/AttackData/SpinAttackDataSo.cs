using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "SpinAttackDataSo", menuName = "SO/EnemyAttack/Spin")]
    public class SpinAttackDataSo : EnemyAttackDataSo
    {
        public float radius = 2.2f;
        public float spinDuration = 0.8f;
        public float spinSpeed = 900f;
    }
}
