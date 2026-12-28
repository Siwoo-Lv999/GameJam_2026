using UnityEngine;

namespace Members.KJS._01.Scripts
{
    [CreateAssetMenu(fileName = "ProjectileAttackDataSo", menuName = "SO/EnemyAttack/Projectile")]
    public class ProjectileAttackDataSo : EnemyAttackDataSo
    {
        public EnemyProjectile projectilePrefab;
        public float projectileSpeed = 4f;
        public float projectileLifetime = 5f;
        public float keepDistance = 5f;
    }
}
