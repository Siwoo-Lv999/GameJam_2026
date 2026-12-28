using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "SweepAttackDataSo", menuName = "SO/EnemyAttack/Sweep")]
    public class SweepAttackDataSo : EnemyAttackDataSo
    {
        public float reach = 3.5f;
        public float width = 0.4f;
        [Range(0f, 180f)] public float arc = 170f;
        public float sweepTime = 0.6f;
        public float holdTime = 0.8f;
    }
}
