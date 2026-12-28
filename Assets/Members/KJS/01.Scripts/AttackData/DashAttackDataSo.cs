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
    }
}
