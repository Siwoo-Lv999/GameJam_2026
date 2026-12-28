using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "JumpAttackDataSo", menuName = "SO/EnemyAttack/Jump")]
    public class JumpAttackDataSo : EnemyAttackDataSo
    {
        public float jumpHeight = 4f;
        public float maxDistance = 9f;
        public float hitRadius = 1.4f;
    }
}
