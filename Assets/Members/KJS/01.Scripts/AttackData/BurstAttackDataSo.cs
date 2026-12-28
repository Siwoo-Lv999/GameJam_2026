using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "BurstAttackDataSo", menuName = "SO/EnemyAttack/Burst")]
    public class BurstAttackDataSo : EnemyAttackDataSo
    {
        [Tooltip("튀어나오는 자리의 판정 크기")]
        public Vector2 size = new(1.6f, 1.6f);
        public float launchSpeed = 15f;
    }
}
