using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "DashAttackDataSo", menuName = "SO/EnemyAttack/Dash")]
    public class DashAttackDataSo : EnemyAttackDataSo
    {
        public float dashSpeed = 14f;
        public float dashDistance = 7f;
        public bool horizontalOnly;
        public bool stopOnHit;

        [Header("연속 돌진")]
        public int dashCount = 1;
        public float dashInterval = 0.3f;
    }
}
