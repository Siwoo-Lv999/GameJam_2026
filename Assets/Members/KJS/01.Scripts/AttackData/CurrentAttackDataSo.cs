using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "CurrentAttackDataSo", menuName = "SO/EnemyAttack/Current")]
    public class CurrentAttackDataSo : EnemyAttackDataSo
    {
        public Vector2 size = new(5f, 3f);
        public float duration = 0.5f;
        public float knockback = 12f;
    }
}
